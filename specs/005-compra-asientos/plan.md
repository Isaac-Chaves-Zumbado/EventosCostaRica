# Implementation Plan: Compra de Boletos

**Branch**: `005-compra-asientos` | **Date**: 2026-10-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/005-compra-asientos/spec.md`

## Summary

Compra de boletos con selección de asientos y sin pago:
- Mapa de asientos por zona, accesible y usable en celular, que se actualiza cada 15 s.
- Resumen con token de idempotencia y confirmación atómica dentro de una transacción
  inmediata de SQLite.
- Respaldo en la base: índice único `(EventoId, Fila, Numero)`, de modo que un asiento nunca se
  vende dos veces.
- Conflictos claros: los asientos perdidos devuelven 409 al mapa conservando el resto, y los
  precios cambiados devuelven 409 al resumen.
- Código `ECR-XXXXXXXX` aleatorio y comprobante con patrón PRG.

Es la operación crítica del sistema ([research.md](research.md)).

## Technical Context

Igual que [001/plan.md](../001-acceso-usuarios/plan.md#technical-context). Particularidades:

**Storage**: tablas `Compras` y `Boletos` (migración `AgregarComprasYBoletos`)

**Performance Goals**: confirmación en menos de 300 ms en el servidor; endpoint de
disponibilidad en menos de 50 ms y menos de 1 KB; compra de 4 asientos en menos de 1 min de
interacción (SC-001)

**Constraints**: sin reservas temporales; sin pago; venta final; mapa de 316 px de ancho como
máximo (SC-005)

**Scale/Scope**: 1 controlador, 4 vistas, 1 endpoint JSON, 1 componente Alpine y 2 entidades

**Dependencias**: 003 (evento, zonas, `AdmiteVentas`); 001 (sesión y `ValidadorSesion`).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio / sección | Cumplimiento | Estado |
|---|---|---|
| I. Clean Architecture | `ComprasController` delgado → `IServicioCompras`; `IRepositorioCompras`, `IGeneradorCodigoCompra` e `IUnidadDeTrabajo` como abstracciones | ✅ |
| I. AutoMapper | `PerfilMapeoCompras` (`Compra` → `CompraConfirmadaDto`; `ProjectTo<ComprobanteDto>` vía las navegaciones `Compra.Evento` y `Boleto.Zona`; `Evento` → `MapaAsientosDto`); las líneas del resumen se calculan | ✅ |
| II. `Respuesta<T>` | Los 5 métodos; conflicto → 409 con `ConflictoCompraDto`; comprobante ajeno → 404 | ✅ |
| II. Reglas en Domain | `Compra.Crear` asigna zona y precio por fila, valida rango, repetidos, vendidos y estado del evento | ✅ |
| III. Integridad | **Índice único (`EventoId`, `Fila`, `Numero`) + compra en transacción**; disponibilidad validada al confirmar; choque → 409 con los asientos; boletos nunca se borran | ✅ |
| IV. Calidad | Async con `CancellationToken`; lecturas `AsNoTracking`; `CancellationToken` del request en el polling | ✅ |
| IV. Pruebas | **Integración de unicidad de asientos y de compra concurrente** (exigidas); unitarias de `Compra` y del servicio | ✅ |
| V. Documentación | Secuencias abajo; ER, clases y estados del asiento actualizados | ✅ |
| Seguridad | Solo con sesión; antiforgery; validación del lado del servidor de cada asiento (no se confía en el cliente); comprobantes solo del dueño | ✅ |

**Re-check post-diseño**: sin violaciones.

## Diagramas de secuencia

### Confirmar compra (US2, US3, FR-005 a FR-009, FR-014)

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario
    participant C as ComprasController
    participant S as ServicioCompras
    participant RC as IRepositorioCompras
    participant RE as IRepositorioEventos
    participant UW as IUnidadDeTrabajo
    participant G as IGeneradorCodigoCompra
    participant DB as SQLite
    U->>C: POST /compras/eventos/{id}/confirmar (asientos, precios, token)
    C->>S: ConfirmarCompraAsync(compradorId, dto)
    S->>S: validar formato
    alt sin asientos, repetidos o token vacío
        S-->>C: 400
    end
    S->>RC: ObtenerPorTokenAsync(compradorId, token)
    alt ya existe (doble clic o reenvío)
        S-->>C: 200 mismo código
    end
    S->>UW: IniciarTransaccionAsync() (BEGIN IMMEDIATE)
    S->>RE: ObtenerConZonasAsync(id)
    alt inexistente, eliminado, borrador o cancelado
        S-->>C: 400 "El evento ya no está disponible" (rollback)
    end
    S->>RC: ObtenerAsientosVendidosAsync(id)
    S->>S: evento.AdmiteVentas(ahora, vendidos)
    alt hora de inicio alcanzada
        S-->>C: 400 "La venta de este evento está cerrada"
    else agotado
        S-->>C: 400 "Evento agotado"
    end
    alt asientos fuera de la distribución
        S-->>C: 400 sin registrar nada
    else alguno ya vendido
        S-->>C: 409 AsientosNoDisponibles [B-4, B-5] + selección restante
        C-->>U: mapa actualizado con el resto seleccionado
    else precio de zona distinto del mostrado
        S-->>C: 409 PreciosCambiados + resumen actualizado
        C-->>U: resumen con el nuevo total, confirmar de nuevo
    end
    S->>G: Generar()
    S->>S: Compra.Crear(evento, comprador, asientos, vendidos, código, token, ahora)
    S->>UW: GuardarCambiosAsync()
    UW->>DB: INSERT Compras y Boletos
    alt índice único violado (defensa en profundidad)
        S-->>C: 409 AsientosNoDisponibles (recalculados)
    else código duplicado
        S->>G: Generar() (hasta 3 intentos)
    end
    S->>UW: ConfirmarAsync() (COMMIT)
    S-->>C: 200 {Codigo}
    C-->>U: 302 /compras/{codigo} (PRG) → "¡Compra realizada!"
```

