---

description: "Lista de tareas para implementar Cartelera y Detalle de Evento"
---

# Tasks: Cartelera y Detalle de Evento

**Input**: Documentos de diseño en `/specs/004-cartelera-detalle/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md).
Requiere 001 (Foundational, US1) y 003 (Phase 2 y US2 para tener eventos publicados).

**Tests**: INCLUIDOS (constitución IV).

**Organization**: tareas agrupadas por historia de usuario.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: paralelizable · **[Story]**: US1…US3 de esta spec

---

## Phase 1: Setup

- [ ] T001 Crear la rama `feature/004-cartelera-detalle` desde `dev`; verificar que existen eventos publicados (datos demo de 003 T059 o creados a mano)

---

## Phase 2: Foundational (prerrequisitos bloqueantes)

**Purpose**: formatos de Costa Rica, contratos de lectura y controlador público

- [ ] T002 [P] Crear `FormatoCostaRica` en `src/EventosCostaRica.Application/Comun/FormatoCostaRica.cs`:
  - `Fecha(DateTime)` → "sáb 14/11/2026, 8:00 p. m." (cultura `es-CR`, formato `ddd dd/MM/yyyy, h:mm tt`, sin punto final en el día).
  - `Colones(int)` → "₡25.000" (`NumberGroupSeparator="."`, 0 decimales).
  - `Porcentaje(decimal)` → "45,5 %".
- [ ] T003 [P] Prueba unitaria `FormatoCostaRicaPruebas` con las cadenas exactas (incluye 12:00 p. m., ₡0, ₡5.000.000 y 100 %) en `tests/EventosCostaRica.UnitTests/Application/FormatoCostaRicaPruebas.cs`
- [ ] T004 [P] Crear los DTOs `FiltroCarteleraDto`, `EventoTarjetaDto`, `CategoriaOpcionDto`, `CarteleraDto`, `EventoDetallePublicoDto` y `ZonaDisponibilidadDto` según data-model.md en `src/EventosCostaRica.Application/Cartelera/Dtos/`
- [ ] T005 [P] Crear `IRepositorioCartelera` (contracts/servicios.md) en `src/EventosCostaRica.Application/Abstracciones/IRepositorioCartelera.cs` e `IServicioCartelera` en `src/EventosCostaRica.Application/Cartelera/IServicioCartelera.cs`, con `///`
- [ ] T006 Reemplazar el `CarteleraController` temporal de 001 (T065) por uno que hereda de `ControladorBase` con `[AllowAnonymous]` e inyecta `IServicioCartelera`, en `src/EventosCostaRica.Web/Controllers/CarteleraController.cs`
- [ ] T007 [P] Crear el helper Razor `@inject` o las extensiones de vista que exponen `FormatoCostaRica` a las vistas y el parcial `_ImagenBanner.cshtml` (`alt="Banner de {nombre}"`, `loading="lazy"`, `onerror` → `/img/banner-generico.webp`) en `src/EventosCostaRica.Web/Views/Shared/`

**Checkpoint**: formatos probados y controlador público listo.

---

## Phase 3: User Story 1 - Ver próximos eventos (Priority: P1) 🎯 MVP

**Goal**: inicio público con publicados futuros (incluidos los agotados), ordenados por fecha, 12 por página, con tarjetas completas.

