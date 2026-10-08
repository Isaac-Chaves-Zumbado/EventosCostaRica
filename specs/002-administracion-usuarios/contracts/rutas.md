# Contrato de rutas (MVC): Administración de Usuarios

Controlador `AdminUsuariosController` con `[Authorize(Policy = "SoloAdministrador")]`. Cliente
o visitante → `/cuenta/acceso-denegado` o login (FR-001). Todo `POST` lleva antiforgery.

| Acción | Verbo | Ruta | Modelo | Resultado |
|---|---|---|---|---|
| `Index` | GET | `/admin/usuarios?busqueda=&rol=&estado=&pagina=` | `ListadoUsuariosViewModel` (filtro + `ResultadoPaginado<UsuarioListadoDto>`) | Tabla de 10 por página; sin resultados → "No se encontraron usuarios" y "Limpiar filtros" |
| `Crear` | GET | `/admin/usuarios/crear` | `CrearUsuarioDto` | Formulario |
| `Crear` | POST | `/admin/usuarios/crear` | `CrearUsuarioDto` | 200 → lista con "Usuario creado"; 400 reglas; 409 correo duplicado |
| `Editar` | GET | `/admin/usuarios/{id:guid}/editar` | `EditarUsuarioDto` (id en la ruta) | Formulario; 404 "Usuario no encontrado" |
| `Editar` | POST | `/admin/usuarios/{id:guid}/editar` | `EditarUsuarioDto` | 200 "Usuario actualizado"; 400 (incluye quitarse el rol o último admin); 404; 409 correo duplicado |
| `ConfirmarCambioEstado` | GET | `/admin/usuarios/{id:guid}/estado` | `UsuarioDetalleDto` | Página de confirmación (sin JavaScript) |
| `Desactivar` | POST | `/admin/usuarios/{id:guid}/desactivar` | — | 200 "Usuario desactivado"; 400 propia cuenta o último admin; 404; 409 base ocupada |
| `Reactivar` | POST | `/admin/usuarios/{id:guid}/reactivar` | — | 200 "Usuario reactivado"; 400 ya activo; 404 |
| `RestablecerContrasena` | GET | `/admin/usuarios/{id:guid}/restablecer-contrasena` | `RestablecerContrasenaViewModel` (compuesto: `UsuarioDetalleDto` + `RestablecerContrasenaDto`) | Formulario; 400 si es la propia cuenta ("Para cambiar tu contraseña usa Mi perfil") |
| `RestablecerContrasena` | POST | `/admin/usuarios/{id:guid}/restablecer-contrasena` | `RestablecerContrasenaDto` | 200 "Contraseña restablecida"; 400 reglas o propia cuenta; 404 |

Si `pagina` está fuera de rango, se muestra la última página válida sin error.
