# Implementation Plan: Mis Boletos

**Branch**: `006-mis-boletos` | **Date**: 2026-10-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/006-mis-boletos/spec.md`

## Summary

Pantalla donde cada usuario con sesión ve **solo sus** boletos, agrupados por evento:
- Pestañas Próximos y Pasados según la fecha vigente; los cancelados futuros siguen en
  Próximos.
- Estado Vigente, Reprogramado (con los datos originales), Finalizado o Evento cancelado.
- Asientos con zona y precio pagado, compras desplegables con enlace al comprobante (005) y
  enlace al detalle público (004).

Es solo de lectura: dos consultas acotadas por página de 10 eventos ([research.md](research.md)).

## Technical Context

Igual que [001/plan.md](../001-acceso-usuarios/plan.md#technical-context). Particularidades:

**Storage**: sin cambios de esquema; usa `Compras (CompradorId)` de 005

**Performance Goals**: menos de 300 ms en el servidor con 50 compras por usuario; el usuario
identifica su próximo evento en menos de 10 s (SC-001)

**Constraints**: aislamiento estricto por comprador (SC-003)

**Scale/Scope**: 1 controlador, 1 vista con parciales y 1 servicio de lectura

**Dependencias**: 005 (compras, boletos y comprobante), 003 (estados y reprogramación) y 004
(formatos y detalle).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio / sección | Cumplimiento | Estado |
|---|---|---|
| I. Clean Architecture | `MisBoletosController` delgado → `IServicioMisBoletos` → `IRepositorioMisBoletos` (lectura) | ✅ |
| I. AutoMapper | `PerfilMapeoMisBoletos`: `ProjectTo` de `Evento` → datos de la tarjeta y de `Compra` → `CompraResumenDto` con `BoletoDto` (vía `Boleto.Zona`) (001 R19) | ✅ |
| II. `Respuesta<T>` | `ObtenerAsync` devuelve `Respuesta<MisBoletosDto>`; comprobante ajeno → 404 (005) | ✅ |
| III. Integridad | Los boletos nunca se borran; los de eventos cancelados se muestran con su estado | ✅ |
| IV. Calidad | `AsNoTracking`, dos consultas acotadas, async | ✅ |
| IV. Pruebas | Unitarias del servicio; integración de agrupación, pestañas y aislamiento | ✅ |
| V. Documentación | Secuencia abajo; flujo 7 de `flujos-usuario.md` vigente | ✅ |
| Seguridad | `usuarioId` solo desde los claims; filtro por comprador en toda consulta | ✅ |

**Re-check post-diseño**: sin violaciones.

## Diagrama de secuencia

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario
    participant C as MisBoletosController
    participant S as ServicioMisBoletos
    participant R as IRepositorioMisBoletos
    participant DB as SQLite
    U->>C: GET /mis-boletos?pestana=proximos&pagina=1
    C->>C: usuarioId desde los claims
    C->>S: ObtenerAsync(usuarioId, filtro)
    S->>S: validar filtro
    alt filtro inválido
        S->>S: usar Próximos, página 1
    end
    S->>R: TieneComprasAsync(usuarioId)
    alt sin compras
        S-->>C: 200 TieneCompras = false
        C-->>U: "Aún no tienes boletos" + enlace a la cartelera
    end
    S->>R: ListarAsync(usuarioId, pestaña, página, ahora)
    R->>DB: 1) ids de eventos agrupados (WHERE CompradorId, FechaInicio > ahora, LIMIT 10)
    R->>DB: 2) eventos, compras y boletos de esos ids
    R-->>S: ResultadoPaginado<EventoConBoletosDto>
    S->>S: calcular EstadoEventoComprado (precedencia R3)
    S-->>C: 200 MisBoletosDto
    C-->>U: tarjetas con estado, asientos y compras
    U->>C: clic "Ver comprobante" → GET /compras/{codigo} (005)
    Note over C: Compra ajena o inexistente → 404 "Compra no encontrada"
```

## Project Structure

### Documentation (this feature)

```text
specs/006-mis-boletos/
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
src/EventosCostaRica.Application/
├── Abstracciones/IRepositorioMisBoletos.cs
└── MisBoletos/                     # Dtos/, ServicioMisBoletos, PestanaMisBoletos, EstadoEventoComprado
src/EventosCostaRica.Infrastructure/
└── Persistencia/Repositorios/RepositorioMisBoletos.cs
src/EventosCostaRica.Web/
├── Controllers/MisBoletosController.cs
└── Views/MisBoletos/               # Index, _TarjetaEventoComprado
tests/
├── EventosCostaRica.UnitTests/Application/ServicioMisBoletosPruebas.cs
└── EventosCostaRica.IntegrationTests/Persistencia/MisBoletosPruebas.cs
```

**Structure Decision**: módulo `MisBoletos` de solo lectura, con repositorio de consultas
propio (mismo patrón que la cartelera de 004).

## Complexity Tracking

| Desviación | Por qué se necesita | Alternativa más simple descartada porque |
|---|---|---|
| Repositorio de lectura `IRepositorioMisBoletos` que no corresponde a un agregado | La pantalla agrupa compras y boletos del usuario por evento, cruzando los agregados `Compra` y `Evento` | Cargar las compras completas desde `IRepositorioCompras` y agrupar en memoria rompe la paginación por evento y trae más datos de los necesarios |
