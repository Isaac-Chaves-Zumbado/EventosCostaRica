---

description: "Lista de tareas para implementar Compra de Boletos"
---

# Tasks: Compra de Boletos

**Input**: Documentos de diseño en `/specs/005-compra-asientos/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md).
Requiere 001 (Foundational, US1) y 003 (Phase 2 y US2 para tener eventos publicados).

**Tests**: INCLUIDOS. La constitución IV exige integración de **unicidad de asientos** y de
**compra concurrente**.

**Organization**: tareas agrupadas por historia de usuario.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: paralelizable · **[Story]**: US1…US4 de esta spec

---

## Phase 1: Setup

- [X] T001 Crear la rama `feature/005-compra-asientos` desde `dev`; verificar `dotnet build` y `dotnet test`

---

## Phase 2: Foundational (prerrequisitos bloqueantes)

**Purpose**: esquema de compras y boletos con la garantía de unicidad, conteo real de ventas, generador de códigos y esqueleto del módulo

**⚠️ CRITICAL**: ninguna historia de 005, 006 o 007 empieza antes de cerrar esta fase

- [X] T002 [P] Crear `readonly record struct PosicionAsiento(int Fila, int Numero)` con `ToString()` → "B-4" (usa `FilaHelper`) y `static Resultado<PosicionAsiento> Parsear(string)` en `src/EventosCostaRica.Domain/Compras/PosicionAsiento.cs`
- [X] T003 [P] Crear `Boleto` (`CompraId`, `EventoId`, `ZonaId`, `Fila` 1–10, `Numero` 1–10, `PrecioPagado` "Precio de la zona al confirmar; nunca cambia") y `Compra` (`Codigo` (12) "ECR- + 8 de 23456789ABCDEFGHJKMNPQRSTUVWXYZ; único", `CompradorId`, `EventoId`, `FechaCompra`, `Total` "Suma de PrecioPagado", `TokenIdempotencia`, `Boletos`) con setters privados y las navegaciones de solo lectura `Compra.Evento` y `Boleto.Zona` en `src/EventosCostaRica.Domain/Compras/`
- [X] T004 [P] Prueba unitaria de `PosicionAsiento` ("A-1", "J-10", "K-1" inválido, "A-0" inválido, texto basura) en `tests/EventosCostaRica.UnitTests/Domain/PosicionAsientoPruebas.cs`
- [X] T005 Crear `CompraConfiguracion` y `BoletoConfiguracion` en `src/EventosCostaRica.Infrastructure/Persistencia/Configuraciones/`:
  - `Boletos`: **UNIQUE (`EventoId`, `Fila`, `Numero`)**, INDEX (`CompraId`) e INDEX (`ZonaId`).
  - `Compras`: UNIQUE (`Codigo`), UNIQUE (`CompradorId`, `TokenIdempotencia`), INDEX (`CompradorId`), INDEX (`EventoId`) e INDEX (`FechaCompra`).
  - Todas las FK con `Restrict`, incluida `CompradorId` → `AspNetUsers`.
- [X] T006 Agregar los `DbSet` `Compras` y `Boletos` a `AppDbContext` y generar la migración `AgregarComprasYBoletos` en `src/EventosCostaRica.Infrastructure/Persistencia/`
- [X] T007 [P] Prueba de integración **obligatoria** `UnicidadAsientosPruebas`: insertar directamente dos boletos con el mismo (`EventoId`, `Fila`, `Numero`) lanza la violación del índice único; el mismo asiento en otro evento sí se permite, en `tests/EventosCostaRica.IntegrationTests/Persistencia/UnicidadAsientosPruebas.cs`
- [X] T008 Reemplazar la implementación provisional de `ConsultaVentas` (003 T011): `ContarBoletosAsync` con `COUNT`, y `ContarPorEventosAsync` y `ContarPorZonaAsync` con `GROUP BY` sobre `Boletos`; así `RepositorioEventos` (003 T035) y `RepositorioCartelera` (004 T010/T020) muestran ventas reales y el filtro "Agotado" de 003 usa la subconsulta real, en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/ConsultaVentas.cs`
- [X] T009 [P] Crear `IGeneradorCodigoCompra` en `src/EventosCostaRica.Application/Abstracciones/IGeneradorCodigoCompra.cs` y `GeneradorCodigoCompra` (`"ECR-" + RandomNumberGenerator.GetString("23456789ABCDEFGHJKMNPQRSTUVWXYZ", 8)`) en `src/EventosCostaRica.Infrastructure/Compras/GeneradorCodigoCompra.cs`; registrarlo en DI
- [X] T010 [P] Prueba unitaria de `GeneradorCodigoCompra` (formato `^ECR-[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{8}$` y sin repetidos en 10.000 códigos) en `tests/EventosCostaRica.UnitTests/Application/GeneradorCodigoCompraPruebas.cs`
- [X] T011 Crear `IRepositorioCompras : IRepositorio<Compra>` (contracts/servicios.md) en `src/EventosCostaRica.Application/Abstracciones/IRepositorioCompras.cs` y `RepositorioCompras` con `ObtenerAsientosVendidosAsync(eventoId)` (`HashSet<PosicionAsiento>` con `AsNoTracking`) en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioCompras.cs`
- [X] T012 [P] Crear los DTOs de data-model.md (`MapaAsientosDto`, `ZonaMapaDto`, `DisponibilidadDto`, `SeleccionAsientosDto`, `ResumenCompraDto`, `LineaResumenDto`, `ConfirmarCompraDto`, `ConflictoCompraDto`, `CompraConfirmadaDto` y `ComprobanteDto`) en `src/EventosCostaRica.Application/Compras/Dtos/`
- [X] T013 Crear `IServicioCompras` (con `///`) y el esqueleto de `ServicioCompras` registrado en DI en `src/EventosCostaRica.Application/Compras/`; crear `ComprasController : ControladorBase` con `[Authorize(Policy = Politicas.UsuarioAutenticado)]` en `src/EventosCostaRica.Web/Controllers/ComprasController.cs`

