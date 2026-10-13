# Research: Administración de Usuarios

**Feature**: `002-administracion-usuarios` | **Fecha**: 2026-10-07

La base técnica (versiones, Identity, sesiones, `Respuesta<T>`, pruebas) está en
[001/research.md](../001-acceso-usuarios/research.md). Aquí solo van las decisiones propias de
esta feature.

## R1. Búsqueda sin distinguir mayúsculas ni tildes en SQLite (US1.2)

- **Decisión**: columna `BusquedaNormalizada` en `AspNetUsers` con
  `nombre + " " + apellidos + " " + correo`, en minúsculas y sin diacríticos (`Normalize(FormD)`
  y descartar `NonSpacingMark`). `NormalizadorTexto.Normalizar` vive en `Domain/Comun` y se
  reutiliza en eventos (003/004). La columna se recalcula cada vez que `ServicioIdentidad`
  guarda un usuario. La consulta usa `EF.Functions.Like(u.BusquedaNormalizada, "%" + termino + "%")`
  con el término normalizado igual y los comodines `%` y `_` escapados.
- **Razón**: `lower()` y `LIKE` de SQLite solo pliegan ASCII y no ignoran tildes; una columna
  normalizada se traduce a SQL y no carga toda la tabla en memoria.
- **Alternativas**: colación ICU en SQLite (requiere extensión nativa); filtrar en memoria (no
  escala y rompe la paginación en SQL).

## R2. Listado, filtros y paginación (FR-002, FR-003)

- **Decisión**: GET con parámetros de consulta (`busqueda`, `rol`, `estado`, `pagina`) para
  que los filtros se conserven al paginar. Proyección `AsNoTracking` a `UsuarioListadoDto`
  ordenada por `Nombre`, `Apellidos`. Tamaño 10. Si `pagina` excede el total, se recalcula a la
  última página válida (mínimo 1) antes de consultar.
- **Razón**: consultas traducibles y baratas; comportamiento de borde definido en la spec.

## R3. Garantía de al menos un administrador activo (FR-010, caso borde concurrente)

- **Decisión**: desactivar y cambiar de rol se ejecutan dentro de `IUnidadDeTrabajo.IniciarTransaccionAsync`.
  En SQLite, `BeginTransaction` de Microsoft.Data.Sqlite es inmediata (`BEGIN IMMEDIATE`) por
  defecto, así que toma el bloqueo de escritura al inicio y serializa las operaciones. Dentro
  de la transacción se cuentan los administradores activos y se aplica la regla de Domain
  (`Usuario.Desactivar` o `Usuario.CambiarRol`, que reciben ese conteo). Si otra escritura
  mantiene el bloqueo más allá del `busy timeout`, la operación devuelve 409 "Intenta de
  nuevo".
- **Razón**: dos administradores que se desactivan mutuamente al mismo tiempo quedan
  serializados; el segundo ve el conteo actualizado y recibe el error de último administrador.
- **Alternativas**: comprobar fuera de la transacción (condición de carrera); trigger en BD
  (oculta la regla de negocio fuera de Domain).

## R4. Ediciones concurrentes (caso borde "últimos datos enviados")

- **Decisión**: cada guardado carga el usuario fresco, aplica los cambios y llama a
  `UserManager.UpdateAsync`. El `ConcurrencyStamp` de Identity no viaja en el formulario, así
  que gana el último guardado. Si el usuario ya no existe, la respuesta es 404 "Usuario no
  encontrado".
- **Razón**: es el comportamiento que pide la spec, sin control optimista visible.

## R5. Restablecer contraseña (FR-011, FR-014)

- **Decisión**: `GeneratePasswordResetTokenAsync` + `ResetPasswordAsync` (necesita
  `AddDefaultTokenProviders`), luego `SetLockoutEndDateAsync(null)`,
  `ResetAccessFailedCountAsync` y `DebeCambiarContrasena = true`. `ResetPasswordAsync` actualiza
  el security stamp, así que todas las sesiones del usuario caen en su siguiente acción (001
  R5). Domain valida que el actor no sea el mismo usuario (`Usuario.ValidarRestablecimiento`).
- **Razón**: API oficial de Identity; aplica la política de contraseñas y rota el stamp.

## R6. Desactivar y reactivar (FR-007, FR-008, FR-013)

- **Decisión**: desactivar pone `Activo = false`, `LockoutEnd = DateTimeOffset.MaxValue` y
  actualiza el security stamp (la sesión abierta cae en su siguiente acción). Reactivar pone
  `Activo = true`, `LockoutEnd = null` y `AccessFailedCount = 0`. Los boletos no se tocan (la
  FK de compras apunta al usuario, que nunca se borra).
- **Razón**: la constitución (III) exige desactivar con lockout y nunca borrar.

## R7. Cambio de rol (FR-005, FR-013)

- **Decisión**: `RemoveFromRoleAsync` + `AddToRoleAsync` dentro de la transacción de R3, sin
  tocar el security stamp. El principal se reconstruye en cada petición (001 R5), así que el
  nuevo rol aplica en la siguiente acción sin cerrar la sesión.
- **Razón**: no expulsa al usuario sin necesidad y cumple "a más tardar en su siguiente acción".

## R8. Confirmaciones (FR-012)

- **Decisión**: los botones Desactivar y Reactivar abren un `modal` de daisyUI (controlado con
  Alpine.js) con el nombre del usuario y un formulario POST con antiforgery. Sin JavaScript,
  el botón lleva a una página de confirmación equivalente.
- **Razón**: confirmación explícita, accesible y sin peticiones GET que cambien estado.

## R9. Listado con `ProjectTo` (001 R19)

- **Decisión**: `RepositorioUsuarios.ListarAsync` arma la consulta unida `AspNetUsers` +
  `AspNetUserRoles` + `AspNetRoles` en un tipo intermedio `UsuarioConRol` (usuario y nombre del
  rol), aplica filtros, orden y paginación, y proyecta con
  `ProjectTo<UsuarioListadoDto>(mapper.ConfigurationProvider)` usando el perfil
  `PerfilMapeoIdentidad` (Infrastructure, porque `ApplicationUser` vive ahí).
- **Razón**: el mapeo entidad → DTO queda en un perfil de AutoMapper (constitución I) y se
  traduce a SQL.
