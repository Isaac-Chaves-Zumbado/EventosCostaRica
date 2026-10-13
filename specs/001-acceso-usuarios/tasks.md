---

description: "Lista de tareas para implementar Acceso de Usuarios (incluye la base técnica de la solución)"
---

# Tasks: Acceso de Usuarios

**Input**: Documentos de diseño en `/specs/001-acceso-usuarios/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: INCLUIDOS. La constitución (principio IV) exige pruebas unitarias de Domain y
servicios, y pruebas de integración de migraciones.

**Organization**: tareas agrupadas por historia de usuario. La fase de la US6 (administrador
inicial, P1) va primero porque las pruebas independientes de las demás historias usan ese
administrador.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: se puede hacer en paralelo (archivos distintos, sin dependencias pendientes)
- **[Story]**: historia de usuario de la spec (US1…US6)
- Rutas relativas a la raíz del repositorio

## Path Conventions

- Código: `src/EventosCostaRica.{Domain,Application,Infrastructure,Web}/`
- Pruebas: `tests/EventosCostaRica.{UnitTests,IntegrationTests}/`

---

## Phase 1: Setup (infraestructura compartida)

**Purpose**: crear la solución, los proyectos y las herramientas de compilación (research R1, R2, R15)

- [X] T001 Crear `global.json` en la raíz con `"sdk": { "version": "10.0.400", "rollForward": "latestFeature" }`
- [X] T002 Crear la solución `EventosCostaRica.slnx` y los proyectos `src/EventosCostaRica.Domain` (classlib), `src/EventosCostaRica.Application` (classlib), `src/EventosCostaRica.Infrastructure` (classlib), `src/EventosCostaRica.Web` (mvc), `tests/EventosCostaRica.UnitTests` y `tests/EventosCostaRica.IntegrationTests` (xUnit v3); borrar `Class1.cs` y el `HomeController` y las vistas de ejemplo de la plantilla
- [X] T003 Configurar referencias entre proyectos en los `.csproj`: Application → Domain; Infrastructure → Application y Domain; Web → Application e Infrastructure; UnitTests → Domain y Application; IntegrationTests → Web e Infrastructure (Domain no referencia nada)
- [X] T004 [P] Crear `Directory.Build.props` con `TargetFramework=net10.0`, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended`, `EnforceCodeStyleInBuild=true`, `GenerateDocumentationFile=true` y `ManagePackageVersionsCentrally=true`
- [X] T005 [P] Crear `Directory.Packages.props` con las versiones de research R1: Microsoft.EntityFrameworkCore.Sqlite/Design/Tools 10.0.12, Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.12, AutoMapper 16.2.0, FluentValidation y FluentValidation.DependencyInjectionExtensions 12.1.1, xunit.v3 4.0.1, xunit.runner.visualstudio 4.0.0, Microsoft.NET.Test.Sdk 18.10.1, NSubstitute 6.2.0, NSubstitute.Analyzers.CSharp 1.0.17, Microsoft.AspNetCore.Mvc.Testing 10.0.12, Microsoft.Extensions.TimeProvider.Testing 10.10.0 y coverlet.collector 10.1.0; agregar los `PackageReference` sin versión en cada proyecto
- [X] T006 [P] Crear `.editorconfig` con las convenciones del principio IV (PascalCase en tipos y miembros, `_camelCase` en campos privados, prefijo `I` en interfaces, sufijo `Async`, `var` cuando el tipo es evidente, llaves obligatorias, indentación de 4 espacios)
- [X] T007 [P] Agregar a `.gitignore`: `src/EventosCostaRica.Web/App_Data/`, `src/EventosCostaRica.Web/wwwroot/uploads/`, `src/EventosCostaRica.Web/wwwroot/css/app.css` y `tools/`
- [X] T008 [P] Crear `scripts/tailwind.ps1`, que descarga a `tools/` `tailwindcss-windows-x64.exe` v4.3.3 (GitHub releases de tailwindlabs/tailwindcss), `daisyui.mjs` y `daisyui-theme.mjs` v5.7.47 (releases de saadeghi/daisyui), y admite el parámetro `-Watch` para compilar en modo observación
- [X] T009 Crear `src/EventosCostaRica.Web/Styles/app.css` (`@import "tailwindcss"; @source "../Views"; @plugin "../../../tools/daisyui.mjs" { themes: light --default, dark --prefersdark; }`) y un target MSBuild `CompilarTailwind` (BeforeTargets=Build, condicionado a que exista `tools/tailwindcss-windows-x64.exe`) en `src/EventosCostaRica.Web/EventosCostaRica.Web.csproj` que genere `wwwroot/css/app.css` minificado
- [X] T010 [P] Copiar Alpine.js 3.17.4 (`cdn.min.js`) a `src/EventosCostaRica.Web/wwwroot/lib/alpinejs/alpine.min.js` (archivo local, sin CDN en tiempo de ejecución)

---

## Phase 2: Foundational (prerrequisitos bloqueantes)

**Purpose**: contrato de respuesta, persistencia, Identity, manejo de errores, layout y pruebas, que usan TODAS las historias y features