**Checkpoint**: la base garantiza un boleto por asiento; las ventas se cuentan de verdad en 003 y 004.

---

## Phase 3: User Story 1 - Seleccionar asientos en el mapa (Priority: P1) 🎯 MVP

**Goal**: mapa accesible por zona con Disponible, Vendido y Seleccionado, total en vivo y actualización cada 15 s.

**Independent Test**: seleccionar 3 asientos de 2 zonas y verificar el total; ver aparecer en 15 s como vendido un asiento comprado en otro navegador (quickstart #1-4, #12).

### Tests for User Story 1

- [X] T014 [P] [US1] Prueba unitaria de `ObtenerMapaAsync` (404 inexistente o eliminado; `AdmiteVentas` y `Mensaje` según el estado; zonas con color asignado en orden; vendidos como "A-1") y de `ObtenerDisponibilidadAsync` en `tests/EventosCostaRica.UnitTests/Application/ServicioComprasMapaPruebas.cs`
- [X] T015 [P] [US1] Prueba de integración: `GET /compras/eventos/{id}/disponibilidad` con sesión devuelve el JSON de contracts/rutas.md con `Cache-Control: no-store`; sin sesión redirige al login, en `tests/EventosCostaRica.IntegrationTests/Web/DisponibilidadPruebas.cs`

### Implementation for User Story 1

- [X] T016 [US1] Implementar `ServicioCompras.ObtenerMapaAsync` y `ObtenerDisponibilidadAsync` (estado con `Evento.AdmiteVentas`; mensajes "El evento ya no está disponible", "La venta de este evento está cerrada" y "Evento agotado") en `src/EventosCostaRica.Application/Compras/ServicioCompras.cs`
- [X] T017 [US1] Agregar las acciones `Mapa` GET (`/compras/eventos/{id:int}?seleccion=`; preselecciona solo los asientos aún disponibles) y `Disponibilidad` GET (JSON con `[ResponseCache(NoStore = true)]`) en `src/EventosCostaRica.Web/Controllers/ComprasController.cs`
- [X] T018 [P] [US1] Crear `Views/Compras/_Asiento.cshtml` (un `<button type="button">` de 28 px con `aria-pressed`, `aria-label="Fila A, asiento 5, zona VIP, ₡25.000, disponible"`, `disabled` si está vendido y estado por color y por ícono) en `src/EventosCostaRica.Web/Views/Compras/_Asiento.cshtml`
- [X] T019 [US1] Crear `Views/Compras/Mapa.cshtml` en `src/EventosCostaRica.Web/Views/Compras/Mapa.cshtml`:
  - Franja "ESCENARIO", rejilla `Filas × AsientosPorFila` con letras A–J y números, y leyenda de zonas con precio.
  - Lista de seleccionados con cantidad y total.
  - Botón "Continuar" deshabilitado sin selección.
  - Formulario POST a `resumen` con campos ocultos `asientos`.
  - Fallback sin JavaScript con casillas.
- [X] T020 [US1] Crear el componente Alpine `mapaAsientos` en `src/EventosCostaRica.Web/wwwroot/js/mapa-asientos.js` (research R5):
  - Seleccionar y deseleccionar con clic, Enter o Espacio; total en colones.
  - `fetch` de disponibilidad cada 15 s solo con `document.visibilityState === "visible"`.
  - Un seleccionado que aparece vendido se quita y se recalcula el total, con el toast "El asiento B-4 acaba de venderse".
  - Si `admiteVentas=false`, mostrar el mensaje y deshabilitar "Continuar".
  - Si falla la red, conservar el último estado.
  - Incluirlo en `Mapa.cshtml`.

**Checkpoint**: "escoger asientos" del enunciado (FR-002, FR-003, FR-015, FR-016).

---

## Phase 4: User Story 2 - Revisar y confirmar la compra (Priority: P1)

**Goal**: resumen con token, confirmación atómica dentro de una transacción inmediata, código `ECR-` y comprobante con PRG.

**Independent Test**: confirmar 2 asientos → comprobante con código, evento, fecha, asientos y total; en otro navegador aparecen vendidos (quickstart #5, #6, #9).

### Tests for User Story 2

- [X] T021 [P] [US2] Prueba unitaria `CompraPruebas`:
  - Zona y `PrecioPagado` según la fila.
  - `Total` = suma de precios.
  - Errores: sin asientos ("Selecciona al menos un asiento"), repetidos, fuera de la distribución ("El asiento K-11 no existe en este evento"), vendidos y evento que no admite ventas.
  - Archivo: `tests/EventosCostaRica.UnitTests/Domain/CompraPruebas.cs`.
- [X] T022 [P] [US2] Prueba unitaria `ServicioComprasConfirmarPruebas` en `tests/EventosCostaRica.UnitTests/Application/ServicioComprasConfirmarPruebas.cs`:
  - Orden de validaciones de research R2.
  - Token existente → 200 con el mismo código sin crear otra compra.
  - Colisión de código → reintento hasta 3 veces y luego 500.
  - La transacción se confirma solo en el camino feliz.
- [X] T023 [P] [US2] Prueba de integración `ComprasPruebas` en `tests/EventosCostaRica.IntegrationTests/Web/ComprasPruebas.cs`:
  - Resumen → confirmar → 302 a `/compras/{codigo}`.
  - Reenviar el mismo POST no duplica la compra.
  - Comprobante de otro usuario → 404 "Compra no encontrada".
  - Al vender el último asiento, el evento figura como Agotado.
- [X] T024 [P] [US2] Prueba unitaria `ServicioComprasResumenComprobantePruebas`: `PrepararResumenAsync` → 200 con líneas, zona, precio, total y `TokenCompra` nuevo; 400 sin asientos; 404 evento inexistente. `ObtenerComprobanteAsync` → 200 propio y 404 "Compra no encontrada" si no existe o es ajeno. En `tests/EventosCostaRica.UnitTests/Application/ServicioComprasResumenComprobantePruebas.cs`

### Implementation for User Story 2

- [X] T025 [US2] Implementar `static Resultado<Compra> Crear(evento, compradorId, asientos, vendidos, codigo, token, ahora)` con las reglas de data-model.md en `src/EventosCostaRica.Domain/Compras/Compra.cs`
- [X] T026 [P] [US2] Crear `SeleccionAsientosDtoValidador` (al menos un asiento, sin repetidos, formato "A-1") y `ConfirmarCompraDtoValidador` (lo mismo más `TokenCompra` no vacío y `PreciosZonaMostrados` presentes) en `src/EventosCostaRica.Application/Compras/Validadores/`
- [X] T027 [US2] Implementar `ServicioCompras.PrepararResumenAsync`: validar → cargar el evento → verificar estado y asientos dentro de la distribución → calcular líneas, zona, precio, cantidad y total → `PreciosZona` → `TokenCompra = Guid.NewGuid()` → 200, en `src/EventosCostaRica.Application/Compras/ServicioCompras.cs`
- [X] T028 [US2] Implementar `ServicioCompras.ConfirmarCompraAsync` (camino feliz e idempotencia) en `src/EventosCostaRica.Application/Compras/ServicioCompras.cs`:
  1. Validar.
  2. `ObtenerPorTokenAsync` → si ya existe, 200 con el mismo código.
  3. `IniciarTransaccionAsync`.
  4. Cargar el evento con zonas y los asientos vendidos.
  5. `Compra.Crear` con el código de `IGeneradorCodigoCompra`.
  6. Guardar (ante una violación del UNIQUE de `Codigo`, regenerar hasta 3 veces).
  7. `ConfirmarAsync` → 200 `CompraConfirmadaDto`.
- [X] T029 [US2] Implementar `RepositorioCompras.ObtenerPorTokenAsync` y `ObtenerComprobanteAsync(codigo, compradorId)` (`ProjectTo<ComprobanteDto>` con `PerfilMapeoCompras` vía `Compra.Evento` y `Boleto.Zona`, estado derivado del evento) y `ServicioCompras.ObtenerComprobanteAsync` (404 "Compra no encontrada" si no existe o es ajena), en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioCompras.cs` y `src/EventosCostaRica.Application/Compras/ServicioCompras.cs`
- [X] T030 [US2] Agregar las acciones `Resumen` POST, `Confirmar` POST (éxito → `TempData["CompraNueva"]` + `RedirectToAction(Comprobante)`) y `Comprobante` GET (`/compras/{codigo}`) en `src/EventosCostaRica.Web/Controllers/ComprasController.cs`
- [X] T031 [P] [US2] Crear `Views/Compras/Resumen.cshtml` (evento, fecha, lugar, tabla de asientos, zona y precio, cantidad, total; campos ocultos `asientos`, `preciosZona[zonaId]` y `tokenCompra`; "Confirmar compra" se deshabilita al enviar con Alpine; "Volver a elegir asientos" → mapa con `?seleccion=`) y `Comprobante.cshtml` ("¡Compra realizada!" si viene de confirmar; código, fecha de compra, evento, fecha, lugar, asientos, total y enlace a "Mis boletos") en `src/EventosCostaRica.Web/Views/Compras/`

**Checkpoint**: "comprarlos" del enunciado (FR-004, FR-009, FR-010, FR-014; SC-003).

---

## Phase 5: User Story 3 - Conflicto de asientos al confirmar (Priority: P1)

**Goal**: si alguien compró antes, no se compra nada, el usuario ve qué asientos perdió y conserva el resto; si cambió un precio, debe reconfirmar.

**Independent Test**: dos usuarios confirman el mismo asiento: solo uno obtiene el boleto y el otro recibe el aviso (quickstart #7, #8).

### Tests for User Story 3

- [X] T032 [P] [US3] Prueba de integración **obligatoria** `CompraConcurrentePruebas`: SQLite en archivo temporal y 10 tareas paralelas, cada una con su propio scope de DI, que confirman el mismo asiento → exactamente 1 boleto y 9 respuestas 409 `AsientosNoDisponibles` (SC-002), en `tests/EventosCostaRica.IntegrationTests/Persistencia/CompraConcurrentePruebas.cs`
- [X] T033 [P] [US3] Prueba unitaria `ServicioComprasConflictoPruebas`: asientos vendidos → 409 con `AsientosNoDisponibles = [B-4, B-5]` y `SeleccionRestante`; precio de zona distinto → 409 `PreciosCambiados` con `ResumenActualizado`; el conflicto de asientos tiene prioridad sobre el de precio, en `tests/EventosCostaRica.UnitTests/Application/ServicioComprasConflictoPruebas.cs`

### Implementation for User Story 3

- [X] T034 [US3] Agregar a `ConfirmarCompraAsync` (y a `PrepararResumenAsync` para los vendidos) los pasos 6 y 7 de research R2:
  - Intersección de la selección con los vendidos → 409 `ConflictoCompraDto{AsientosNoDisponibles, SeleccionRestante}` con el mensaje "Estos asientos ya no están disponibles: B-4, B-5".
  - Comparar `PreciosZonaMostrados` con los precios vigentes → 409 `PreciosCambiados` con el resumen recalculado.
  - Traducir `DbUpdateException` por el índice de `Boletos` a 409, recalculando los asientos en conflicto.
  - Archivo: `src/EventosCostaRica.Application/Compras/ServicioCompras.cs` (más un helper `EsViolacionUnica` en Infrastructure detrás de la unidad de trabajo).
- [X] T035 [US3] Manejar los 409 en `ComprasController.Confirmar` y `Resumen`: `AsientosNoDisponibles` → `TempData` con el mensaje y `RedirectToAction(Mapa, new { seleccion })`; `PreciosCambiados` → volver a la vista `Resumen` con el resumen actualizado y la alerta "El precio cambió; revisa el nuevo total y confirma de nuevo", en `src/EventosCostaRica.Web/Controllers/ComprasController.cs`

**Checkpoint**: la regla central se cumple (FR-005 a FR-008; SC-002).

---

## Phase 6: User Story 4 - Venta cerrada o no disponible (Priority: P2)

**Goal**: impedir la compra en eventos iniciados, cancelados, en borrador, inexistentes o agotados, y a usuarios desactivados.

**Independent Test**: intentar comprar en un evento finalizado y en uno cancelado (quickstart #10, #11).

### Tests for User Story 4

- [X] T036 [P] [US4] Prueba de integración `VentaCerradaPruebas` en `tests/EventosCostaRica.IntegrationTests/Web/VentaCerradaPruebas.cs`:
  - Abrir la compra de un finalizado → "La venta de este evento está cerrada".
  - Cancelado o borrador → "El evento ya no está disponible".
  - Agotado → "Evento agotado" con enlace al inicio.
  - POST con `asientos=K-11` → 400 sin registros.
  - Un visitante va al login y regresa a la compra.

### Implementation for User Story 4

- [X] T037 [US4] Completar `ConfirmarCompraAsync` con las ramas 3-5 de research R2: estado del evento → 400 con su mensaje; usuario inactivo (vía `IRepositorioUsuarios.ObtenerPorIdAsync`) → 403; asientos fuera de rango → 400, en `src/EventosCostaRica.Application/Compras/ServicioCompras.cs`
- [X] T038 [US4] En `ComprasController`: si el mapa no admite ventas, renderizar `NoDisponible`; un 403 al confirmar → `SignOutAsync` + redirección al login con `motivo=desactivada`, en `src/EventosCostaRica.Web/Controllers/ComprasController.cs`
- [X] T039 [P] [US4] Crear `Views/Compras/NoDisponible.cshtml` (mensaje según el estado, enlace al inicio y al detalle) en `src/EventosCostaRica.Web/Views/Compras/NoDisponible.cshtml`

**Checkpoint**: SC-004 se cumple.

---

## Phase 7: Polish & Cross-Cutting Concerns

- [X] T040 Crear `SemillaCompras` (research R9: compras de los clientes demo y el admin; ventas parciales en 2 eventos futuros, el evento agotado completo, y compras en el finalizado y en el cancelado creadas con un `ahora` anterior; idempotente por evento demo) e invocarla después de `SemillaEventos`, en `src/EventosCostaRica.Infrastructure/Semilla/SemillaCompras.cs`
- [X] T041 [P] Actualizar `docs/diagramas/er.md` y `clases-dominio.md` según la migración; revisar `estados.md` (Asiento, Boleto) y `flujos-usuario.md` (flujo 6); actualizar `README.md` (patrones: Idempotency Key, transacción + índice único, PRG)
- [X] T042 [P] Verificar en 360 px que el mapa 10×10 no tiene desplazamiento horizontal y que el recorrido con teclado y lector de pantalla es completo (SC-005, FR-015)
- [X] T043 Ejecutar `dotnet build` sin warnings y `dotnet test`; validar los 12 escenarios de `quickstart.md`

---

## Dependencies & Execution Order

- **Phase 2** depende de 001 y 003 (Phase 2) y BLOQUEA 005, 006 y 007. T008 también completa 003 y 004.
- **US1** → **US2** (necesita el mapa para llegar al resumen) → **US3** (extiende la confirmación) → **US4** (completa las ramas de estado).
- `ServicioCompras.cs` lo tocan T016, T027–T029, T034 y T037: hacerlas en secuencia.

### Parallel Opportunities

- Phase 2: T002–T004, T007, T009, T010 y T012 en paralelo.
- Todas las pruebas marcadas [P] de cada historia en paralelo; vistas en paralelo con los servicios.

## Parallel Example: User Story 2

```text
Task: "T021 CompraPruebas"
Task: "T022 ServicioComprasConfirmarPruebas"
Task: "T023 ComprasPruebas (integración)"
Task: "T026 Validadores de selección y confirmación"
Task: "T031 Vistas Resumen y Comprobante"
```

## Implementation Strategy

- **MVP**: Phase 2 + US1 + US2 + US3, porque sin la garantía de conflicto no se puede entregar la compra.
- **Incremental**: US4 → semilla demo → pulido.
