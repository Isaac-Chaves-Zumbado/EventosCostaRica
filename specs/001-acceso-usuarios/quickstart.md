# Quickstart: Acceso de Usuarios

Guía para validar la feature de punta a punta. Detalles de rutas y servicios en
[contracts/](contracts/) y del modelo en [data-model.md](data-model.md).

## Prerrequisitos

- .NET SDK 10.0.400 o superior (`dotnet --version`).
- PowerShell 5.1 o superior.
- Licencia Community de AutoMapper (opcional; sin ella solo aparece una advertencia en el log).

## Preparación (una vez por equipo)

```powershell
# Desde la raíz del repositorio
./scripts/tailwind.ps1                      # descarga el CLI de Tailwind y daisyUI a tools/
dotnet user-secrets --project src/EventosCostaRica.Web set "AdministradorInicial:Correo" "admin@eventoscr.test"
dotnet user-secrets --project src/EventosCostaRica.Web set "AdministradorInicial:Contrasena" "<contraseña que cumpla la política>"
dotnet user-secrets --project src/EventosCostaRica.Web set "AdministradorInicial:Nombre" "Admin"
dotnet user-secrets --project src/EventosCostaRica.Web set "AdministradorInicial:Apellidos" "Inicial"
dotnet user-secrets --project src/EventosCostaRica.Web set "DatosDemo:ContrasenaClientes" "<contraseña que cumpla la política>"   # requerida con la demo habilitada
dotnet user-secrets --project src/EventosCostaRica.Web set "AutoMapper:LicenseKey" "<clave>"   # opcional
```

## Compilar, probar y ejecutar

```powershell
dotnet build                                 # debe terminar sin warnings (TreatWarningsAsErrors)
dotnet test                                  # unitarias + integración
dotnet run --project src/EventosCostaRica.Web  # aplica migraciones y la semilla al arrancar
```

Con `ASPNETCORE_ENVIRONMENT=Development` se cargan los datos de demostración (2 clientes). Para
probar sin ellos: `$env:DatosDemo__Habilitado="false"` con una base nueva (borrar
`src/EventosCostaRica.Web/App_Data/eventos.db`).

## Escenarios de validación

| # | Escenario (spec) | Pasos | Resultado esperado |
|---|---|---|---|
| 1 | US6 / SC-006 | Base nueva, arrancar e iniciar sesión con el admin de user-secrets | Entra; el menú muestra Administración y Reportes |
| 2 | US6.2 | Reiniciar la app | No se duplican el admin ni los clientes demo |
| 3 | US6.3 | Base nueva con `DatosDemo__Habilitado=false` | Solo existen los roles y el admin |
| 4 | US1.2 | Login con contraseña incorrecta | "Correo o contraseña incorrectos" |
| 5 | US4 / SC-004 | 5 fallos seguidos y luego la contraseña correcta | "Cuenta bloqueada temporalmente…" durante 15 min |
| 6 | US2 | Registrarse con datos válidos | Sesión iniciada como Cliente; sin opciones de administración |
| 7 | US2.2 | Registrar `ADMIN@eventoscr.test ` (mayúsculas y espacio) | "Ya existe una cuenta con este correo" |
| 8 | US3.4 / SC-003 | Como Cliente, abrir `/admin/usuarios` | "Acceso denegado" |
| 9 | US5.3 + aclaración | Sesión en dos navegadores; cambiar la contraseña en uno | El otro vuelve al login en su siguiente clic; el actual sigue dentro |
| 10 | FR-016 | Dejar la sesión inactiva más de 30 min (o forzarlo en la prueba de integración con `FakeTimeProvider`) | Se pide iniciar sesión y luego regresa a la página |
| 11 | FR-015 | `/cuenta/iniciar-sesion?returnUrl=https://ejemplo.com` | Tras login va a `/` |
| 12 | FR-018 | Usuario con marca de cambio obligatorio (creado en 002) inicia sesión | Solo puede cambiar la contraseña o cerrar sesión |

## Pruebas automatizadas clave

- `UnitTests/Domain/UsuarioPruebas`: registro y actualización de perfil (límites 1/100,
  espacios).
- `UnitTests/Application/ServicioCuentaPruebas`: cada `ResultadoInicioSesion` se traduce a su
  código (200, 401, 403) y el correo duplicado a 409.
- `IntegrationTests/Web/AutenticacionPruebas` (`WebApplicationFactory`): lockout 5/15,
  expulsión por cambio de contraseña, filtro de cambio obligatorio y open redirect.
- `IntegrationTests/Persistencia/MigracionesPruebas`: se aplican sobre SQLite en memoria y la
  semilla es idempotente.
