---

description: "Lista de tareas para implementar Administración de Eventos y Categorías"
---

# Tasks: Administración de Eventos y Categorías

**Input**: Documentos de diseño en `/specs/003-administracion-eventos/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md).
Requiere 001 (Setup, Foundational y US1) y `NormalizadorTexto` de 002 (T002 de
[002/tasks.md](../002-administracion-usuarios/tasks.md)).

**Tests**: INCLUIDOS (constitución IV; la integración del filtro de borrado lógico es obligatoria).

**Organization**: el esquema completo (entidades, configuraciones y migración) se crea en
Foundational; las reglas de negocio se agregan por historia.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: paralelizable · **[Story]**: US1…US6 de esta spec

---

## Phase 1: Setup

- [ ] T001 Crear la rama `feature/003-administracion-eventos` desde `dev`; verificar `dotnet build` y `dotnet test`; agregar `wwwroot/uploads/` al `.gitignore` si no está

---

## Phase 2: Foundational (prerrequisitos bloqueantes)

**Purpose**: esquema de eventos, zonas y categorías, estados calculados, almacenamiento de banners y repositorios base

**⚠️ CRITICAL**: ninguna historia de 003, 004 o 005 empieza antes de cerrar esta fase

### Domain

- [ ] T002 [P] Crear los enums `EstadoAdministradoEvento { Borrador, Publicado, Cancelado }` y `EstadoEvento { Borrador, Publicado, Agotado, Finalizado, Cancelado, Eliminado }` y `FilaHelper` (`ALetra(int 1–10) → 'A'–'J'`, `DesdeLetra(char)`) en `src/EventosCostaRica.Domain/Eventos/`
- [ ] T003 [P] Crear `Categoria` con `Nombre` ("2–50, se recorta"), `NombreNormalizado` (derivado con `NormalizadorTexto`), `Activa` (true al crear) y `static Resultado<Categoria> Crear(nombre)` en `src/EventosCostaRica.Domain/Eventos/Categoria.cs`
- [ ] T004 [P] Crear `Zona` con `EventoId`, `Nombre` ("1–50; único en el evento (normalizado)"), `FilaInicial` y `FilaFinal` ("1–10; inicial ≤ final"), `Precio` ("Colones, 1–5.000.000") y `bool ContieneFila(int fila)` en `src/EventosCostaRica.Domain/Eventos/Zona.cs`
- [ ] T005 Crear `Evento` con todas las propiedades del data-model (setters privados), `Capacidad => Filas * AsientosPorFila`, `EstadoEvento ObtenerEstado(DateTime ahora, int vendidos)` con la precedencia Eliminado → Cancelado → Borrador → Finalizado (`FechaInicio <= ahora`) → Agotado (`vendidos >= Capacidad`) → Publicado, y `bool AdmiteVentas(ahora, vendidos)` (= estado `Publicado`), en `src/EventosCostaRica.Domain/Eventos/Evento.cs`
- [ ] T006 [P] Prueba unitaria de `ObtenerEstado`, `AdmiteVentas` y `FilaHelper` (precedencia completa y bordes `FechaInicio == ahora` y `vendidos == Capacidad`) en `tests/EventosCostaRica.UnitTests/Domain/EventoEstadoPruebas.cs`

### Infrastructure

- [ ] T007 [P] Crear `CategoriaConfiguracion` (tabla `Categorias`, `Nombre` ≤50, UNIQUE `NombreNormalizado`) en `src/EventosCostaRica.Infrastructure/Persistencia/Configuraciones/CategoriaConfiguracion.cs`
- [ ] T008 [P] Crear `ZonaConfiguracion` (tabla `Zonas`, `Nombre` ≤50, INDEX `EventoId`) en `src/EventosCostaRica.Infrastructure/Persistencia/Configuraciones/ZonaConfiguracion.cs`
- [ ] T009 Crear `EventoConfiguracion` en `src/EventosCostaRica.Infrastructure/Persistencia/Configuraciones/EventoConfiguracion.cs`:
  - Tabla `Eventos` con longitudes 150/2000/200 y `EstadoAdministrado` guardado como texto.
  - `HasQueryFilter(e => !e.Eliminado)`.
  - UNIQUE (`NombreNormalizado`, `FechaDia`) con filtro `"EstadoAdministrado" <> 'Cancelado' AND "Eliminado" = 0`.
  - INDEX (`EstadoAdministrado`, `Eliminado`, `FechaInicio`).
  - FK `CategoriaId` con `DeleteBehavior.Restrict`.
  - Navegación `Zonas` como colección con campo de respaldo.
- [ ] T010 Agregar los `DbSet` `Categorias`, `Eventos` y `Zonas` a `AppDbContext` y generar la migración `AgregarEventosYCategorias` en `src/EventosCostaRica.Infrastructure/Persistencia/`
- [ ] T011 [P] Crear `IConsultaVentas` (`ContarBoletosAsync(eventoId)`, `ContarPorEventosAsync(ids)`, `ContarPorZonaAsync(eventoId)`) en Application y la implementación `ConsultaVentas` que devuelve 0 o diccionarios vacíos (con un `// TODO 005 T008`) en `src/EventosCostaRica.Application/Abstracciones/IConsultaVentas.cs` y `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/ConsultaVentas.cs`
- [ ] T012 Crear `IRepositorioEventos : IRepositorio<Evento>` (`ObtenerConZonasAsync(id, incluirEliminados)`, `ExisteNombreEnFechaAsync(nombreNormalizado, fecha, excluirId)`) e `IRepositorioCategorias : IRepositorio<Categoria>` (`ListarAsync`, `ExisteNombreAsync`) en `src/EventosCostaRica.Application/Abstracciones/`, con implementaciones en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/` y registro en DI
- [ ] T013 [P] Prueba de integración `EventosEsquemaPruebas`:
  - El índice único filtrado rechaza dos eventos activos con el mismo nombre y fecha.
  - El índice permite el duplicado si uno está cancelado o eliminado.
  - La FK `Restrict` impide borrar una categoría con eventos.
  - Archivo: `tests/EventosCostaRica.IntegrationTests/Persistencia/EventosEsquemaPruebas.cs`.

### Banners

- [ ] T014 [P] Crear `ArchivoDto` (`Contenido` Stream, `NombreOriginal`, `TipoContenido`, `Longitud`) e `IAlmacenamientoArchivos` (`GuardarBannerAsync` → `Resultado<string>`, `EliminarAsync`) en `src/EventosCostaRica.Application/Abstracciones/IAlmacenamientoArchivos.cs`
- [ ] T015 Implementar `AlmacenamientoArchivosLocal` en `src/EventosCostaRica.Infrastructure/Archivos/`:
  - Validaciones: extensión jpg/jpeg/png/webp, tipo de contenido y firma de bytes (`FF D8 FF`, `89 50 4E 47`, `RIFF....WEBP`) en `FirmasArchivo`.
  - Tamaño ≤ `OpcionesBanners.TamanoMaximoBytes` (2.097.152); mensaje "El banner debe ser JPG, PNG o WEBP de máximo 2 MB".
  - Guarda en `wwwroot/uploads/eventos/{Guid}.{ext}` y devuelve `uploads/eventos/{nombre}`.
  - `EliminarAsync` ignora rutas fuera de `uploads/eventos`.
- [ ] T016 [P] Prueba de integración `AlmacenamientoArchivosPruebas` (PNG válido, `.exe` renombrado, 3 MB, WEBP válido, nombre GUID y que eliminar no salga de la carpeta) en `tests/EventosCostaRica.IntegrationTests/Infraestructura/AlmacenamientoArchivosPruebas.cs`

### Application y Web (esqueleto)

- [ ] T017 [P] Crear los DTOs `EventoFormularioDto`, `ZonaFormularioDto`, `EventoAdminListadoDto`, `EventoAdminDetalleDto` (con `ZonaDetalleDto`), `EventoEdicionDto`, `FiltroEventosAdminDto`, `ImpactoAccionDto`, `CategoriaDto` y `CategoriaFormularioDto` según data-model.md en `src/EventosCostaRica.Application/Eventos/Dtos/`
- [ ] T018 Crear `IServicioAdministracionEventos` e `IServicioCategorias` (firmas de contracts/servicios.md con `///`), los esqueletos de los servicios con `ListarParaEventoAsync(categoriaActualId)` ya implementado (activas + la actual) y su registro en DI, en `src/EventosCostaRica.Application/Eventos/`
- [ ] T019 Crear `AdminEventosController` (`/admin/eventos`) y `AdminCategoriasController` (`/admin/categorias`) con `[Authorize(Policy = Politicas.SoloAdministrador)]` heredando de `ControladorBase` y un método privado `ConvertirArchivo(IFormFile?) → ArchivoDto?` en `src/EventosCostaRica.Web/Controllers/`