**⚠️ CRITICAL**: ninguna historia puede empezar antes de cerrar esta fase

### Domain y Application (comunes)

- [X] T011 [P] Crear `Entidad<TId>`, `Resultado` (`EsCorrecto`, `Mensaje`, fábricas `Exito()` y `Error(mensaje)`) y `Resultado<T>` (agrega `Valor`) con comentarios `///` en `src/EventosCostaRica.Domain/Comun/`
- [X] T012 [P] Crear `Respuesta<T>` inmutable (`EsCorrecto`, `Mensaje`, `Codigo`, `Dato`, `Errores: IReadOnlyDictionary<string,string[]>`) con fábricas `Exito`, `Validacion`, `NoAutorizado` (401), `Prohibido` (403), `NoEncontrado` (404), `Conflicto` (409, con dato opcional) y `Error` (500) en `src/EventosCostaRica.Application/Comun/Respuesta.cs`
- [X] T013 [P] Crear `ResultadoPaginado<T>` (`Elementos`, `Pagina`, `TamanoPagina`, `TotalElementos`, `TotalPaginas`) con el método estático `AjustarPagina(pagina, total, tamano)`, que devuelve la última página válida (mínimo 1), en `src/EventosCostaRica.Application/Comun/ResultadoPaginado.cs`
- [X] T014 [P] Crear `RelojCostaRica` (inyecta `TimeProvider`; `AhoraCostaRica()` convierte `GetUtcNow()` con `TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica")` y devuelve `DateTime` local) en `src/EventosCostaRica.Application/Comun/RelojCostaRica.cs`
- [X] T015 [P] Crear las constantes `Roles.Administrador = "Administrador"` y `Roles.Cliente = "Cliente"` y `Politicas.SoloAdministrador` / `Politicas.UsuarioAutenticado` en `src/EventosCostaRica.Application/Comun/Roles.cs`
- [X] T016 [P] Crear `IRepositorio<T>`, `IUnidadDeTrabajo` (`GuardarCambiosAsync`, `IniciarTransaccionAsync`) e `ITransaccion : IAsyncDisposable` (`ConfirmarAsync`; liberar sin confirmar = rollback) en `src/EventosCostaRica.Application/Abstracciones/`, según contracts/servicios.md
- [X] T017 Crear `AgregarApplication(IServiceCollection, IConfiguration)` en `src/EventosCostaRica.Application/DependencyInjection.cs`: registra `RelojCostaRica`, los validadores con `AddValidatorsFromAssembly` y AutoMapper con `cfg.LicenseKey = configuration["AutoMapper:LicenseKey"]` (research R18)

### Infrastructure (persistencia e identidad)

- [X] T018 [P] Crear `ApplicationUser : IdentityUser<Guid>` con `Nombre` (≤100, requerido), `Apellidos` (≤100, requerido), `Activo` (bool, default true), `DebeCambiarContrasena` (bool, default false) y `FechaRegistro` (DateTime) en `src/EventosCostaRica.Infrastructure/Identidad/ApplicationUser.cs`
- [X] T019 Crear `AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>` que aplica las configuraciones del ensamblado, y `ApplicationUserConfiguracion` (longitudes 100/100, `Email` ≤150, defaults) en `src/EventosCostaRica.Infrastructure/Persistencia/AppDbContext.cs` y `Persistencia/Configuraciones/ApplicationUserConfiguracion.cs`
- [X] T020 Implementar `Repositorio<T>`, `UnidadDeTrabajo` y `Transaccion` (envuelve `IDbContextTransaction` de `Database.BeginTransactionAsync`; no diferida = `BEGIN IMMEDIATE`) en `src/EventosCostaRica.Infrastructure/Persistencia/`
- [X] T021 [P] Crear `DescriptorErroresIdentidad : IdentityErrorDescriber` con todos los mensajes en español (contraseña corta, sin mayúscula, sin minúscula, sin dígito, correo duplicado, concurrencia) en `src/EventosCostaRica.Infrastructure/Identidad/DescriptorErroresIdentidad.cs`
- [X] T022 Crear `AgregarInfrastructure(IServiceCollection, IConfiguration, IHostEnvironment)` en `src/EventosCostaRica.Infrastructure/DependencyInjection.cs`. Debe registrar:
  - SQLite con la cadena `ConnectionStrings:Predeterminada` (`Data Source=App_Data/eventos.db`), resuelta relativa al `ContentRoot`.
  - `AddIdentity<ApplicationUser, IdentityRole<Guid>>` con contraseña de `RequiredLength=8`, dígito, minúscula y mayúscula, `RequireNonAlphanumeric=false`; lockout de 5 intentos y 15 min con `AllowedForNewUsers=true`; `RequireUniqueEmail=true`; `AddDefaultTokenProviders` y `AddErrorDescriber<DescriptorErroresIdentidad>`.
  - `SecurityStampValidatorOptions.ValidationInterval=TimeSpan.Zero` (research R5).
  - `ConfigureApplicationCookie` con 30 min, `SlidingExpiration`, `HttpOnly`, `SecurePolicy=Always`, `SameSite=Lax` y las rutas `/cuenta/iniciar-sesion` y `/cuenta/acceso-denegado` (research R4).
  - `IRepositorio<>`, `IUnidadDeTrabajo` y `TimeProvider.System`.
