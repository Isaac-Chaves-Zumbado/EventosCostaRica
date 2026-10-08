---

description: "Lista de tareas para implementar Administración de Usuarios"
---

# Tasks: Administración de Usuarios

**Input**: Documentos de diseño en `/specs/002-administracion-usuarios/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md).
Requiere completadas las fases Setup y Foundational y la US1 de
[001/tasks.md](../001-acceso-usuarios/tasks.md).

**Tests**: INCLUIDOS (constitución, principio IV).

**Organization**: tareas agrupadas por historia de usuario.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: paralelizable · **[Story]**: US1…US5 de esta spec

---

## Phase 1: Setup

**Purpose**: sin tareas nuevas; la solución y las herramientas existen desde 001.

- [ ] T001 Verificar que `dotnet build` y `dotnet test` pasan en `dev` antes de crear la rama `feature/002-administracion-usuarios`

---

## Phase 2: Foundational (prerrequisitos bloqueantes de esta feature)

**Purpose**: normalización de texto, columna de búsqueda, controlador base del módulo y extensiones de abstracciones que usan todas las historias

- [ ] T002 [P] Crear `NormalizadorTexto.Normalizar(string)` (recorta, `ToLowerInvariant`, `Normalize(FormD)` y elimina `UnicodeCategory.NonSpacingMark`) con `///` en `src/EventosCostaRica.Domain/Comun/NormalizadorTexto.cs`
- [ ] T003 [P] Prueba unitaria de `NormalizadorTexto` ("José Ñandú " → "jose nandu", vacío y nulo) en `tests/EventosCostaRica.UnitTests/Domain/NormalizadorTextoPruebas.cs`
- [ ] T004 Agregar `BusquedaNormalizada` (TEXT(400), NOT NULL) a `ApplicationUser` y a `ApplicationUserConfiguracion`, y recalcularla (`Normalizar(nombre + " " + apellidos + " " + correo)`) cada vez que `ServicioIdentidad` crea o actualiza un usuario, en `src/EventosCostaRica.Infrastructure/Identidad/`
- [ ] T005 Generar la migración `AgregarBusquedaNormalizadaUsuarios`, que llena la columna para los usuarios existentes (con `Sql(...)` o una actualización en el inicializador), en `src/EventosCostaRica.Infrastructure/Persistencia/Migraciones/`
- [ ] T006 [P] Crear `UsuarioListadoDto`, `UsuarioDetalleDto` y `PerfilMapeoUsuarios` (`Usuario` → `UsuarioDetalleDto`) en `src/EventosCostaRica.Application/Usuarios/`
- [ ] T007 Crear `IServicioAdministracionUsuarios` con los 7 métodos de contracts/servicios.md (con `///`) y el esqueleto de `ServicioAdministracionUsuarios` en `src/EventosCostaRica.Application/Usuarios/`; registrarlo en `DependencyInjection.cs`
- [ ] T008 Crear `AdminUsuariosController : ControladorBase` con `[Authorize(Policy = Politicas.SoloAdministrador)]` y `[Route("admin/usuarios")]` en `src/EventosCostaRica.Web/Controllers/AdminUsuariosController.cs`

**Checkpoint**: la columna normalizada existe y la ruta `/admin/usuarios` está protegida.

---

## Phase 3: User Story 1 - Consultar usuarios (Priority: P1) 🎯 MVP

**Goal**: lista paginada de 10, ordenada por nombre, con búsqueda sin tildes y filtros combinables por rol y estado.

