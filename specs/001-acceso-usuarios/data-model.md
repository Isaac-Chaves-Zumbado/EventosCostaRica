# Data Model: Acceso de Usuarios

**Feature**: `001-acceso-usuarios` | **Fecha**: 2026-10-07

## Tipos base (Domain/Comun)

| Tipo | Descripción |
|---|---|
| `Entidad<TId>` | Clase base con `Id`. |
| `Resultado` | Resultado de una regla de Domain: `EsCorrecto`, `Mensaje`. Fábricas `Exito()` y `Error(mensaje)`. Las reglas nunca lanzan excepciones. |

## Entidad `Usuario` (Domain/Usuarios)

Representación de dominio de una persona con acceso. La persistencia la hace Identity a través
de `ApplicationUser` (Infrastructure); ver research R3.

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | `Guid` | Generado al crear. |
| `Nombre` | `string` | Obligatorio, 1–100 caracteres, sin espacios al inicio o al final, no solo espacios. |
| `Apellidos` | `string` | Igual que `Nombre`. |
| `Correo` | `string` | Obligatorio, formato válido, ≤ 150, se recorta; único sin distinguir mayúsculas. |
| `Rol` | `RolUsuario` | `Cliente` o `Administrador`; exactamente uno. |
| `Activo` | `bool` | `true` al crear. |
| `DebeCambiarContrasena` | `bool` | `false` en el registro público; `true` cuando un admin asigna la contraseña (spec 002). |
| `FechaRegistro` | `DateTime` | Hora de Costa Rica, tomada de `RelojCostaRica`. |

**Métodos (reglas)** de 001:

- `static Usuario RegistrarCliente(nombre, apellidos, correo, ahora)`: crea con rol Cliente,
  activo y sin cambio obligatorio.
- `Resultado ActualizarPerfil(nombre, apellidos)`: valida largo y contenido y actualiza.
- `void MarcarContrasenaCambiada()`: pone `DebeCambiarContrasena = false`.

Las reglas de administración (desactivar, cambiar rol, restablecer) se agregan en la spec 002.

## Enumeración `RolUsuario`

`Cliente = 1`, `Administrador = 2`. Los nombres de rol de Identity son las constantes
`Roles.Cliente` y `Roles.Administrador` (Application/Comun).

## Persistencia (Infrastructure/Identidad)

`ApplicationUser : IdentityUser<Guid>` agrega:

| Columna | Tipo SQLite | Restricción |
|---|---|---|
| `Nombre` | TEXT(100) | NOT NULL |
| `Apellidos` | TEXT(100) | NOT NULL |
| `Activo` | INTEGER (bool) | NOT NULL, default 1 |
| `DebeCambiarContrasena` | INTEGER (bool) | NOT NULL, default 0 |
| `FechaRegistro` | TEXT (DateTime) | NOT NULL |

Campos administrados por Identity y usados por estas reglas: `Email`/`NormalizedEmail` (índice
único; `UserName = Email`), `PasswordHash` (nunca texto plano, SC-005), `SecurityStamp` (R5),
`AccessFailedCount`, `LockoutEnd`, `LockoutEnabled` (R6).

Tablas de Identity: `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` (más las estándar de
claims, logins y tokens, sin uso funcional). Semilla: roles `Administrador` y `Cliente` y el
administrador inicial (research R13).

## Estados del usuario

Ver `docs/diagramas/estados.md` (Usuario): Activo, CambioPendiente, Bloqueado y Desactivado.

| Estado | Cómo se representa |
|---|---|
| Activo | `Activo = 1`, `LockoutEnd` nulo o pasado, `DebeCambiarContrasena = 0` |
| CambioPendiente | `DebeCambiarContrasena = 1` |
| Bloqueado | `LockoutEnd > ahora` y `Activo = 1` |
| Desactivado | `Activo = 0` y `LockoutEnd = máximo` |

## DTOs de Application (Cuentas)

| DTO | Campos |
|---|---|
| `IniciarSesionDto` | `Correo`, `Contrasena` |
| `RegistroClienteDto` | `Nombre`, `Apellidos`, `Correo`, `Contrasena`, `ConfirmacionContrasena` |
| `PerfilDto` | `Id`, `Nombre`, `Apellidos`, `Correo`, `Rol` |
| `ActualizarPerfilDto` | `Nombre`, `Apellidos` |
| `CambiarContrasenaDto` | `ContrasenaActual`, `NuevaContrasena`, `ConfirmacionContrasena` |
| `SesionDto` | `UsuarioId`, `NombreCompleto`, `Rol`, `DebeCambiarContrasena` |

Validadores FluentValidation: `IniciarSesionDtoValidador`, `RegistroClienteDtoValidador`
(política de contraseña de FR-008 y confirmación), `ActualizarPerfilDtoValidador` y
`CambiarContrasenaDtoValidador` (en el cambio obligatorio, la nueva debe ser distinta de la
actual).