- [X] T023 Crear `InicializadorBaseDatos` (aplica `Database.MigrateAsync()` y crea los roles `Administrador` y `Cliente` si no existen) e invocarlo al arrancar mediante el método de extensión `InicializarBaseDatosAsync(this WebApplication)` en `src/EventosCostaRica.Infrastructure/Semilla/InicializadorBaseDatos.cs`
- [X] T024 Generar la migración inicial `Inicial` (tablas de Identity con las columnas extra) en `src/EventosCostaRica.Infrastructure/Persistencia/Migraciones/` con `dotnet ef migrations add Inicial --project src/EventosCostaRica.Infrastructure --startup-project src/EventosCostaRica.Web --output-dir Persistencia/Migraciones`

### Web (composición, errores y layout)

- [X] T025 Escribir `src/EventosCostaRica.Web/Program.cs`:
  - Servicios: `AgregarApplication`, `AgregarInfrastructure`, MVC con el filtro global `AutoValidateAntiforgeryTokenAttribute`, políticas `SoloAdministrador` (rol Administrador) y `UsuarioAutenticado` (usuario autenticado), y `RequestLocalization` con cultura por defecto `es-CR`.
  - Middleware: `AddExceptionHandler<ManejadorExcepcionesGlobal>` + `AddProblemDetails`, `UseExceptionHandler`, `UseStatusCodePagesWithReExecute("/error/{0}")`, HSTS y HTTPS, archivos estáticos, autenticación y autorización.
  - Arranque: `await app.InicializarBaseDatosAsync()`. Agregar `public partial class Program;` para las pruebas.
- [X] T026 [P] Crear `ManejadorExcepcionesGlobal : IExceptionHandler` (registra con `ILogger` nivel Error y redirige a `/error/500` sin detalles internos) en `src/EventosCostaRica.Web/Infraestructura/ManejadorExcepcionesGlobal.cs`
- [X] T027 [P] Crear `ErrorController` (`/error/{codigo?}`: 404 "Página no encontrada", 403 → acceso denegado, otros → "Ocurrió un error inesperado") y las vistas `Views/Error/Index.cshtml` en `src/EventosCostaRica.Web/Controllers/ErrorController.cs`
- [X] T028 Crear `ControladorBase : Controller` con `AplicarRespuesta<T>(Respuesta<T>)`: 400 → errores a `ModelState`; 401/403 → `Forbid` o vista de acceso denegado; 404 → vista `NoEncontrado` con el mensaje; 409 y 200 → mensaje en `TempData` (toast). Agregar `UsuarioActualId` desde `ClaimTypes.NameIdentifier`, en `src/EventosCostaRica.Web/Controllers/ControladorBase.cs`
- [X] T029 [P] Crear las extensiones de `TempData` (`MostrarExito`, `MostrarError`) y el parcial `Views/Shared/_Toasts.cshtml` (`toast` de daisyUI que se oculta con Alpine) en `src/EventosCostaRica.Web/Infraestructura/ExtensionesTempData.cs`
- [X] T030 Crear `Views/Shared/_Layout.cshtml`:
  - `<html lang="es">`, `app.css`, `alpine.min.js` con `defer`, contenedor responsivo y área de toasts.
  - Selector claro/oscuro con `theme-controller` y la preferencia guardada en `localStorage`.
  - Un hueco `@await Html.PartialAsync("_Menu")`.
  - Agregar `Views/_ViewImports.cshtml` y `_ViewStart.cshtml` en `src/EventosCostaRica.Web/Views/`.

### Infraestructura de pruebas

- [X] T031 [P] Crear `BaseDatosSqliteEnMemoria` (abre `SqliteConnection("DataSource=:memory:")`, la mantiene abierta, crea `AppDbContext` y aplica `Migrate()`) en `tests/EventosCostaRica.IntegrationTests/Infraestructura/BaseDatosSqliteEnMemoria.cs`
- [X] T032 Crear `FabricaAplicacionPruebas : WebApplicationFactory<Program>`:
  - Reemplaza `AppDbContext` por SQLite en memoria compartida.
  - Reemplaza `TimeProvider` por `FakeTimeProvider`.
  - Inyecta configuración en memoria: `AdministradorInicial:*` de prueba y `DatosDemo:Habilitado=false`.
  - Expone un helper `CrearClienteConSesionAsync(correo, contrasena)` que maneja el antiforgery.
  - Archivo: `tests/EventosCostaRica.IntegrationTests/Infraestructura/FabricaAplicacionPruebas.cs`.
- [X] T033 [P] Prueba unitaria de las fábricas de `Respuesta<T>` (códigos y `Errores`) y de `ResultadoPaginado.AjustarPagina` en `tests/EventosCostaRica.UnitTests/Application/RespuestaPruebas.cs`
- [X] T034 [P] Prueba de integración: las migraciones se aplican sobre SQLite en memoria y los roles se crean una sola vez en `tests/EventosCostaRica.IntegrationTests/Persistencia/MigracionesPruebas.cs`

