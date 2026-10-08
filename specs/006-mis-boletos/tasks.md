---

description: "Lista de tareas para implementar Mis Boletos"
---

# Tasks: Mis Boletos

**Input**: Documentos de diseño en `/specs/006-mis-boletos/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md).
Requiere 001 (Foundational, US1), 003 (Phase 2), 004 (T002 `FormatoCostaRica`, US3 detalle) y
005 (Phase 2 y US2 comprobante).

**Tests**: INCLUIDOS (constitución IV).

**Organization**: tareas agrupadas por historia de usuario.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: paralelizable · **[Story]**: US1…US4 de esta spec

---

## Phase 1: Setup

- [ ] T001 Crear la rama `feature/006-mis-boletos` desde `dev`; verificar que existen compras demo (005 T040)

---

## Phase 2: Foundational (prerrequisitos bloqueantes)

- [ ] T002 [P] Crear los enums `PestanaMisBoletos { Proximos, Pasados }` y `EstadoEventoComprado { Vigente, Reprogramado, Finalizado, EventoCancelado }`, y los DTOs `FiltroMisBoletosDto`, `MisBoletosDto`, `EventoConBoletosDto`, `BoletoDto` y `CompraResumenDto` según data-model.md en `src/EventosCostaRica.Application/MisBoletos/`
- [ ] T003 [P] Crear `IRepositorioMisBoletos` (`ListarAsync(usuarioId, pestana, pagina, ahora)`, `TieneComprasAsync(usuarioId)`) en `src/EventosCostaRica.Application/Abstracciones/IRepositorioMisBoletos.cs` e `IServicioMisBoletos` en `src/EventosCostaRica.Application/MisBoletos/IServicioMisBoletos.cs`, con `///`
- [ ] T004 Crear `MisBoletosController : ControladorBase` con `[Authorize(Policy = Politicas.UsuarioAutenticado)]` y `[Route("mis-boletos")]`; el `usuarioId` sale solo de `UsuarioActualId` (claims), en `src/EventosCostaRica.Web/Controllers/MisBoletosController.cs`

---

## Phase 3: User Story 1 - Ver mis próximos boletos (Priority: P1) 🎯 MVP

**Goal**: pestaña Próximos con una tarjeta por evento que agrupa todas las compras del usuario, solo sus boletos.