**Independent Test**: buscar un cliente por parte de su correo y filtrar por "Desactivados" (quickstart #1-3, #12).

### Tests for User Story 1

- [ ] T009 [P] [US1] Prueba unitaria `FiltroUsuariosDtoValidador` (`Busqueda` ≤100, `Pagina` ≥1, enums válidos) y `ServicioAdministracionUsuarios.ListarAsync` (200 con lista vacía; 400 con filtro inválido) en `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionUsuariosListarPruebas.cs`
- [ ] T010 [P] [US1] Prueba de integración `BusquedaUsuariosPruebas`:
  - "JOSE" encuentra a "José".
  - Filtros de rol y estado combinados con la búsqueda.
  - Orden por nombre y apellidos.
  - Página 999 → última página válida.
  - Comodines `%` y `_` escapados.
  - Archivo: `tests/EventosCostaRica.IntegrationTests/Persistencia/BusquedaUsuariosPruebas.cs`.

### Implementation for User Story 1

- [ ] T011 [P] [US1] Crear `FiltroUsuariosDto` (`Busqueda?` ≤100, `Rol?` `RolUsuario`, `Estado?` `Activos`/`Desactivados`, `Pagina` ≥1) y `FiltroUsuariosDtoValidador` en `src/EventosCostaRica.Application/Usuarios/`
- [ ] T012 [US1] Agregar `ListarAsync(FiltroUsuariosDto, ct)` a `IRepositorioUsuarios` e implementarlo en `RepositorioUsuarios`:
  - `AsNoTracking` con `EF.Functions.Like(BusquedaNormalizada, "%termino%")` y comodines escapados.
  - Filtro por rol con join a `AspNetUserRoles` y filtro por `Activo`.
  - Orden por `Nombre`, `Apellidos`; 10 por página con `ResultadoPaginado.AjustarPagina`.
  - Proyección con `ProjectTo<UsuarioListadoDto>` desde el tipo intermedio `UsuarioConRol` (join usuario + rol) con el perfil `PerfilMapeoIdentidad` en `src/EventosCostaRica.Infrastructure/Identidad/PerfilMapeoIdentidad.cs` (research R9).
  - Archivo: `src/EventosCostaRica.Infrastructure/Identidad/RepositorioUsuarios.cs`.
- [ ] T013 [US1] Implementar `ServicioAdministracionUsuarios.ListarAsync` (valida → normaliza el término → repositorio → 200) y `ObtenerAsync` (404 "Usuario no encontrado") en `src/EventosCostaRica.Application/Usuarios/ServicioAdministracionUsuarios.cs`
- [ ] T014 [US1] Agregar la acción `Index` GET (`?busqueda=&rol=&estado=&pagina=`) y `ListadoUsuariosViewModel` en `src/EventosCostaRica.Web/Controllers/AdminUsuariosController.cs`
- [ ] T015 [P] [US1] Crear el parcial compartido `Views/Shared/_Paginacion.cshtml` (conserva los parámetros de consulta actuales; `join` de daisyUI) en `src/EventosCostaRica.Web/Views/Shared/_Paginacion.cshtml`
- [ ] T016 [US1] Crear `Views/AdminUsuarios/Index.cshtml` en `src/EventosCostaRica.Web/Views/AdminUsuarios/Index.cshtml`:
  - Formulario GET de filtros.
  - Tabla con nombre completo, correo, rol, estado (`badge`) y fecha de registro en formato es-CR.
  - Vacío → "No se encontraron usuarios" + "Limpiar filtros".
  - Acciones por fila.

**Checkpoint**: SC-001 verificable.

---

## Phase 4: User Story 2 - Crear usuario (Priority: P1)

**Goal**: el admin crea usuarios de cualquier rol con contraseña inicial temporal (cambio obligatorio al entrar).

**Independent Test**: crear un Administrador, entrar con él, cambiar la contraseña y ver el menú de admin (quickstart #4, #5).

### Tests for User Story 2

- [ ] T017 [P] [US2] Prueba unitaria de `Usuario.CrearPorAdministrador` (rol indicado, `Activo=true`, `DebeCambiarContrasena=true`) en `tests/EventosCostaRica.UnitTests/Domain/UsuarioAdministracionPruebas.cs`
- [ ] T018 [P] [US2] Prueba unitaria de `CrearAsync`: 400 por política o confirmación, 409 "Ya existe una cuenta con este correo" (también si el existente está desactivado), 200 con id, en `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionUsuariosCrearPruebas.cs`

### Implementation for User Story 2

- [ ] T019 [US2] Agregar `static Usuario CrearPorAdministrador(nombre, apellidos, correo, rol, ahora)` ("Crea un usuario activo con el rol indicado y `DebeCambiarContrasena = true`") a `src/EventosCostaRica.Domain/Usuarios/Usuario.cs`
- [ ] T020 [P] [US2] Crear `CrearUsuarioDto` y `CrearUsuarioDtoValidador` (reutiliza `ReglasContrasena` de 001; rol obligatorio) en `src/EventosCostaRica.Application/Usuarios/`
- [ ] T021 [US2] Implementar `ServicioAdministracionUsuarios.CrearAsync`: validar → `ExisteCorreoAsync` (incluye desactivados) → `Usuario.CrearPorAdministrador` → `IServicioIdentidad.CrearUsuarioAsync` → 200 con el `Guid`, en `src/EventosCostaRica.Application/Usuarios/ServicioAdministracionUsuarios.cs`
- [ ] T022 [US2] Agregar las acciones `Crear` GET/POST enlazadas a `CrearUsuarioDto` en `src/EventosCostaRica.Web/Controllers/AdminUsuariosController.cs`
- [ ] T023 [P] [US2] Crear `Views/AdminUsuarios/Crear.cshtml` (selector de rol, contraseña y confirmación, aviso "El usuario deberá cambiarla al iniciar sesión") en `src/EventosCostaRica.Web/Views/AdminUsuarios/Crear.cshtml`

**Checkpoint**: alta de usuarios de cualquier rol con cambio obligatorio (FR-014).

---

## Phase 5: User Story 3 - Editar usuario y cambiar rol (Priority: P1)

**Goal**: editar nombre, apellidos, correo y rol; el nuevo rol aplica en la siguiente acción; nadie se quita su propio rol.

**Independent Test**: cambiar un Cliente a Administrador y verificar el menú en su siguiente clic (quickstart #6, #7).

### Tests for User Story 3

- [ ] T024 [P] [US3] Prueba unitaria de `Usuario.ActualizarDatos` y `CambiarRol` (actor = objetivo → "No puedes quitarte tu propio rol de administrador"; conteo 1 → "El sistema debe tener al menos un administrador activo"; precedencia: primero propia cuenta) en `tests/EventosCostaRica.UnitTests/Domain/UsuarioAdministracionPruebas.cs`
- [ ] T025 [P] [US3] Prueba unitaria de `EditarAsync`: 404, 409 por correo de otra cuenta, 400 por regla, 200 "Usuario actualizado" y que la transacción no se confirma si hay error, en `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionUsuariosEditarPruebas.cs`
- [ ] T026 [P] [US3] Prueba de integración: un Cliente con sesión abierta pasa a Administrador y su siguiente petición a `/admin` responde 200 sin cerrar la sesión, en `tests/EventosCostaRica.IntegrationTests/Web/CambioRolPruebas.cs`

### Implementation for User Story 3

- [ ] T027 [US3] Agregar `Resultado ActualizarDatos(nombre, apellidos, correo)` y `Resultado CambiarRol(nuevoRol, actorId, administradoresActivos)` con la precedencia del data-model a `src/EventosCostaRica.Domain/Usuarios/Usuario.cs`
- [ ] T028 [P] [US3] Crear `EditarUsuarioDto` y `EditarUsuarioDtoValidador` en `src/EventosCostaRica.Application/Usuarios/`
- [ ] T029 [US3] Agregar `ContarAdministradoresActivosAsync` a `IRepositorioUsuarios` y a `RepositorioUsuarios`; extender `ServicioIdentidad.ActualizarDatosAsync` para sincronizar `Email`/`UserName` normalizados y el rol (`RemoveFromRoleAsync` + `AddToRoleAsync`) sin tocar el security stamp (research R7), en `src/EventosCostaRica.Infrastructure/Identidad/`
- [ ] T030 [US3] Implementar `ServicioAdministracionUsuarios.EditarAsync` dentro de `IUnidadDeTrabajo.IniciarTransaccionAsync`: cargar → 404 → `ExisteCorreoAsync(excluirId)` → 409 → contar admins → `ActualizarDatos` y `CambiarRol` → `ActualizarDatosAsync` → `ConfirmarAsync`, en `src/EventosCostaRica.Application/Usuarios/ServicioAdministracionUsuarios.cs`
- [ ] T031 [US3] Agregar las acciones `Editar` GET/POST (`{id:guid}/editar`) enlazadas a `EditarUsuarioDto` (el id va en la ruta) en `src/EventosCostaRica.Web/Controllers/AdminUsuariosController.cs`
- [ ] T032 [P] [US3] Crear `Views/AdminUsuarios/Editar.cshtml` (selector de rol deshabilitado si es la propia cuenta) en `src/EventosCostaRica.Web/Views/AdminUsuarios/Editar.cshtml`

**Checkpoint**: edición y cambio de rol con efecto en la siguiente acción (FR-013).

---

## Phase 6: User Story 4 - Desactivar y reactivar usuarios (Priority: P1)

**Goal**: desactivar en vez de borrar (la sesión cae y el historial se conserva), reactivar, y que siempre quede un admin activo.

**Independent Test**: desactivar un cliente con compras, verificar que no entra y que sus compras siguen; reactivarlo (quickstart #8, #9).

### Tests for User Story 4

- [ ] T033 [P] [US4] Prueba unitaria de `Usuario.Desactivar` (propia cuenta → "No puedes desactivar tu propia cuenta"; último admin; cliente OK) y `Reactivar` ("El usuario ya está activo") en `tests/EventosCostaRica.UnitTests/Domain/UsuarioAdministracionPruebas.cs`
- [ ] T034 [P] [US4] Prueba de integración `UltimoAdministradorPruebas`: SQLite en archivo temporal con dos admins A y B; desactivaciones mutuas concurrentes (dos `DbContext`, `Task.WhenAll`) → siempre queda exactamente 1 admin activo y una operación recibe el error de último admin o 409, en `tests/EventosCostaRica.IntegrationTests/Persistencia/UltimoAdministradorPruebas.cs`
- [ ] T035 [P] [US4] Prueba de integración: un usuario desactivado con sesión abierta es redirigido al login con "Tu cuenta está desactivada…" en su siguiente petición; tras reactivarlo, entra, en `tests/EventosCostaRica.IntegrationTests/Web/DesactivacionPruebas.cs`
- [ ] T036 [P] [US4] Prueba unitaria `ServicioAdministracionUsuariosEstadoPruebas`: `DesactivarAsync` → 404; 400 por propia cuenta o último admin sin confirmar la transacción; 409 "Intenta de nuevo" si `IniciarTransaccionAsync` falla por base ocupada; 200 "Usuario desactivado" invocando `InvalidarSesionesAsync`. `ReactivarAsync` → 404; 400 "El usuario ya está activo"; 200 "Usuario reactivado". En `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionUsuariosEstadoPruebas.cs`

### Implementation for User Story 4

- [ ] T037 [US4] Agregar `Resultado Desactivar(actorId, administradoresActivos)` y `Resultado Reactivar()` a `src/EventosCostaRica.Domain/Usuarios/Usuario.cs`
- [ ] T038 [US4] Agregar `InvalidarSesionesAsync(id)` (`UpdateSecurityStampAsync`) a `IServicioIdentidad` y a `ServicioIdentidad`. Extender `ActualizarDatosAsync` para sincronizar `Activo`:
  - Desactivado → `LockoutEnd = DateTimeOffset.MaxValue`.
  - Reactivado → `LockoutEnd = null` y `AccessFailedCount = 0`.
  - Archivo: `src/EventosCostaRica.Infrastructure/Identidad/ServicioIdentidad.cs`.
- [ ] T039 [US4] Implementar `DesactivarAsync` (transacción inmediata; si la base está ocupada más allá del timeout → 409 "Intenta de nuevo"; regla → 400; `ActualizarDatosAsync` + `InvalidarSesionesAsync`; 200 "Usuario desactivado") y `ReactivarAsync` (200 "Usuario reactivado") en `src/EventosCostaRica.Application/Usuarios/ServicioAdministracionUsuarios.cs`
- [ ] T040 [US4] Agregar las acciones `ConfirmarCambioEstado` GET (`{id:guid}/estado`, vista con `UsuarioDetalleDto`), `Desactivar` POST y `Reactivar` POST en `src/EventosCostaRica.Web/Controllers/AdminUsuariosController.cs`
- [ ] T041 [P] [US4] Crear `Views/AdminUsuarios/_ModalConfirmacion.cshtml` (`modal` de daisyUI con Alpine, nombre del usuario y formulario POST con antiforgery) y `ConfirmarCambioEstado.cshtml` (alternativa sin JavaScript) en `src/EventosCostaRica.Web/Views/AdminUsuarios/`

**Checkpoint**: SC-003 y FR-007 a FR-010 y FR-012 se cumplen.

---

## Phase 7: User Story 5 - Restablecer contraseña (Priority: P2)

**Goal**: el admin asigna una contraseña temporal a otro usuario (lo desbloquea, cierra sus sesiones y le exige cambiarla).

**Independent Test**: restablecer la contraseña de un cliente bloqueado y entrar con la nueva (quickstart #10, #11).

### Tests for User Story 5

- [ ] T042 [P] [US5] Prueba unitaria de `Usuario.ValidarRestablecimiento` ("Para cambiar tu contraseña usa Mi perfil") y `MarcarCambioObligatorio` en `tests/EventosCostaRica.UnitTests/Domain/UsuarioAdministracionPruebas.cs`
- [ ] T043 [P] [US5] Prueba unitaria de `RestablecerContrasenaAsync`: 400 por política o propia cuenta, 404, 200 "Contraseña restablecida" y que marca el cambio obligatorio, en `tests/EventosCostaRica.UnitTests/Application/ServicioAdministracionUsuariosRestablecerPruebas.cs`
- [ ] T044 [P] [US5] Prueba de integración: usuario bloqueado con sesión abierta en otro cliente; tras restablecer, la sesión cae, el lockout desaparece y el login lleva al cambio obligatorio, en `tests/EventosCostaRica.IntegrationTests/Web/RestablecerContrasenaPruebas.cs`

### Implementation for User Story 5

- [ ] T045 [US5] Agregar `Resultado ValidarRestablecimiento(actorId)` y `void MarcarCambioObligatorio()` a `src/EventosCostaRica.Domain/Usuarios/Usuario.cs`
- [ ] T046 [US5] Agregar `RestablecerContrasenaAsync(id, nueva)` a `IServicioIdentidad` y a `ServicioIdentidad` (`GeneratePasswordResetTokenAsync` + `ResetPasswordAsync`, `SetLockoutEndDateAsync(null)`, `ResetAccessFailedCountAsync`) en `src/EventosCostaRica.Infrastructure/Identidad/ServicioIdentidad.cs`
- [ ] T047 [P] [US5] Crear `RestablecerContrasenaDto` y `RestablecerContrasenaDtoValidador` (`ReglasContrasena` + confirmación) en `src/EventosCostaRica.Application/Usuarios/`
- [ ] T048 [US5] Implementar `ServicioAdministracionUsuarios.RestablecerContrasenaAsync` (validar → cargar → `ValidarRestablecimiento` → `RestablecerContrasenaAsync` → `MarcarCambioObligatorio` → `ActualizarDatosAsync`) en `src/EventosCostaRica.Application/Usuarios/ServicioAdministracionUsuarios.cs`
- [ ] T049 [US5] Agregar las acciones `RestablecerContrasena` GET/POST (`{id:guid}/restablecer-contrasena`) y `RestablecerContrasenaViewModel` (compuesto: `UsuarioDetalleDto` + `RestablecerContrasenaDto`) en `src/EventosCostaRica.Web/Controllers/AdminUsuariosController.cs`
- [ ] T050 [P] [US5] Crear `Views/AdminUsuarios/RestablecerContrasena.cshtml` en `src/EventosCostaRica.Web/Views/AdminUsuarios/RestablecerContrasena.cshtml`

**Checkpoint**: las 5 historias de 002 funcionan.

---

## Phase 8: Polish & Cross-Cutting Concerns

- [ ] T051 [P] Actualizar `docs/diagramas/er.md` y `clases-dominio.md` según la migración y el código; verificar `docs/diagramas/estados.md` (Usuario)
- [ ] T052 [P] Actualizar `README.md` (patrones: transacción inmediata para invariantes, normalización de búsqueda)
- [ ] T053 Ejecutar `dotnet build` sin warnings y `dotnet test`; validar los 12 escenarios de `quickstart.md`

---

## Dependencies & Execution Order

- **Phase 2** depende de 001 (Foundational + US1) y bloquea todas las historias de 002.
- **US1** es independiente tras la Phase 2.
- **US2, US3, US4 y US5** necesitan la lista de US1 para navegar, pero se prueban solas por URL.
- **US3 y US4** comparten `ContarAdministradoresActivosAsync` (T029); hacer US3 antes que US4.
- **US5** es independiente de US3 y US4.
- Las pruebas de cada historia se escriben primero y deben fallar.

### Parallel Opportunities

- T002, T003 y T006 en paralelo.
- Tras la Phase 2: US2 y US5 en paralelo con US1; en Domain, cada historia toca `Usuario.cs`, así que conviene coordinar (o hacer T019, T027, T037 y T045 en secuencia).

## Parallel Example: User Story 4

```text
Task: "T033 Pruebas de Desactivar/Reactivar"
Task: "T034 UltimoAdministradorPruebas (concurrencia)"
Task: "T035 DesactivacionPruebas (sesión cae)"
Task: "T041 Modal de confirmación"
```

## Implementation Strategy

- **MVP**: Phase 2 + US1 (consultar) + US2 (crear).
- **Incremental**: US3 → US4 (incluye la garantía del último admin) → US5.
- Validar cada historia con el quickstart antes de seguir.