**Checkpoint**: la solución compila sin warnings, `dotnet test` pasa y la app arranca con roles creados.

---

## Phase 3: User Story 6 - Administrador inicial (Priority: P1) 🎯 base del MVP

**Goal**: al instalar existe un administrador activo con credenciales privadas y, opcionalmente, datos demo, sin duplicarse al reiniciar.

**Independent Test**: base nueva → arrancar → iniciar sesión con el admin de user-secrets (quickstart #1-3).

### Tests for User Story 6

- [X] T035 [P] [US6] Prueba de integración `SemillaPruebas`:
  - Con `DatosDemo:Habilitado=false` solo existen los roles y el admin.
  - Al reiniciar (ejecutar el inicializador dos veces) no hay duplicados.
  - Con demo habilitado existen 2 clientes.
  - Sin `AdministradorInicial` y sin admins, el arranque falla con un error claro.
  - Con demo habilitada y sin `DatosDemo:ContrasenaClientes`, el arranque falla con un error claro.
  - El `PasswordHash` guardado nunca es igual a la contraseña en texto plano (SC-005).
  - Archivo: `tests/EventosCostaRica.IntegrationTests/Persistencia/SemillaPruebas.cs`.

### Implementation for User Story 6

- [X] T036 [P] [US6] Crear `OpcionesAdministradorInicial` (`Correo`, `Contrasena`, `Nombre`, `Apellidos`) y `OpcionesDatosDemo` (`Habilitado`, `ContrasenaClientes`) con validación `IValidateOptions` (correo y contraseña del admin obligatorios solo si no existe ningún administrador; `ContrasenaClientes` obligatoria si `Habilitado`) en `src/EventosCostaRica.Infrastructure/Semilla/Opciones.cs`
- [X] T037 [US6] Extender `InicializadorBaseDatos` para crear el administrador inicial (rol Administrador, `Activo=true`, `DebeCambiarContrasena=false`, `FechaRegistro` desde `RelojCostaRica`) si no existe ningún usuario con rol Administrador, y para crear 2 clientes demo (correos `cliente1@eventoscr.test` y `cliente2@eventoscr.test`) solo si `DatosDemo.Habilitado`, de forma idempotente por correo, en `src/EventosCostaRica.Infrastructure/Semilla/InicializadorBaseDatos.cs`
- [X] T038 [P] [US6] Configurar `appsettings.json` (`DatosDemo:Habilitado=false`, `ConnectionStrings:Predeterminada="Data Source=App_Data/eventos.db"`) y `appsettings.Development.json` (`DatosDemo:Habilitado=true`); agregar `UserSecretsId` al `.csproj` de Web; las contraseñas de los clientes demo se toman de `DatosDemo:ContrasenaClientes` (user-secrets) en `src/EventosCostaRica.Web/`
- [X] T039 [US6] Registrar `OpcionesAdministradorInicial` y `OpcionesDatosDemo` con `ValidateOnStart` en `src/EventosCostaRica.Infrastructure/DependencyInjection.cs`

**Checkpoint**: arrancar con user-secrets crea el admin; los reinicios son idempotentes.

---

## Phase 4: User Story 1 - Iniciar y cerrar sesión (Priority: P1) 🎯 MVP

**Goal**: login con correo y contraseña, mensajes genéricos, rechazo de usuarios desactivados, redirección segura y logout.

**Independent Test**: iniciar sesión con el admin inicial, ver el menú de admin y cerrar sesión (quickstart #4, #11).

### Tests for User Story 1

- [X] T040 [P] [US1] Prueba unitaria `ServicioCuentaInicioSesionPruebas`: con `IServicioIdentidad` sustituido, `CredencialesInvalidas` → 401 "Correo o contraseña incorrectos", `Bloqueado` → 403, `Desactivado` → 403 "Tu cuenta está desactivada. Contacta a un administrador", `Exitoso` → 200 con `SesionDto`, campos vacíos → 400, y `CerrarSesionAsync` → 200, en `tests/EventosCostaRica.UnitTests/Application/ServicioCuentaInicioSesionPruebas.cs`
- [X] T041 [P] [US1] Prueba de integración `AutenticacionPruebas`:
  - Login correcto y logout.
  - Login de un usuario desactivado con contraseña correcta muestra el mensaje de desactivado.
  - `returnUrl` externo redirige a `/`.
  - `returnUrl` local se respeta.
  - Un usuario con sesión que abre el login es redirigido a `/`.
  - Archivo: `tests/EventosCostaRica.IntegrationTests/Web/AutenticacionPruebas.cs`.

### Implementation for User Story 1

- [X] T042 [P] [US1] Crear la entidad `Usuario` (`Id` Guid; `Nombre` y `Apellidos` "obligatorio, 1–100 caracteres, sin espacios al inicio o al final, no solo espacios"; `Correo` "obligatorio, formato válido, ≤ 150, se recorta"; `Rol`; `Activo`; `DebeCambiarContrasena`; `FechaRegistro`) y el enum `RolUsuario { Cliente = 1, Administrador = 2 }` en `src/EventosCostaRica.Domain/Usuarios/`
- [X] T043 [P] [US1] Crear `IniciarSesionDto`, `SesionDto` (`UsuarioId`, `NombreCompleto`, `Rol`, `DebeCambiarContrasena`) e `IniciarSesionDtoValidador` (correo y contraseña obligatorios, correo con formato válido) en `src/EventosCostaRica.Application/Cuentas/`
- [X] T044 [P] [US1] Crear `IRepositorioUsuarios` (`ObtenerPorIdAsync`, `ObtenerPorCorreoAsync`, `ExisteCorreoAsync`), `IServicioIdentidad` (`IniciarSesionAsync`, `CerrarSesionAsync`, `RefrescarSesionAsync`) y `ResultadoInicioSesion` (`Exitoso`, `CredencialesInvalidas`, `Bloqueado`, `Desactivado` + `SesionDto`) en `src/EventosCostaRica.Application/Abstracciones/`
- [X] T045 [US1] Implementar `RepositorioUsuarios` con `AsNoTracking` y traducción `ApplicationUser` + rol → `Usuario`, buscando por `NormalizedEmail` del correo recortado, en `src/EventosCostaRica.Infrastructure/Identidad/RepositorioUsuarios.cs`
- [X] T046 [US1] Implementar `ServicioIdentidad.IniciarSesionAsync` con el flujo de research R6:
  1. Buscar el usuario por correo; si no existe → `CredencialesInvalidas`.
  2. Si `Activo == false` → `CheckPasswordAsync` sin sumar intento.
  3. Si está activo → `PasswordSignInAsync(isPersistent: false, lockoutOnFailure: true)`.
  - Implementar también `CerrarSesionAsync` y `RefrescarSesionAsync`.
  - Archivo: `src/EventosCostaRica.Infrastructure/Identidad/ServicioIdentidad.cs`.
- [X] T047 [P] [US1] Crear `FabricaPrincipalUsuario : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<Guid>>` que agrega los claims `nombre_completo` y `debe_cambiar_contrasena` y registrarla en DI, en `src/EventosCostaRica.Infrastructure/Identidad/FabricaPrincipalUsuario.cs`
- [X] T048 [US1] Crear `ValidadorSesion` (evento `OnValidatePrincipal`: ejecuta `SecurityStampValidator.ValidatePrincipalAsync`; si el usuario está inactivo o el principal fue rechazado, cierra la sesión y redirige a `/cuenta/iniciar-sesion?motivo=desactivada|sesion-cerrada`) y conectarlo en la configuración de la cookie, en `src/EventosCostaRica.Infrastructure/Identidad/ValidadorSesion.cs`
- [X] T049 [P] [US1] Crear `PerfilMapeoCuentas` (`Usuario` → `SesionDto`, `NombreCompleto = Nombre + " " + Apellidos`) en `src/EventosCostaRica.Application/Cuentas/PerfilMapeoCuentas.cs`
- [X] T050 [US1] Crear `IServicioCuenta` y `ServicioCuenta` con `IniciarSesionAsync` (valida → `IServicioIdentidad` → traduce a 200/401/403) y `CerrarSesionAsync`, con `///`, en `src/EventosCostaRica.Application/Cuentas/ServicioCuenta.cs`
- [X] T051 [US1] Crear `CuentaController` (las vistas se enlazan a `IniciarSesionDto`; `returnUrl` es parámetro de la acción, research R19):
  - Acciones: `IniciarSesion` GET/POST, `CerrarSesion` POST y `AccesoDenegado` GET.
  - Con sesión iniciada → redirige a `/`.
  - `returnUrl` solo si `Url.IsLocalUrl` → `LocalRedirect`.
  - Si `DebeCambiarContrasena` → redirige a `/cuenta/cambiar-contrasena-obligatoria`.
  - Archivo: `src/EventosCostaRica.Web/Controllers/CuentaController.cs`.
- [X] T052 [P] [US1] Crear las vistas:
  - `Views/Cuenta/IniciarSesion.cshtml`: formulario con `required` y `type=email`, mensaje según `motivo` y enlace a Registrarse que conserva `returnUrl`.
  - `Views/Cuenta/AccesoDenegado.cshtml`: "Acceso denegado".
  - Ruta: `src/EventosCostaRica.Web/Views/Cuenta/`.

**Checkpoint**: login y logout funcionan; usuarios desactivados rechazados; sin open redirect.

---

## Phase 5: User Story 2 - Registrarse como cliente (Priority: P1)

**Goal**: un visitante crea su cuenta de Cliente y queda con sesión iniciada.

**Independent Test**: registrar una cuenta y verificar sesión como Cliente sin opciones de admin (quickstart #6, #7).

### Tests for User Story 2

- [X] T053 [P] [US2] Prueba unitaria de `Usuario.RegistrarCliente` y de `RegistroClienteDtoValidador`:
  - Límites de nombre y apellidos: 0, 1, 100 y 101 caracteres; solo espacios.
  - Correo: más de 150 caracteres.
  - Política de contraseña: 8 caracteres, mayúscula, minúscula y dígito.
  - Confirmación distinta → "Las contraseñas no coinciden".
  - Archivo: `tests/EventosCostaRica.UnitTests/Domain/UsuarioRegistroPruebas.cs`.
- [X] T054 [P] [US2] Prueba unitaria `ServicioCuentaRegistroPruebas`: correo existente (otra capitalización y espacios) → 409 "Ya existe una cuenta con este correo"; éxito → crea con rol Cliente e inicia sesión, en `tests/EventosCostaRica.UnitTests/Application/ServicioCuentaRegistroPruebas.cs`
- [X] T055 [P] [US2] Prueba de integración del registro de punta a punta (sesión iniciada, rol Cliente, `returnUrl` conservado) en `tests/EventosCostaRica.IntegrationTests/Web/RegistroPruebas.cs`

### Implementation for User Story 2

- [X] T056 [US2] Agregar `static Usuario RegistrarCliente(nombre, apellidos, correo, ahora)` a `Usuario` (rol Cliente, activo, sin cambio obligatorio, recorta textos) en `src/EventosCostaRica.Domain/Usuarios/Usuario.cs`
- [X] T057 [P] [US2] Crear `RegistroClienteDto` y `RegistroClienteDtoValidador` en `src/EventosCostaRica.Application/Cuentas/`:
  - Nombre y apellidos: 1–100 caracteres, no solo espacios.
  - Correo: formato válido, ≤150.
  - Contraseña: ≥8 caracteres con mayúscula, minúscula y dígito; mensaje por cada regla.
  - `ConfirmacionContrasena` igual a la contraseña → "Las contraseñas no coinciden".
  - Extraer las reglas de contraseña a `ReglasContrasena` para reutilizarlas en 002.
- [X] T058 [US2] Agregar a `IServicioIdentidad` y a `ServicioIdentidad` `CrearUsuarioAsync(usuario, contrasena)` (crea `ApplicationUser`, asigna el rol y traduce `IdentityResult` a `Resultado`) e `IniciarSesionDirectaAsync(usuarioId)`, en `src/EventosCostaRica.Infrastructure/Identidad/ServicioIdentidad.cs`
- [X] T059 [US2] Implementar `ServicioCuenta.RegistrarClienteAsync`:
  1. Validar → 400.
  2. `ExisteCorreoAsync` → 409.
  3. `Usuario.RegistrarCliente`.
  4. `CrearUsuarioAsync`; si choca por carrera → 409.
  5. `IniciarSesionDirectaAsync` → 200.
  - Archivo: `src/EventosCostaRica.Application/Cuentas/ServicioCuenta.cs`.
- [X] T060 [US2] Agregar las acciones `Registrarse` GET/POST enlazadas a `RegistroClienteDto` (con sesión → `/`; conserva los datos escritos; `returnUrl` como parámetro) en `src/EventosCostaRica.Web/Controllers/CuentaController.cs`
- [X] T061 [P] [US2] Crear `Views/Cuenta/Registrarse.cshtml` con validación HTML5 y lista de reglas de contraseña en `src/EventosCostaRica.Web/Views/Cuenta/Registrarse.cshtml`

**Checkpoint**: registro y login de clientes funcionan de forma independiente.

---

## Phase 6: User Story 3 - Navegación según rol (Priority: P1)

**Goal**: menú con solo las opciones permitidas por rol y submenú Reportes para Administrador; acceso directo a páginas de admin denegado.

**Independent Test**: iniciar sesión con cada rol y comparar el menú; un Cliente que abre `/admin` ve "Acceso denegado" (quickstart #8).

### Tests for User Story 3

- [X] T062 [P] [US3] Prueba de integración `MenuPruebas`: el HTML de `/` como visitante, Cliente y Administrador contiene exactamente las opciones de US3.1-3; un Cliente que abre `/admin` recibe "Acceso denegado"; un visitante que abre `/admin` va al login, en `tests/EventosCostaRica.IntegrationTests/Web/MenuPruebas.cs`

### Implementation for User Story 3

- [X] T063 [US3] Crear `Views/Shared/_Menu.cshtml`, un `navbar` de daisyUI con `drawer` en celular, según `User.IsInRole`:
  - Visitante: Inicio, Iniciar sesión, Registrarse.
  - Cliente: Inicio, Mis boletos, Mi perfil, Cerrar sesión (formulario POST con antiforgery).
  - Administrador: lo del Cliente más el `dropdown` Administración (Usuarios `/admin/usuarios`, Eventos `/admin/eventos`, Categorías `/admin/categorias`) y el `dropdown` Reportes (Ocupación, Ingresos, Ventas por categoría `/reportes/*`).
  - Archivo: `src/EventosCostaRica.Web/Views/Shared/_Menu.cshtml`.
- [X] T064 [P] [US3] Crear `AdministracionController.Index` (`/admin`, `[Authorize(Policy = SoloAdministrador)]`) con una vista de panel que enlaza a los módulos de administración y reportes en `src/EventosCostaRica.Web/Controllers/AdministracionController.cs` y `Views/Administracion/Index.cshtml`
- [X] T065 [P] [US3] Crear un `CarteleraController.Index` temporal en `/` con la vista "Próximamente" (la spec 004 lo reemplaza) en `src/EventosCostaRica.Web/Controllers/CarteleraController.cs`

**Checkpoint**: la navegación por rol y la autorización visible funcionan.

---

## Phase 7: User Story 4 - Protección contra intentos fallidos (Priority: P2)

**Goal**: bloqueo de 15 minutos tras 5 fallos seguidos; el contador se reinicia con un login exitoso.

**Independent Test**: fallar 5 veces y verificar el rechazo del 6.º intento con la contraseña correcta (quickstart #5).

### Tests for User Story 4

- [X] T066 [P] [US4] Prueba de integración `BloqueoPruebas`:
  - 5 fallos → bloqueo con "Cuenta bloqueada temporalmente por intentos fallidos. Intenta de nuevo más tarde".
  - El 6.º intento con la contraseña correcta se rechaza.
  - Con `LockoutEnd` vencido (forzado a una fecha pasada) se puede entrar.
  - 4 fallos + éxito reinician `AccessFailedCount` a 0.
  - Archivo: `tests/EventosCostaRica.IntegrationTests/Web/BloqueoPruebas.cs`.

### Implementation for User Story 4

- [X] T067 [US4] Verificar que `ServicioCuenta` traduce `ResultadoInicioSesion.Bloqueado` a 403 con el mensaje exacto de US4.1 y que `IniciarSesion.cshtml` lo muestra como alerta (`alert-warning`) en `src/EventosCostaRica.Application/Cuentas/ServicioCuenta.cs` y `src/EventosCostaRica.Web/Views/Cuenta/IniciarSesion.cshtml`

**Checkpoint**: SC-004 se cumple.

---

## Phase 8: User Story 5 - Mi perfil (Priority: P2)

**Goal**: ver y editar nombre y apellidos y cambiar la contraseña (las otras sesiones se cierran). Incluye el cambio obligatorio de contraseña al iniciar sesión (US1.5, FR-018), que reutiliza la misma lógica.

**Independent Test**: cambiar nombre y contraseña, cerrar sesión y entrar con la nueva; una segunda sesión abierta cae (quickstart #9, #12).

### Tests for User Story 5

- [X] T068 [P] [US5] Prueba unitaria de `Usuario.ActualizarPerfil` (límites y espacios) y `MarcarContrasenaCambiada` en `tests/EventosCostaRica.UnitTests/Domain/UsuarioPerfilPruebas.cs`
- [X] T069 [P] [US5] Prueba unitaria `ServicioPerfilPruebas`:
  - Perfil inexistente → 404.
  - Actualización válida → 200 "Perfil actualizado".
  - Contraseña actual incorrecta → 400 "La contraseña actual no es correcta".
  - En el cambio obligatorio, nueva igual a la actual → 400.
  - Archivo: `tests/EventosCostaRica.UnitTests/Application/ServicioPerfilPruebas.cs`.
- [X] T070 [P] [US5] Prueba de integración `SesionesPruebas`:
  - Dos clientes HTTP con la misma cuenta; uno cambia la contraseña → la siguiente petición del otro redirige al login y el actual sigue dentro.
  - Usuario con `DebeCambiarContrasena=true` → toda ruta salvo cambio, logout y error redirige a `/cuenta/cambiar-contrasena-obligatoria`.
  - Archivo: `tests/EventosCostaRica.IntegrationTests/Web/SesionesPruebas.cs`.

### Implementation for User Story 5

- [X] T071 [P] [US5] Agregar `Resultado ActualizarPerfil(nombre, apellidos)` y `void MarcarContrasenaCambiada()` a `Usuario` en `src/EventosCostaRica.Domain/Usuarios/Usuario.cs`
- [X] T072 [P] [US5] Crear `PerfilDto`, `ActualizarPerfilDto`, `CambiarContrasenaDto` (`ContrasenaActual`, `NuevaContrasena`, `ConfirmacionContrasena`) y sus validadores (reutilizan `ReglasContrasena`) en `src/EventosCostaRica.Application/Cuentas/`
- [X] T073 [US5] Agregar a `ServicioIdentidad` `ActualizarDatosAsync(usuario)` (sincroniza los datos con `ApplicationUser`) y `CambiarContrasenaAsync(id, actual, nueva)` (`ChangePasswordAsync` + `RefreshSignInAsync` de la sesión actual; el stamp nuevo invalida las otras sesiones) en `src/EventosCostaRica.Infrastructure/Identidad/ServicioIdentidad.cs`
- [X] T074 [US5] Crear `IServicioPerfil` y `ServicioPerfil` (`ObtenerPerfilAsync`, `ActualizarPerfilAsync`, `CambiarContrasenaAsync`) y agregar `ServicioCuenta.CambiarContrasenaObligatoriaAsync` (exige una nueva distinta de la actual y llama a `usuario.MarcarContrasenaCambiada()` + `ActualizarDatosAsync` + `RefrescarSesionAsync`) en `src/EventosCostaRica.Application/Cuentas/`
- [X] T075 [US5] Crear `PerfilController` (`/perfil` GET y POST con `ActualizarPerfilDto`, `/perfil/contrasena` POST con `CambiarContrasenaDto`, política `UsuarioAutenticado`) y `PerfilViewModel` (pantalla compuesta: `PerfilDto` + `CambiarContrasenaDto`) en `src/EventosCostaRica.Web/Controllers/PerfilController.cs`
- [X] T076 [P] [US5] Crear `Views/Perfil/Index.cshtml` (datos con correo y rol de solo lectura, y formulario de contraseña) en `src/EventosCostaRica.Web/Views/Perfil/Index.cshtml`
- [X] T077 [US5] Crear `FiltroCambioContrasenaObligatorio` (filtro global: si el claim `debe_cambiar_contrasena` es "true", redirige salvo en `CambiarContrasenaObligatoria`, `CerrarSesion` y `Error`) y registrarlo en `Program.cs`, en `src/EventosCostaRica.Web/Filtros/FiltroCambioContrasenaObligatorio.cs`
- [X] T078 [US5] Agregar las acciones `CambiarContrasenaObligatoria` GET/POST (enlazadas a `CambiarContrasenaDto`) a `CuentaController` y la vista `Views/Cuenta/CambiarContrasenaObligatoria.cshtml` en `src/EventosCostaRica.Web/`

**Checkpoint**: las 6 historias de 001 funcionan y se prueban de forma independiente.

---

## Phase 9: Polish & Cross-Cutting Concerns

- [X] T079 [P] Actualizar `README.md` sección 3: arquitectura con los proyectos creados, paquetes NuGet con versión, y principios SOLID y patrones usados (Repository, Unit of Work, Result/`Respuesta<T>`, DI, Options, Strategy en validadores)
- [X] T080 [P] Revisar `docs/diagramas/er.md` y `clases-dominio.md` contra la migración `Inicial` y el código real; corregir diferencias
- [X] T081 Ejecutar `dotnet build` (sin warnings) y `dotnet test`; corregir los comentarios `///` faltantes que reporte `GenerateDocumentationFile`
- [X] T082 Validar manualmente los 12 escenarios de `specs/001-acceso-usuarios/quickstart.md` en celular (360 px) y escritorio, en modo claro y oscuro
- [X] T083 [P] Revisión de seguridad: antiforgery en todos los POST, cookie `Secure`/`HttpOnly`, ningún secreto en `appsettings*.json` y mensajes genéricos de login

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: sin dependencias.
- **Foundational (Phase 2)**: depende de Setup y BLOQUEA todas las historias de esta y de las demás features (002-007).
- **US6 (Phase 3)**: depende de Foundational; habilita las pruebas manuales de las demás.
- **US1 (Phase 4)**: depende de Foundational (y de US6 para la prueba manual).
- **US2 (Phase 5)**: depende de US1 (comparte `ServicioCuenta`, `CuentaController` y `Usuario`).
- **US3 (Phase 6)**: depende de US1 (necesita sesión).
- **US4 (Phase 7)**: depende de US1.
- **US5 (Phase 8)**: depende de US1.
- **Polish (Phase 9)**: al final.

### Within Each User Story

- Pruebas primero (deben fallar), luego Domain, Application, Infrastructure y Web.

### Parallel Opportunities

- Setup: T004–T008 y T010 en paralelo.
- Foundational: T011–T016, T018, T021, T026, T027, T029, T031, T033 y T034 en paralelo.
- Tras US1: US3, US4 y US5 pueden avanzar en paralelo; US2 también, coordinando cambios en `CuentaController`.

---

## Parallel Example: User Story 1

```text
Task: "T040 Prueba unitaria ServicioCuentaInicioSesionPruebas"
Task: "T041 Prueba de integración AutenticacionPruebas"
Task: "T042 Entidad Usuario y RolUsuario"
Task: "T043 IniciarSesionDto, SesionDto y validador"
Task: "T044 IRepositorioUsuarios, IServicioIdentidad y ResultadoInicioSesion"
```

---

## Implementation Strategy

### MVP First

1. Phase 1 + Phase 2 (base de toda la solución).
2. Phase 3 (US6) + Phase 4 (US1): admin inicial que inicia y cierra sesión.
3. **STOP and VALIDATE**: quickstart #1-4 y #11.

### Incremental Delivery

US2 (registro) → US3 (menú) → US4 (bloqueo) → US5 (perfil y cambio obligatorio). Cada una se
valida con sus escenarios del quickstart antes de seguir.

### Parallel Team Strategy

Todo el equipo cierra juntos Setup y Foundational. Después, una persona sigue con US1 y US2 y
otra con US3, US4 y US5. En paralelo pueden arrancar las features 002 y 003, que solo dependen
de la fase Foundational y de US1.

---

## Notes

- Commits en español con Conventional Commits, uno por tarea o grupo lógico.
- Cada PR debe compilar sin warnings, pasar las pruebas y mantener los diagramas al día (constitución).