**Independent Test**: cliente demo → Mis boletos → cada evento próximo con nombre, fecha, lugar y todos sus asientos (quickstart #1-5).

### Tests for User Story 1

- [ ] T005 [P] [US1] Prueba de integración `MisBoletosPruebas` en `tests/EventosCostaRica.IntegrationTests/Persistencia/MisBoletosPruebas.cs`:
  - Dos compras del mismo evento → una tarjeta con todos los asientos.
  - Solo aparecen compras del usuario.
  - Paginación de 10 **eventos**, no de boletos.
  - Orden ascendente en Próximos.
  - `TieneComprasAsync` false para un usuario nuevo.
- [ ] T006 [P] [US1] Prueba de integración: `/mis-boletos` sin sesión → login; un usuario sin compras ve "Aún no tienes boletos" con enlace a `/`, en `tests/EventosCostaRica.IntegrationTests/Web/MisBoletosWebPruebas.cs`

### Implementation for User Story 1

- [ ] T007 [US1] Implementar `RepositorioMisBoletos.ListarAsync` en dos consultas `AsNoTracking` (research R1), en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioMisBoletos.cs`:
  1. Ids de eventos con `Compras WHERE CompradorId = @usuario` agrupados por `EventoId`, filtrados por Próximos (`FechaInicio > ahora`, ascendente; Pasados llega en T016) y paginados de 10 en 10, más el total.
  2. `ProjectTo` con `PerfilMapeoMisBoletos` (en `src/EventosCostaRica.Application/MisBoletos/PerfilMapeoMisBoletos.cs`) de los datos del evento y de las compras con boletos (asiento "A-5", zona, `PrecioPagado`) de esos ids.
  - Implementar también `TieneComprasAsync`.
- [ ] T008 [US1] Implementar `ServicioMisBoletos.ObtenerAsync` (filtro inválido → Próximos, página 1; `TieneCompras`; 200) y registrarlo en DI, en `src/EventosCostaRica.Application/MisBoletos/ServicioMisBoletos.cs`
- [ ] T009 [US1] Implementar la acción `Index` GET (`?pestana=proximos|pasados&pagina=`) en `src/EventosCostaRica.Web/Controllers/MisBoletosController.cs`
- [ ] T010 [P] [US1] Crear `Views/MisBoletos/Index.cshtml` (`tabs` de daisyUI como enlaces, `_Paginacion`, vacío general → "Aún no tienes boletos" + enlace a la cartelera, pestaña vacía → "No tienes eventos en esta pestaña") y `_TarjetaEventoComprado.cshtml` (banner con fallback y nombre enlazados a `/eventos/{id}` (FR-009), fecha, lugar, cantidad de boletos y lista "A-5 · VIP · ₡25.000") en `src/EventosCostaRica.Web/Views/MisBoletos/`

**Checkpoint**: el módulo "Ver mis boletos" del enunciado funciona.

---

## Phase 4: User Story 2 - Estado del evento en mis boletos (Priority: P1)

**Goal**: insignias Vigente, Reprogramado (lo nuevo destacado y lo original como referencia) y Evento cancelado; los cancelados futuros siguen en Próximos.

**Independent Test**: reprogramar un evento con ventas y cancelar otro; revisar las insignias del comprador (quickstart #6, #7, #11).

### Tests for User Story 2

- [ ] T011 [P] [US2] Prueba unitaria `ServicioMisBoletosPruebas`: precedencia Evento cancelado → Finalizado → Reprogramado → Vigente (un evento reprogramado y luego cancelado se ve "Evento cancelado") en `tests/EventosCostaRica.UnitTests/Application/ServicioMisBoletosPruebas.cs`
- [ ] T012 [P] [US2] Agregar a `MisBoletosPruebas` el caso de un cancelado con fecha futura en Próximos y el precio pagado intacto tras un cambio de precio de zona, en `tests/EventosCostaRica.IntegrationTests/Persistencia/MisBoletosPruebas.cs`

### Implementation for User Story 2

- [ ] T013 [US2] Calcular `EstadoEventoComprado` en `ServicioMisBoletos` (o en una función estática pura `CalcularEstado(evento, ahora)`) con la precedencia de research R3, usando `FechaOriginal` y `LugarOriginal`, en `src/EventosCostaRica.Application/MisBoletos/ServicioMisBoletos.cs`
- [ ] T014 [US2] Mostrar en `_TarjetaEventoComprado.cshtml` el `badge` de estado; en Reprogramado, la fecha y el lugar nuevos destacados y "Antes: …" con los originales; en cancelado, los boletos con el estado "Evento cancelado", en `src/EventosCostaRica.Web/Views/MisBoletos/_TarjetaEventoComprado.cshtml`

**Checkpoint**: SC-002 se cumple.

---

## Phase 5: User Story 3 - Historial de boletos pasados (Priority: P2)

**Goal**: pestaña Pasados con los eventos cuya hora ya llegó (finalizados o cancelados), del más reciente al más antiguo.

**Independent Test**: abrir la pestaña Pasados con el evento finalizado demo (quickstart #8, #9).

### Tests for User Story 3

- [ ] T015 [P] [US3] Agregar a `MisBoletosPruebas` la pestaña Pasados (`FechaInicio <= ahora`, orden descendente) y el paso de Próximos a Pasados al avanzar `FakeTimeProvider`, en `tests/EventosCostaRica.IntegrationTests/Persistencia/MisBoletosPruebas.cs`

### Implementation for User Story 3

- [ ] T016 [US3] Aplicar en `RepositorioMisBoletos.ListarAsync` la condición y el orden de Pasados (`FechaInicio <= ahora`, descendente) junto con los de Próximos (`FechaInicio > ahora`, ascendente) en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioMisBoletos.cs`

**Checkpoint**: las dos pestañas funcionan (FR-003).

---

## Phase 6: User Story 4 - Consultar comprobantes (Priority: P2)

**Goal**: desplegar las compras de cada evento (código, fecha, asientos, total) y abrir su comprobante (solo los propios).

**Independent Test**: con un evento comprado en dos compras, abrir ambos comprobantes; el código de otra persona da "Compra no encontrada" (quickstart #4, #10).

### Tests for User Story 4

- [ ] T017 [P] [US4] Prueba de integración: el `collapse` de compras lista código, fecha, asientos y total; el enlace abre `/compras/{codigo}` (005); un código ajeno → 404 "Compra no encontrada", en `tests/EventosCostaRica.IntegrationTests/Web/MisBoletosWebPruebas.cs`

### Implementation for User Story 4

- [ ] T018 [US4] Agregar a `_TarjetaEventoComprado.cshtml` el `collapse` "Ver compras" con una fila por `CompraResumenDto` (código, fecha de compra en formato es-CR, asientos, total en colones y enlace "Ver comprobante" a `/compras/{codigo}`) en `src/EventosCostaRica.Web/Views/MisBoletos/_TarjetaEventoComprado.cshtml`

**Checkpoint**: las 4 historias de 006 funcionan; SC-003 verificado.

---

## Phase 7: Polish & Cross-Cutting Concerns

- [ ] T019 [P] Revisar `docs/diagramas/flujos-usuario.md` (flujo 7) y `clases-dominio.md` contra el código; actualizar `README.md` si aparece un patrón nuevo
- [ ] T020 Ejecutar `dotnet build` sin warnings y `dotnet test`; validar los 11 escenarios de `quickstart.md` en celular y escritorio

---

## Dependencies & Execution Order

- **Phase 2** depende de 005 (Phase 2). **US1** primero; **US2, US3 y US4** dependen de US1 (misma vista y repositorio) y son independientes entre sí.
- `_TarjetaEventoComprado.cshtml` lo tocan T010, T014 y T018; `RepositorioMisBoletos.cs` lo tocan T007 y T016: hacerlas en secuencia.

### Parallel Opportunities

- T002 y T003 en paralelo; las pruebas [P] de cada historia en paralelo; US2 (servicio) en paralelo con US3 (repositorio).

## Parallel Example: User Story 1

```text
Task: "T005 MisBoletosPruebas (integración de consultas)"
Task: "T006 MisBoletosWebPruebas"
Task: "T010 Vistas Index y _TarjetaEventoComprado"
```

## Implementation Strategy

- **MVP**: Phase 2 + US1 + US2 (boletos próximos con su estado: cumple el enunciado).
- **Incremental**: US3 (pasados) → US4 (comprobantes) → pulido.