**Checkpoint**: migración aplicada, estados calculados probados y banners validados.

---

## Phase 3: User Story 1 - Crear evento en borrador (Priority: P1) 🎯 MVP

**Goal**: registrar un evento con datos, distribución (por defecto 10×10) y zonas; queda en Borrador.

**Independent Test**: crear 8×10 con VIP (A–B ₡25.000) y General (C–H ₡10.000); aparece como Borrador y no en `/` (quickstart #1-5). Requiere al menos una categoría activa (datos demo o US6).

### Tests for User Story 1

- [ ] T020 [P] [US1] Prueba unitaria `EventoDistribucionPruebas`:
  - Fila sin zona → "La fila C no pertenece a ninguna zona"; traslape → "Las zonas VIP y General se traslapan".
  - Límites: 0 y 11 filas o asientos, más de 4 zonas, nombre de zona vacío o repetido (sin tildes), precio 0 o mayor a 5.000.000.
  - `FilaInicial > FilaFinal` y fecha pasada → "La fecha del evento debe ser futura".
  - Creación correcta en Borrador.
  - Archivo: `tests/EventosCostaRica.UnitTests/Domain/EventoDistribucionPruebas.cs`.
- [ ] T021 [P] [US1] Prueba unitaria `ServicioAdministracionEventosCrearPruebas`: 400 por validación o regla, 409 "Ya existe un evento con ese nombre en esa fecha", banner inválido → 400 sin crear el evento, 200 con id, en `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionEventosCrearPruebas.cs`

### Implementation for User Story 1

- [ ] T022 [US1] Implementar en `Evento` `static Resultado<Evento> Crear(datos, categoria, distribucion, ahora)` (nombre 3–150, descripción ≤2.000, lugar 3–200, categoría activa → si no "La categoría seleccionada no está activa", fecha futura, deriva `NombreNormalizado`, `FechaDia` y `BusquedaNormalizada`, estado Borrador, `FechaCreacion`) y `Resultado DefinirDistribucion(filas, asientosPorFila, zonas)` con todas las reglas de research R2 en `src/EventosCostaRica.Domain/Eventos/Evento.cs`
- [ ] T023 [P] [US1] Crear `EventoFormularioDtoValidador` y `ZonaFormularioDtoValidador` (formato y rangos; las reglas de cobertura quedan en Domain) en `src/EventosCostaRica.Application/Eventos/Validadores/`
- [ ] T024 [P] [US1] Crear `PerfilMapeoEventos` (`Evento`/`Zona` ↔ `EventoFormularioDto`/`ZonaFormularioDto`, `Evento` → `EventoAdminDetalleDto`) en `src/EventosCostaRica.Application/Eventos/PerfilMapeoEventos.cs`
- [ ] T025 [US1] Implementar `ServicioAdministracionEventos.CrearAsync`:
  1. Validar.
  2. Cargar la categoría (inexistente → 400).
  3. `Evento.Crear(datos, categoria, …)`: la regla de categoría activa vive en Domain → 400.
  4. `ExisteNombreEnFechaAsync` → 409.
  5. Si hay banner, `GuardarBannerAsync` (400 si falla) y `AsignarBanner`.
  6. Guardar; si se viola el índice único por carrera → 409 y se elimina el banner recién guardado.
  - Respuesta 200 con el id y el mensaje "Evento creado".
  - Archivo: `src/EventosCostaRica.Application/Eventos/ServicioAdministracionEventos.cs`.
- [ ] T026 [US1] Agregar las acciones `Crear` GET (valores por defecto: 10×10, zona "General" A–J) y POST (`multipart`, `[RequestSizeLimit(3_145_728)]`) y `EventoFormularioViewModel` en `src/EventosCostaRica.Web/Controllers/AdminEventosController.cs`
- [ ] T027 [P] [US1] Crear `Views/AdminEventos/Formulario.cshtml` (datos, selector de categorías, `datetime-local`, input de archivo con `accept`) y `_EditorZonas.cshtml` (Alpine: agregar o quitar zonas, rangos con selectores A–J y vista previa del mapa coloreado por zona) en `src/EventosCostaRica.Web/Views/AdminEventos/`

**Checkpoint**: creación de borradores con validación completa de la distribución.

---

## Phase 4: User Story 2 - Publicar evento (Priority: P1)

**Goal**: publicar un borrador completo (con banner y fecha futura) y despublicar si no hay ventas.

**Independent Test**: publicar un borrador con banner y verlo en el inicio público (quickstart #6).

### Tests for User Story 2

- [ ] T028 [P] [US2] Prueba unitaria de `Publicar` (sin banner → "Agrega un banner antes de publicar"; fecha pasada; no borrador) y `Despublicar` (con ventas → "No se puede despublicar un evento con boletos vendidos") en `tests/EventosCostaRica.UnitTests/Domain/EventoPublicacionPruebas.cs`
- [ ] T029 [P] [US2] Prueba unitaria `ServicioAdministracionEventosPublicacionPruebas`: `PublicarAsync` → 404, 400 (sin banner, fecha pasada) y 200 "Evento publicado"; `DespublicarAsync` → 404, 400 con ventas (usa `IConsultaVentas` sustituido) y 200, en `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionEventosPublicacionPruebas.cs`

### Implementation for User Story 2

- [ ] T030 [US2] Implementar `Resultado Publicar(ahora)`, `Resultado Despublicar(boletosVendidos)` y `string? AsignarBanner(ruta)` (devuelve la ruta anterior) en `src/EventosCostaRica.Domain/Eventos/Evento.cs`
- [ ] T031 [US2] Implementar `PublicarAsync` (200 "Evento publicado") y `DespublicarAsync` (usa `IConsultaVentas`) en `src/EventosCostaRica.Application/Eventos/ServicioAdministracionEventos.cs`
- [ ] T032 [US2] Agregar las acciones POST `Publicar` y `Despublicar` (`{id:int}/publicar`, `{id:int}/despublicar`) en `src/EventosCostaRica.Web/Controllers/AdminEventosController.cs`

**Checkpoint**: los eventos publicados quedan disponibles para la cartelera (004).

---

## Phase 5: User Story 3 - Consultar eventos (Priority: P1)

**Goal**: listado administrativo con miniatura, estado calculado y vendidos/capacidad, con filtros, y detalle con zonas.

**Independent Test**: filtrar por "Cancelado" y por una categoría (quickstart #10-11).

### Tests for User Story 3

- [ ] T033 [P] [US3] Prueba de integración `ListadoEventosAdminPruebas` (estado calculado en SQL según `ahora`, filtros por estado, categoría y texto sin tildes, "Eliminados" solo con ese filtro, orden por fecha descendente y 10 por página) en `tests/EventosCostaRica.IntegrationTests/Persistencia/ListadoEventosAdminPruebas.cs`
- [ ] T034 [P] [US3] Prueba unitaria `ServicioAdministracionEventosConsultaPruebas`: `ListarAsync` → 400 con filtro inválido y 200 con lista vacía; `ObtenerDetalleAsync` → 404 "Evento no encontrado" y 200, en `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionEventosConsultaPruebas.cs`

### Implementation for User Story 3

- [ ] T035 [US3] Implementar `ListarAdminAsync(filtro, ahora)` y `ObtenerDetalleAdminAsync(id, ahora)` según research R8 (filtros en LINQ con `IgnoreQueryFilters` para "Eliminados" y `LIKE` sobre `BusquedaNormalizada`; `ProjectTo` con `PerfilMapeoEventos`; vendidos con `IConsultaVentas.ContarPorEventosAsync`/`ContarPorZonaAsync`; estado con `CalculadoraEstadoEvento` en `src/EventosCostaRica.Domain/Eventos/CalculadoraEstadoEvento.cs`, que `Evento.ObtenerEstado` también usa) en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioEventos.cs`
- [ ] T036 [US3] Implementar `ListarAsync` y `ObtenerDetalleAsync` (404 "Evento no encontrado") en `src/EventosCostaRica.Application/Eventos/ServicioAdministracionEventos.cs`
- [ ] T037 [US3] Agregar las acciones `Index` GET (`?texto=&estado=&categoriaId=&pagina=`) y `Detalle` GET (`{id:int}`) en `src/EventosCostaRica.Web/Controllers/AdminEventosController.cs`
- [ ] T038 [P] [US3] Crear `Views/AdminEventos/Index.cshtml` (tabla con miniatura con fallback, `badge` de estado, vendidos/capacidad y `_Paginacion`) y `Detalle.cshtml` (datos, zonas con precio en colones y vendidos por zona, botones Publicar, Editar y Eliminar según estado) en `src/EventosCostaRica.Web/Views/AdminEventos/`

**Checkpoint**: "mostrar" del CRUD completo.

---

## Phase 6: User Story 4 - Editar evento según su situación (Priority: P1)

**Goal**: edición libre sin ventas; con ventas, distribución bloqueada, precio solo para compras nuevas y reprogramación que guarda los originales solo la primera vez.

**Independent Test**: con ventas, cambiar descripción, fecha y precio; la distribución está bloqueada y los boletos conservan su precio (quickstart #8-9).

### Tests for User Story 4

- [ ] T039 [P] [US4] Prueba unitaria `EventoEdicionPruebas` en `tests/EventosCostaRica.UnitTests/Domain/EventoEdicionPruebas.cs`:
  - Sin ventas, todo es editable.
  - Con ventas, cambiar filas, asientos, rangos o nombres de zona da error y el precio sí se puede cambiar.
  - Fecha o lugar con ventas → `Reprogramado` y originales guardados.
  - Segunda reprogramación → originales intactos.
  - Finalizado o cancelado → "Este evento ya no puede modificarse".
- [ ] T040 [P] [US4] Prueba unitaria `ServicioAdministracionEventosEditarPruebas`: 404; 409 por nombre; banner reemplazado → se elimina el anterior solo tras confirmar; error → rollback y el banner nuevo se elimina, en `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionEventosEditarPruebas.cs`

### Implementation for User Story 4

- [ ] T041 [US4] Implementar `Resultado Editar(datos, categoria, boletosVendidos, ahora)` con las reglas de research R3 (la categoría debe estar activa salvo que sea la actual del evento) y `Zona.CambiarPrecio(nuevoPrecio)` en `src/EventosCostaRica.Domain/Eventos/`
- [ ] T042 [US4] Implementar `ObtenerParaEdicionAsync` (marca `TieneVentas` y `SoloLectura` y agrega `CategoriasDisponibles`) y `EditarAsync` (transacción inmediata según el diagrama de plan.md; eliminar el banner anterior después del `ConfirmarAsync`) en `src/EventosCostaRica.Application/Eventos/ServicioAdministracionEventos.cs`
- [ ] T043 [US4] Agregar las acciones `Editar` GET/POST (`{id:int}/editar`) en `src/EventosCostaRica.Web/Controllers/AdminEventosController.cs`
- [ ] T044 [US4] Adaptar `Formulario.cshtml` y `_EditorZonas.cshtml`: con ventas, filas, asientos y rangos o nombres de zona en `disabled` con la nota "Bloqueado: hay boletos vendidos", y precio editable; en solo lectura, todo deshabilitado con el aviso "Este evento ya no puede modificarse", en `src/EventosCostaRica.Web/Views/AdminEventos/`

**Checkpoint**: SC-002 verificable con 005.

---

## Phase 7: User Story 5 - Eliminar / cancelar evento (Priority: P1)

**Goal**: un borrador se elimina con borrado lógico (y se puede restaurar); un publicado se cancela; siempre se confirma mostrando los boletos afectados.

**Independent Test**: cancelar un evento con ventas → desaparece de la cartelera y no se puede comprar; restaurar un borrador eliminado (quickstart #10-11).

### Tests for User Story 5

- [ ] T045 [P] [US5] Prueba unitaria de `Eliminar` (borrador → `Eliminado` y `FechaEliminacion`; publicado o agotado → `Cancelado` y `FechaCancelacion`; finalizado → "Un evento finalizado no puede cancelarse") y `Restaurar` en `tests/EventosCostaRica.UnitTests/Domain/EventoEliminacionPruebas.cs`
- [ ] T046 [P] [US5] Prueba de integración **obligatoria** `BorradoLogicoPruebas` en `tests/EventosCostaRica.IntegrationTests/Persistencia/BorradoLogicoPruebas.cs`:
  - Un evento eliminado no aparece en consultas normales.
  - Sí aparece con `IgnoreQueryFilters` (filtro "Eliminados").
  - Al restaurarlo vuelve a Borrador.
  - Restaurar con un nombre que choca → 409 y sigue eliminado.
- [ ] T047 [P] [US5] Prueba unitaria `ServicioAdministracionEventosEliminacionPruebas`: `ObtenerImpactoEliminacionAsync` (acción y boletos afectados según estado), `EliminarAsync` (404, 400 finalizado, 200 "Evento eliminado" / "Evento cancelado") y `RestaurarAsync` (404, 400 no eliminado, 409 nombre en la fecha, 200 "Evento restaurado"), en `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionEventosEliminacionPruebas.cs`

### Implementation for User Story 5

- [ ] T048 [US5] Implementar `Resultado Eliminar(ahora, boletosVendidos)` y `Resultado Restaurar()` en `src/EventosCostaRica.Domain/Eventos/Evento.cs`
- [ ] T049 [US5] Implementar `ObtenerImpactoEliminacionAsync` (acción `EliminarBorrador`, `Cancelar` o `Despublicar` + `BoletosAfectados`), `EliminarAsync` (200 "Evento eliminado" o "Evento cancelado") y `RestaurarAsync` (carga con `incluirEliminados`, valida nombre → 409, 200 "Evento restaurado") en `src/EventosCostaRica.Application/Eventos/ServicioAdministracionEventos.cs`
- [ ] T050 [US5] Agregar las acciones `ConfirmarEliminacion` GET (`{id:int}/eliminar`), `Eliminar` POST y `Restaurar` POST (`{id:int}/restaurar`) en `src/EventosCostaRica.Web/Controllers/AdminEventosController.cs`
- [ ] T051 [P] [US5] Crear `Views/AdminEventos/_ModalImpacto.cshtml` ("Se cancelarán N boletos" o "El borrador se eliminará") y `ConfirmarEliminacion.cshtml` (sin JavaScript); agregar el botón Restaurar en las filas eliminadas de `Index.cshtml`, en `src/EventosCostaRica.Web/Views/AdminEventos/`

**Checkpoint**: "borrar" del CRUD con historial conservado (FR-014, FR-019).

---

## Phase 8: User Story 6 - Administrar categorías (Priority: P2)

**Goal**: crear, renombrar, desactivar, reactivar y eliminar (solo sin eventos) categorías con nombre único.

**Independent Test**: crear "Comedia", usarla, intentar eliminarla (se ofrece desactivar), desactivarla y verificar que el evento la conserva (quickstart #12).

### Tests for User Story 6

- [ ] T052 [P] [US6] Prueba unitaria de `Categoria` (`Renombrar`, `Desactivar`, `Reactivar`, `ValidarEliminacion(cantidadEventos)` → "La categoría tiene eventos; solo puede desactivarse") en `tests/EventosCostaRica.UnitTests/Domain/CategoriaPruebas.cs`
- [ ] T053 [P] [US6] Prueba unitaria `ServicioCategoriasPruebas`: 409 "Ya existe una categoría con ese nombre" (sin distinguir mayúsculas ni tildes), 404, eliminar con eventos (incluidos eliminados) → 400, y `ListarParaEventoAsync` incluye la inactiva actual, en `tests/EventosCostaRica.UnitTests/Application/ServicioCategoriasPruebas.cs`

### Implementation for User Story 6

- [ ] T054 [US6] Implementar `Renombrar`, `Desactivar`, `Reactivar` y `ValidarEliminacion` en `src/EventosCostaRica.Domain/Eventos/Categoria.cs`
- [ ] T055 [US6] Implementar `ExisteNombreAsync` y `ContarEventosAsync` (con `IgnoreQueryFilters`) en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioCategorias.cs`
- [ ] T056 [US6] Implementar `ListarAsync`, `CrearAsync`, `RenombrarAsync`, `DesactivarAsync`, `ReactivarAsync` y `EliminarAsync` en `src/EventosCostaRica.Application/Eventos/ServicioCategorias.cs`
- [ ] T057 [US6] Agregar las acciones de contracts/rutas.md (Index, Crear, Renombrar, Desactivar, Reactivar y Eliminar) en `src/EventosCostaRica.Web/Controllers/AdminCategoriasController.cs`
- [ ] T058 [P] [US6] Crear `Views/AdminCategorias/Index.cshtml` (tabla con estado y cantidad de eventos, formulario de alta en línea, renombrar en `modal` y, al fallar la eliminación, botón "Desactivar") en `src/EventosCostaRica.Web/Views/AdminCategorias/Index.cshtml`

**Checkpoint**: las 6 historias de 003 funcionan.

---

## Phase 9: Polish & Cross-Cutting Concerns

- [ ] T059 Crear `SemillaEventos` (research R11), invocada desde `InicializadorBaseDatos` si `DatosDemo.Habilitado`, de forma idempotente por nombre, en `src/EventosCostaRica.Infrastructure/Semilla/SemillaEventos.cs`:
  - 4 categorías: Concierto, Deportes, Teatro y Familiar (inactiva).
  - 8 eventos: 2 borradores (uno con fecha pasada), 3 publicados futuros (uno reprogramado), 1 para agotar en 005, 1 finalizado y 1 cancelado.
  - Fechas relativas a `RelojCostaRica`; se pasa un `ahora` anterior a los métodos de Domain para los eventos pasados.
- [ ] T060 [P] Agregar las imágenes demo optimizadas `wwwroot/img/demo/*.webp` (≤300 KB, sin derechos de terceros: generadas o de dominio público) y `wwwroot/img/banner-generico.webp`; `SemillaEventos` las copia a `uploads/eventos` con nombre GUID, en `src/EventosCostaRica.Web/wwwroot/img/`
- [ ] T061 [P] Actualizar `docs/diagramas/er.md`, `clases-dominio.md` y `estados.md` (Evento y Categoría) según la migración y el código; actualizar `README.md` (patrones: Global Query Filter, Strategy de validación de archivos)
- [ ] T062 Ejecutar `dotnet build` sin warnings y `dotnet test`; validar los 13 escenarios de `quickstart.md`

---

## Dependencies & Execution Order

- **Phase 2** depende de 001 (Foundational y US1) y de `NormalizadorTexto` (002 T002); BLOQUEA 003, 004 y 005.
- **US1** va primero (crea eventos). **US2 y US3** dependen de US1. **US4 y US5** dependen de US1 y conviene hacerlas después de US3 (vistas de detalle y lista).
- **US6** es independiente tras la Phase 2 (puede ir en paralelo con US1).
- Las reglas con ventas (US4, US5 y `Despublicar`) solo se prueban de punta a punta tras 005 T008 (implementación real de `ConsultaVentas`); las unitarias usan dobles de prueba.
- `Evento.cs` lo tocan T022, T030, T041 y T048: hacerlas en secuencia.

### Parallel Opportunities

- Phase 2: T002–T004, T007, T008, T011, T014, T016 y T017 en paralelo.
- US6 completa en paralelo con US1–US3.

## Parallel Example: Phase 2

```text
Task: "T002 Enums y FilaHelper"
Task: "T003 Categoria"
Task: "T004 Zona"
Task: "T014 IAlmacenamientoArchivos"
Task: "T017 DTOs de Eventos"
```

## Implementation Strategy

- **MVP**: Phase 2 + US1 + US2 + US3, es decir, crear, publicar y listar (suficiente para que 004 y 005 avancen).
- **Incremental**: US4 (editar) → US5 (eliminar o cancelar) → US6 (categorías) → semilla demo.
