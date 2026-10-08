# Data Model: Administración de Usuarios

**Feature**: `002-administracion-usuarios` | **Fecha**: 2026-10-07

Extiende la entidad `Usuario` definida en [001/data-model.md](../001-acceso-usuarios/data-model.md).
No crea tablas nuevas.

## Cambios en `Usuario` (Domain/Usuarios)

**Métodos nuevos (reglas)**:

| Método | Regla | Error devuelto (`Resultado.Error`) |
|---|---|---|
| `static CrearPorAdministrador(nombre, apellidos, correo, rol, ahora)` | Crea un usuario activo con el rol indicado y `DebeCambiarContrasena = true` | — |
| `ActualizarDatos(nombre, apellidos, correo)` | Mismas validaciones de 001 | Datos inválidos |
| `CambiarRol(nuevoRol, actorId, administradoresActivos)` | El actor no puede quitarse el rol a sí mismo; no puede quedar 0 administradores activos | "No puedes quitarte tu propio rol de administrador" / "El sistema debe tener al menos un administrador activo" |
| `Desactivar(actorId, administradoresActivos)` | No puede desactivarse a sí mismo; si es administrador activo, debe haber otro | "No puedes desactivar tu propia cuenta" / "El sistema debe tener al menos un administrador activo" |
| `Reactivar()` | Solo si está desactivado | "El usuario ya está activo" |
| `ValidarRestablecimiento(actorId)` | El actor no puede restablecer su propia contraseña | "Para cambiar tu contraseña usa Mi perfil" |
| `MarcarCambioObligatorio()` | Pone `DebeCambiarContrasena = true` | — |

`administradoresActivos` es el conteo leído dentro de la transacción (research R3).

**Precedencia de reglas**: primero la regla de propia cuenta y después la de último
administrador. Como el actor siempre es un administrador activo, la regla de último
administrador solo se activa en operaciones concurrentes (dos administradores que se desactivan
o se quitan el rol mutuamente) o si el estado de la base cambió entre la carga y el guardado.

## Cambios en persistencia (`ApplicationUser`)

| Columna | Tipo SQLite | Restricción |
|---|---|---|
| `BusquedaNormalizada` | TEXT(400) | NOT NULL; minúsculas y sin tildes de nombre, apellidos y correo (research R1) |

Migración: `AgregarBusquedaNormalizadaUsuarios`.

## Componente compartido `NormalizadorTexto` (Domain/Comun)

`static string Normalizar(string texto)`: recorta, pasa a minúsculas invariantes y elimina las
marcas diacríticas. Lo usan también los eventos (003) y la cartelera (004).

## DTOs de Application (Usuarios)

| DTO | Campos |
|---|---|
| `FiltroUsuariosDto` | `Busqueda?` (≤100), `Rol?` (`RolUsuario`), `Estado?` (`Activos`/`Desactivados`), `Pagina` (≥1) |
| `UsuarioListadoDto` | `Id`, `NombreCompleto`, `Correo`, `Rol`, `Activo`, `FechaRegistro` |
| `UsuarioDetalleDto` | `Id`, `Nombre`, `Apellidos`, `Correo`, `Rol`, `Activo`, `DebeCambiarContrasena`, `FechaRegistro` |
| `CrearUsuarioDto` | `Nombre`, `Apellidos`, `Correo`, `Rol`, `Contrasena`, `ConfirmacionContrasena` |
| `EditarUsuarioDto` | `Nombre`, `Apellidos`, `Correo`, `Rol` |
| `RestablecerContrasenaDto` | `NuevaContrasena`, `ConfirmacionContrasena` |

Validadores: `CrearUsuarioDtoValidador` (reutiliza las reglas de contraseña de 001),
`EditarUsuarioDtoValidador`, `RestablecerContrasenaDtoValidador` y `FiltroUsuariosDtoValidador`.
