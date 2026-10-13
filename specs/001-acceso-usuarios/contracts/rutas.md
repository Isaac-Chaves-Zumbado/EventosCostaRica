# Contrato de rutas (MVC): Acceso de Usuarios

Todas las respuestas son vistas Razor salvo que se indique. Todo `POST` exige token antiforgery.
Los códigos son los de `Respuesta<T>` que el controlador traduce (research R11).

| Controller.Acción | Verbo | Ruta | Acceso | Modelo | Resultado |
|---|---|---|---|---|---|
| `CuentaController.IniciarSesion` | GET | `/cuenta/iniciar-sesion?returnUrl=` | Anónimo (con sesión → redirige a `/`) | `IniciarSesionDto` + `returnUrl` | Formulario |
| `CuentaController.IniciarSesion` | POST | `/cuenta/iniciar-sesion` | Anónimo | `IniciarSesionDto` + `returnUrl` | 200 → `returnUrl` local o `/` (o cambio obligatorio); 400 campos; 401 "Correo o contraseña incorrectos"; 403 bloqueada o desactivada |
| `CuentaController.Registrarse` | GET | `/cuenta/registrarse?returnUrl=` | Anónimo (con sesión → `/`) | `RegistroClienteDto` + `returnUrl` | Formulario |
| `CuentaController.Registrarse` | POST | `/cuenta/registrarse` | Anónimo | `RegistroClienteDto` + `returnUrl` | 200 → sesión iniciada y `/` (o `returnUrl`); 400 reglas o confirmación; 409 "Ya existe una cuenta con este correo" |
| `CuentaController.CerrarSesion` | POST | `/cuenta/cerrar-sesion` | Autenticado | — | Redirige a `/` |
| `CuentaController.AccesoDenegado` | GET | `/cuenta/acceso-denegado` | Todos | — | Vista 403 "Acceso denegado" |
| `CuentaController.CambiarContrasenaObligatoria` | GET | `/cuenta/cambiar-contrasena-obligatoria` | Autenticado con marca | `CambiarContrasenaDto` | Formulario |
| `CuentaController.CambiarContrasenaObligatoria` | POST | `/cuenta/cambiar-contrasena-obligatoria` | Autenticado con marca | `CambiarContrasenaDto` | 200 → `/`; 400 reglas, actual incorrecta o nueva igual a la actual |
| `PerfilController.Index` | GET | `/perfil` | Autenticado | `PerfilViewModel` (compuesto: `PerfilDto` + `CambiarContrasenaDto`) | Datos (correo y rol de solo lectura) |
| `PerfilController.ActualizarDatos` | POST | `/perfil` | Autenticado | `ActualizarPerfilDto` | 200 "Perfil actualizado"; 400 |
| `PerfilController.CambiarContrasena` | POST | `/perfil/contrasena` | Autenticado | `CambiarContrasenaDto` | 200 "Contraseña actualizada" (las otras sesiones se cierran); 400 "La contraseña actual no es correcta" o reglas |
| `AdministracionController.Index` | GET | `/admin` | Administrador | — | Panel con enlaces a Usuarios, Eventos, Categorías y Reportes; Cliente → "Acceso denegado" |
| `CarteleraController.Index` (temporal) | GET | `/` | Todos | — | Página "Próximamente" hasta que la spec 004 implemente la cartelera |
| `ErrorController.Index` | GET | `/error/{codigo?}` | Todos | — | 404 "Página no encontrada", 500 genérico |

## Filtros y comportamiento transversal

- `FiltroCambioContrasenaObligatorio` (global): si el usuario tiene el claim
  `debe_cambiar_contrasena`, toda acción (salvo `CambiarContrasenaObligatoria`, `CerrarSesion` y
  `Error`) redirige a `/cuenta/cambiar-contrasena-obligatoria`.
- `ValidadorSesion` (evento de cookie): si el security stamp cambió o el usuario está inactivo,
  cierra la sesión y redirige a `/cuenta/iniciar-sesion?motivo=desactivada|sesion-cerrada`.
- Menú (`_Menu`): visitante → Inicio, Iniciar sesión, Registrarse. Cliente → Inicio, Mis
  boletos, Mi perfil, Cerrar sesión. Administrador → además Administración (Usuarios, Eventos,
  Categorías) y Reportes (Ocupación, Ingresos, Ventas por categoría).