**Independent Test**: sin sesión, el inicio muestra solo publicados futuros ordenados por fecha (quickstart #1-3).

### Tests for User Story 1

- [ ] T008 [P] [US1] Prueba de integración `CarteleraPruebas` en `tests/EventosCostaRica.IntegrationTests/Persistencia/CarteleraPruebas.cs`:
  - Excluye borradores, cancelados, eliminados y eventos con `FechaInicio <= ahora`.
  - Incluye los agotados con `Agotado = true`.
  - `PrecioDesde` = precio mínimo de las zonas.
  - Orden por fecha ascendente, 12 por página y página fuera de rango ajustada.
- [ ] T009 [P] [US1] Prueba unitaria `ServicioCarteleraPruebas.ObtenerCarteleraAsync` (200 con lista vacía; con US2, filtro inválido → 400 con cartelera sin filtros) en `tests/EventosCostaRica.UnitTests/Application/ServicioCarteleraPruebas.cs`

### Implementation for User Story 1

- [ ] T010 [US1] Implementar `RepositorioCartelera.ListarProximosAsync(filtro, ahora)` en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioCartelera.cs`:
  - Condiciones: `Publicado`, `FechaInicio > ahora`; orden ascendente; 12 por página.
  - `ProjectTo<EventoTarjetaDto>` con el perfil `PerfilMapeoCartelera` en `src/EventosCostaRica.Application/Cartelera/PerfilMapeoCartelera.cs` (`PrecioDesde` = `Zonas.Min(Precio)`).
  - Vendidos con `IConsultaVentas.ContarPorEventosAsync(ids)` (0 hasta que exista 005); `Agotado` = vendidos ≥ `Filas*AsientosPorFila`.
- [ ] T011 [US1] Implementar `ServicioCartelera.ObtenerCarteleraAsync` (`Pagina` ≥1, consulta y arma `CarteleraDto`; US2 agrega el validador completo y la normalización del texto) y registrarlo en DI, en `src/EventosCostaRica.Application/Cartelera/ServicioCartelera.cs`
- [ ] T012 [US1] Implementar la acción `Index` GET `/` (`?texto=&categoriaId=&pagina=`) en `src/EventosCostaRica.Web/Controllers/CarteleraController.cs`
- [ ] T013 [P] [US1] Crear `Views/Cartelera/_TarjetaEvento.cshtml` (`card` de daisyUI: banner, nombre, "sáb 14/11/2026, 8:00 p. m.", lugar, categoría, "Desde ₡X", `badge` "Agotado" o "Reprogramado") e `Index.cshtml` (rejilla de 1 a 4 columnas responsiva, `_Paginacion`, vacío → "No hay eventos próximos por ahora") en `src/EventosCostaRica.Web/Views/Cartelera/`

**Checkpoint**: la "Página de inicio" del enunciado funciona.

---

## Phase 4: User Story 2 - Buscar y filtrar (Priority: P2)

**Goal**: búsqueda por nombre o lugar sin tildes y filtro por categorías con eventos próximos, conservados al paginar y compartir.

**Independent Test**: buscar "Nacional" + "Concierto" y paginar con los filtros conservados (quickstart #4-5).

### Tests for User Story 2

- [ ] T014 [P] [US2] Prueba de integración `CarteleraFiltrosPruebas` (texto sin tildes ni mayúsculas sobre nombre y lugar, recorte a 100 caracteres, categoría, combinación, y `ListarCategoriasConEventosProximosAsync` solo con categorías que tienen próximos) en `tests/EventosCostaRica.IntegrationTests/Persistencia/CarteleraFiltrosPruebas.cs`

### Implementation for User Story 2

- [ ] T015 [P] [US2] Crear `FiltroCarteleraDtoValidador` (`Pagina` ≥1; `CategoriaId` >0 si viene) y usarlo en `ServicioCartelera`, que además recorta `Texto` a 100 y lo normaliza con `NormalizadorTexto`, en `src/EventosCostaRica.Application/Cartelera/`
- [ ] T016 [US2] Agregar a `RepositorioCartelera` el filtro `LIKE` sobre `BusquedaNormalizada` (comodines escapados) y por `CategoriaId`, e implementar `ListarCategoriasConEventosProximosAsync(ahora)` (`DISTINCT` con las mismas condiciones), en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioCartelera.cs`
- [ ] T017 [US2] Agregar a `Views/Cartelera/Index.cshtml` el formulario GET de búsqueda y el selector de categoría; sin resultados con filtros → "No se encontraron eventos" + "Limpiar filtros" (enlace a `/`), en `src/EventosCostaRica.Web/Views/Cartelera/Index.cshtml`

**Checkpoint**: SC-001 verificable.

---

## Phase 5: User Story 3 - Ver detalle de un evento (Priority: P1)

**Goal**: detalle con banner, datos, zonas con precio y disponibles, estado (agotado, finalizado, cancelado, reprogramado o vista previa) y "Comprar boletos" solo si admite ventas.

**Independent Test**: abrir un evento con ventas parciales y verificar las zonas, los precios y los disponibles por zona (quickstart #6-12).

### Tests for User Story 3

- [ ] T018 [P] [US3] Prueba unitaria `ServicioCarteleraDetallePruebas` (research R4): inexistente o eliminado → 404 para todos; borrador → 404 si no es admin y `EsVistaPrevia` si es admin; cancelado, finalizado o agotado → `AdmiteVentas=false`; publicado abierto → `true`, en `tests/EventosCostaRica.UnitTests/Application/ServicioCarteleraDetallePruebas.cs`
- [ ] T019 [P] [US3] Prueba de integración `DetalleEventoPruebas` (disponibles por zona = (`FilaFinal - FilaInicial + 1`) × `AsientosPorFila` − boletos de la zona; datos originales en un reprogramado; `/eventos/{id}` como visitante de un borrador → "Evento no disponible") en `tests/EventosCostaRica.IntegrationTests/Web/DetalleEventoPruebas.cs`

### Implementation for User Story 3

- [ ] T020 [US3] Implementar `RepositorioCartelera.ObtenerDetalleAsync(id, ahora)` (`ProjectTo<EventoDetallePublicoDto>` con zonas y datos de reprogramación; vendidos por zona con `IConsultaVentas.ContarPorZonaAsync`; disponibles por zona y total; estado con `CalculadoraEstadoEvento`) en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioCartelera.cs`
- [ ] T021 [US3] Implementar `ServicioCartelera.ObtenerDetalleAsync(id, esAdministrador)` con las reglas de visibilidad de research R4 en `src/EventosCostaRica.Application/Cartelera/ServicioCartelera.cs`
- [ ] T022 [US3] Implementar la acción `Detalle` GET `/eventos/{id:int}` (`esAdministrador = User.IsInRole(Roles.Administrador)`; 404 → vista "Evento no disponible") en `src/EventosCostaRica.Web/Controllers/CarteleraController.cs`
- [ ] T023 [P] [US3] Crear `Views/Cartelera/Detalle.cshtml` en `src/EventosCostaRica.Web/Views/Cartelera/`:
  - Banner grande, nombre, descripción, categoría, fecha y lugar.
  - "Reprogramado" con la fecha y el lugar originales.
  - Tabla de zonas (nombre, filas "A–B", precio, disponibles/capacidad) y total disponible.
  - Insignias "Agotado", "Finalizado", "Cancelado" o "Vista previa".
  - Botón "Comprar boletos" → `/compras/eventos/{id}` solo si `AdmiteVentas`.
  - Crear también `NoDisponible.cshtml` ("Evento no disponible").
- [ ] T024 [US3] Asegurar que `Views/Cuenta/IniciarSesion.cshtml` y `Registrarse.cshtml` conservan `returnUrl` entre sí, para que el visitante que pulsa "Comprar boletos" vuelva a `/compras/eventos/{id}` tras registrarse (FR-007), en `src/EventosCostaRica.Web/Views/Cuenta/`

**Checkpoint**: la "Pantalla de Detalle de Evento" del enunciado funciona (SC-003, SC-004).

---

## Phase 6: Polish & Cross-Cutting Concerns

- [ ] T025 [P] Revisar accesibilidad (`alt`, contraste en modo claro y oscuro, foco visible) y responsividad a 360 px de cartelera y detalle
- [ ] T026 [P] Medir con 100 eventos sembrados que cartelera y detalle responden en menos de 2 s (SC-002); registrar el resultado en `specs/004-cartelera-detalle/quickstart.md`
- [ ] T027 Ejecutar `dotnet build` sin warnings y `dotnet test`; validar los 12 escenarios de `quickstart.md`

---

## Dependencies & Execution Order

- **Phase 2** depende de 001 y de 003 (Phase 2). **US1** primero; **US2** extiende el repositorio y la vista de US1; **US3** es independiente de US2 (solo depende de la Phase 2).
- Los disponibles y el estado Agotado reales se ven tras 005 (boletos); antes muestran 0 vendidos.

### Parallel Opportunities

- T002–T005 y T007 en paralelo; US3 en paralelo con US2.

## Parallel Example: User Story 3

```text
Task: "T018 ServicioCarteleraDetallePruebas"
Task: "T019 DetalleEventoPruebas"
Task: "T023 Vista Detalle.cshtml"
```

## Implementation Strategy

- **MVP**: Phase 2 + US1 + US3 (inicio y detalle: los módulos del enunciado).
- **Incremental**: US2 (búsqueda y filtros) → pulido.
