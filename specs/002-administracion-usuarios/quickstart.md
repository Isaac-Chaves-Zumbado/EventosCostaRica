# Quickstart: Administración de Usuarios

Preparación y ejecución: [001/quickstart.md](../001-acceso-usuarios/quickstart.md). Requiere el
administrador inicial y los datos demo (2 clientes).

## Escenarios de validación

| # | Escenario (spec) | Pasos | Resultado esperado |
|---|---|---|---|
| 1 | US1 | Admin → Administración > Usuarios | Tabla de 10 por página, ordenada por nombre |
| 2 | US1.2 | Buscar `JOSE` cuando existe "José" | Aparece (sin distinguir tildes ni mayúsculas) |
| 3 | US1.3 | Filtro Rol=Cliente y Estado=Desactivados y luego página 2 | Se conservan los filtros en la URL |
| 4 | US2 / FR-014 | Crear un Administrador; cerrar sesión; entrar con él | Pide cambiar la contraseña y después muestra el menú de admin |
| 5 | US2.2 | Crear con el correo de un usuario desactivado | "Ya existe una cuenta con este correo" |
| 6 | US3.3 | Cambiar un Cliente con sesión abierta a Administrador | En su siguiente clic ve Administración |
| 7 | US3.4 | Editarse a sí mismo quitando el rol | "No puedes quitarte tu propio rol de administrador" |
| 8 | US4.1 | Desactivar un cliente con sesión abierta en otro navegador | Su siguiente clic lo lleva al login con "Tu cuenta está desactivada…" |
| 9 | US4.4 / SC-003 | Con dos admins (A y B), cada uno desactiva al otro al mismo tiempo (prueba de integración `UltimoAdministradorPruebas`) | Una operación gana; la otra recibe "El sistema debe tener al menos un administrador activo" |
| 10 | US5 | Restablecer la contraseña de un cliente bloqueado | Se desbloquea; su sesión abierta cae; al entrar debe cambiarla |
| 11 | US5.4 | Restablecer la propia contraseña | "Para cambiar tu contraseña usa Mi perfil" |
| 12 | Caso borde | `/admin/usuarios?pagina=999` | Última página válida |

## Pruebas automatizadas clave

- `UnitTests/Domain/UsuarioAdministracionPruebas`: `Desactivar`, `CambiarRol` y
  `ValidarRestablecimiento` (actor = objetivo, conteo 1 vs. 2).
- `UnitTests/Application/ServicioAdministracionUsuariosPruebas`: códigos 200/400/404/409 y que
  la transacción no se confirma si hay error.
- `IntegrationTests/Persistencia/UltimoAdministradorPruebas`: dos desactivaciones mutuas en
  paralelo sobre SQLite (archivo temporal, dos conexiones) → siempre queda 1 admin activo.
- `IntegrationTests/Persistencia/BusquedaUsuariosPruebas`: búsqueda sin tildes traducida a SQL.