### Actualización periódica del mapa (FR-016)

```mermaid
sequenceDiagram
    autonumber
    participant M as Mapa (Alpine.js)
    participant C as ComprasController
    participant S as ServicioCompras
    participant RC as IRepositorioCompras
    participant DB as SQLite
    loop cada 15 s con la pestaña visible
        M->>C: GET /compras/eventos/{id}/disponibilidad
        C->>S: ObtenerDisponibilidadAsync(id)
        S->>RC: ObtenerAsientosVendidosAsync(id)
        RC->>DB: SELECT Fila, Numero FROM Boletos WHERE EventoId = id
        S-->>C: 200 {admiteVentas, mensaje, vendidos}
        C-->>M: JSON (no-store)
        alt un seleccionado ahora está vendido
            M->>M: quitarlo, recalcular el total, aviso "El asiento B-4 acaba de venderse"
        end
        alt admiteVentas = false
            M->>M: mostrar el mensaje y deshabilitar "Continuar"
        end
        alt error de red
            M->>M: conservar el último estado y reintentar en el siguiente ciclo
        end
    end
```

## Project Structure

### Documentation (this feature)

```text
specs/005-compra-asientos/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── rutas.md
│   └── servicios.md
└── tasks.md
```

### Source Code (repository root)

```text
src/EventosCostaRica.Domain/
└── Compras/                         # Compra, Boleto, PosicionAsiento
src/EventosCostaRica.Application/
├── Abstracciones/                   # IRepositorioCompras, IGeneradorCodigoCompra
└── Compras/                         # Dtos/, Validadores/, ServicioCompras, PerfilMapeoCompras
src/EventosCostaRica.Infrastructure/
├── Persistencia/Configuraciones/    # CompraConfiguracion, BoletoConfiguracion (índices únicos)
├── Persistencia/Repositorios/       # RepositorioCompras, ConsultaVentas (implementación real)
├── Compras/GeneradorCodigoCompra.cs
└── Semilla/SemillaCompras.cs
src/EventosCostaRica.Web/
├── Controllers/ComprasController.cs
├── Models/Compras/
├── Views/Compras/                   # Mapa, Resumen, Comprobante, NoDisponible, _Asiento
└── wwwroot/js/mapa-asientos.js      # componente Alpine (selección, total, polling)
tests/
├── EventosCostaRica.UnitTests/Domain/CompraPruebas.cs
├── EventosCostaRica.UnitTests/Application/ServicioComprasPruebas.cs
└── EventosCostaRica.IntegrationTests/
    ├── Persistencia/{UnicidadAsientosPruebas, CompraConcurrentePruebas}.cs
    └── Web/ComprasPruebas.cs
```

**Structure Decision**: módulo `Compras` en cada capa; el componente Alpine vive en un archivo
JS propio porque el mapa tiene lógica de selección, total y polling.

## Complexity Tracking

Sin violaciones que justificar.
