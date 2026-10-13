# Research: Acceso de Usuarios (base técnica del sistema)

**Feature**: `001-acceso-usuarios` | **Fecha**: 2026-10-07

Este documento resuelve las decisiones técnicas de la spec 001 y además fija la **base común**
que reutilizan las specs 002 a 007 (solución, versiones, identidad, contrato de respuesta, UI y
pruebas). Las specs siguientes solo documentan sus decisiones propias y remiten aquí.

---

## R1. Versiones de plataforma y paquetes

Consultadas en NuGet y npm el 2026-10-07; se usan las últimas estables con al menos dos semanas
de publicación.

| Componente | Versión | Uso |
|---|---|---|
| .NET SDK | 10.0.400 (`global.json`, `rollForward: latestFeature`) | Plataforma |
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.12 | Proveedor SQLite |
| Microsoft.EntityFrameworkCore.Design / .Tools | 10.0.12 | Migraciones |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.12 | Identity + EF |
| AutoMapper | 16.2.0 | Mapeo entidad ↔ DTO (requiere clave de licencia) |
| FluentValidation + .DependencyInjectionExtensions | 12.1.1 | Validación de DTOs |
| xunit.v3 | 4.0.1 | Pruebas |
| xunit.runner.visualstudio | 4.0.0 | Runner de pruebas |
| Microsoft.NET.Test.Sdk | 18.10.1 | Host de pruebas |
| NSubstitute (+ NSubstitute.Analyzers.CSharp 1.0.17) | 6.2.0 | Dobles de prueba |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.12 | Pruebas de integración web |
| coverlet.collector | 10.1.0 | Cobertura |
| Microsoft.Extensions.TimeProvider.Testing | 10.10.0 | `FakeTimeProvider` en pruebas |
| Tailwind CSS (CLI standalone) | 4.3.3 | Estilos, sin Node |
| daisyUI (archivos `.mjs` para standalone) | 5.7.47 | Componentes UI |
| Alpine.js | 3.17.4 | Interactividad ligera |

- **Decisión**: gestión central de versiones con `Directory.Packages.props`.
- **Nota de implementación (2026-10-07)**: .NET 10 SDK ya no admite VSTest con xunit.v3; se
  activó Microsoft Testing Platform en `global.json` (`"test": { "runner": "Microsoft.Testing.Platform" }`)
  y se retiraron `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` y `coverlet.collector`,
  que solo aplican a VSTest.
- **Razón**: una sola fuente de verdad para 6 proyectos; facilita el README de entrega.
- **Alternativas**: versiones por `.csproj` (se desalinean); xUnit v2 2.9.3 (en mantenimiento,
  v3 es la línea activa y soporta .NET 10).

## R2. Estructura de la solución y calidad de compilación

- **Decisión**: `EventosCostaRica.slnx` con `src/` (Domain, Application, Infrastructure, Web) y
  `tests/` (UnitTests, IntegrationTests). `Directory.Build.props` en la raíz con
  `TargetFramework=net10.0`, `Nullable=enable`, `ImplicitUsings=enable`,
  `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended`,
  `EnforceCodeStyleInBuild=true` y `GenerateDocumentationFile=true` (exige `///` en API pública,
  principio V). `.editorconfig` con las convenciones del principio IV.
- **Razón**: aplica de una vez los gates del principio IV a todos los proyectos.
- **Alternativas**: `.sln` clásico (válido, pero `.slnx` es el formato por defecto de .NET 10 y
  genera menos conflictos de merge).

## R3. Usuario en Domain vs. `ApplicationUser` en Infrastructure

- **Decisión**: Domain tiene la entidad `Usuario` (nombre, apellidos, correo, rol, activo,
  debe cambiar contraseña, fecha de registro) con sus reglas como métodos que devuelven
  `Resultado` (sin excepciones). Infrastructure tiene `ApplicationUser : IdentityUser<Guid>` con
  esos mismos campos extra; `RepositorioUsuarios` y `ServicioIdentidad` traducen entre ambos.
  Domain no referencia Identity.
- **Razón**: cumple el principio I (Domain sin dependencias) y el II (reglas en entidades de
  Domain), y deja a Identity el hash, el lockout y el security stamp.
- **Alternativas**: usar `ApplicationUser` en Application (viola DIP); poner las reglas en un
  servicio de Application (viola "reglas en Domain").

## R4. Cookie de autenticación y expiración (FR-016)

- **Decisión**: `ConfigureApplicationCookie` con `ExpireTimeSpan = 30 min`,
  `SlidingExpiration = true`, `HttpOnly`, `SecurePolicy = Always`, `SameSite = Lax`,
  `LoginPath = /cuenta/iniciar-sesion`, `AccessDeniedPath = /cuenta/acceso-denegado`. Todo
  inicio de sesión usa `isPersistent: false` (cookie de sesión: muere al cerrar el navegador;
  no existe "Recordarme").
- **Nota de implementación**: en el entorno Development la cookie usa `SameAsRequest` para
  poder probar con el perfil local `http` sin confiar el certificado de desarrollo; en
  cualquier otro entorno es `Always`.
- **Razón**: implementa literalmente las aclaraciones de la spec.
- **Alternativas**: sesión persistente con "Recordarme" (descartada en clarificación).

## R5. Invalidación de sesiones "en la siguiente acción" (FR-004, FR-013, 002 FR-011/FR-013)

- **Decisión**: `SecurityStampValidatorOptions.ValidationInterval = TimeSpan.Zero` más un
  `OnValidatePrincipal` propio (`ValidadorSesion`) que, tras validar el stamp, rechaza la
  sesión si el usuario está inactivo y la redirige al login con el aviso de cuenta desactivada.
  - Cambiar contraseña: `UserManager.ChangePasswordAsync` actualiza el stamp → las otras
    sesiones caen; la actual se renueva con `SignInManager.RefreshSignInAsync`.
  - Restablecer (002) y desactivar (002): actualizan el stamp → todas las sesiones caen.
  - Cambio de rol (002): no toca el stamp; con intervalo 0 el principal se reconstruye en cada
    petición y el nuevo rol aplica en la siguiente acción.
- **Razón**: mecanismo nativo de Identity; una consulta por petición es aceptable para la escala
  del proyecto (~100 usuarios simultáneos como máximo).
- **Alternativas**: lista de sesiones en BD (más código); intervalo de 30 min por defecto (no
  cumple "siguiente acción").

## R6. Bloqueo por intentos fallidos y desactivación (FR-004, FR-005)

- **Decisión**: `Lockout.MaxFailedAccessAttempts = 5`, `DefaultLockoutTimeSpan = 15 min`,
  `AllowedForNewUsers = true`. Desactivar = `Activo = false` + `LockoutEnd = DateTimeOffset.MaxValue`
  (constitución III). Flujo de login en `ServicioCuenta`:
  1. Buscar por correo normalizado; si no existe → mensaje genérico (401).
  2. Si `Activo == false` → `CheckPasswordAsync` (no suma intentos); si es correcta → "Tu cuenta
     está desactivada…" (403); si no → mensaje genérico.
  3. `PasswordSignInAsync(..., isPersistent: false, lockoutOnFailure: true)`: `IsLockedOut` →
     "Cuenta bloqueada temporalmente…" (403); fallo → genérico (401); éxito → contador a 0.
- **Razón**: distingue desactivado de bloqueado sin revelar si un correo existe a quien no sabe
  la contraseña.
- **Alternativas**: solo `Activo` sin lockout (la constitución pide ambos).

## R7. Política de contraseñas y mensajes en español (FR-008)

- **Decisión**: `RequiredLength = 8`, `RequireDigit`, `RequireLowercase`, `RequireUppercase`,
  `RequireNonAlphanumeric = false`; `User.RequireUniqueEmail = true`. `DescriptorErroresIdentidad`
  (hereda `IdentityErrorDescriber`) traduce los errores. La misma política se valida antes en
  FluentValidation para mostrar todas las reglas incumplidas juntas.
- **Razón**: coherencia entre servidor e interfaz; mensajes en español (FR-017).

## R8. Cambio obligatorio de contraseña (FR-018, spec 002 FR-014)

- **Decisión**: claim `debe_cambiar_contrasena` emitido por `FabricaPrincipalUsuario`
  (`UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<Guid>>`) y un filtro global MVC
  `FiltroCambioContrasenaObligatorio` que redirige a `/cuenta/cambiar-contrasena-obligatoria`
  salvo en esa acción, en cerrar sesión y en recursos estáticos. Al completar el cambio se pone la
  marca en `false` y se hace `RefreshSignInAsync`.
- **Razón**: el principal se reconstruye en cada petición (R5), así que la marca siempre está
  al día; un filtro centraliza la regla en lugar de repetirla por controlador.
- **Alternativas**: verificar en cada acción (duplicación); middleware (no conoce rutas MVC con
  la misma claridad).

## R9. Roles y autorización (FR-010, FR-011)

- **Decisión**: roles `Administrador` y `Cliente` como constantes en `Application/Comun/Roles`.
  Políticas `SoloAdministrador` y `UsuarioAutenticado`; `[Authorize(Policy = ...)]` por
  controlador o acción. Filtro global `AutoValidateAntiforgeryTokenAttribute`. Menú en el
  parcial `_Menu` según `User.IsInRole`.
- **Razón**: autorización declarativa y visible; antiforgery en todo POST (constitución).

## R10. Hora de Costa Rica (constitución III)

- **Decisión**: se registra `TimeProvider.System`. `RelojCostaRica` (Application) expone
  `AhoraCostaRica()` convirtiendo `GetUtcNow()` con `TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica")`
  (IANA, soportado en Windows por ICU). Las fechas de negocio se guardan como `DateTime` local
  de Costa Rica (UTC−6 fijo, sin horario de verano). En pruebas se usa `FakeTimeProvider`.
- **Razón**: SQLite en EF Core no traduce comparaciones ni ordenamiento de `DateTimeOffset`;
  con `DateTime` local las consultas "próximos/finalizados" se traducen a SQL.
- **Alternativas**: `DateTimeOffset` (evaluación en cliente), UTC + conversión en cada vista
  (más código para una sola zona horaria).

## R11. Contrato `Respuesta<T>` y manejo de errores (principio II)

- **Decisión**: `Respuesta<T>` inmutable (`EsCorrecto`, `Mensaje`, `Codigo`, `Dato`,
  `Errores: IReadOnlyDictionary<string, string[]>`) con fábricas `Exito`, `Validacion`,
  `NoAutorizado`, `Prohibido`, `NoEncontrado`, `Conflicto` y `Error`. Las operaciones sin dato
  devuelven `Respuesta<bool>`. `ControladorBase` (Web) traduce: 400 → `ModelState`, 404 → vista
  `NoEncontrado`, 403 → `Forbid`/vista, 409 → mensaje y recarga, 200 → `TempData` (toast).
  `ManejadorExcepcionesGlobal : IExceptionHandler` registra con `ILogger` y muestra `/error`
  sin detalles. `UseStatusCodePagesWithReExecute("/error/{0}")`.
- **Razón**: contrato uniforme y testeable; las excepciones quedan para fallos inesperados.

## R12. Validación (principio II)

- **Decisión**: validadores FluentValidation en Application, inyectados como `IValidator<T>` y
  ejecutados explícitamente al inicio de cada servicio; los errores se devuelven como
  `Respuesta.Validacion(errores)`. Las vistas agregan atributos HTML5 (`required`, `maxlength`,
  `type=email`) para respuesta inmediata.
- **Razón**: la validación vive en Application y no depende de MVC
  (`FluentValidation.AspNetCore` está obsoleto).

## R13. Semilla y datos de demostración (FR-014)

- **Decisión**: `InicializadorBaseDatos` se ejecuta al arrancar: aplica migraciones
  (`MigrateAsync`) y crea, si no existen, los roles y el administrador inicial a partir de
  `Opciones AdministradorInicial` (`Correo`, `Contrasena`, `Nombre`, `Apellidos`), leídas de
  user-secrets o de variables de entorno, nunca de `appsettings`. Con la demo habilitada, la
  contraseña común de los clientes demo sale de `DatosDemo:ContrasenaClientes` (también en
  user-secrets) y se valida al arrancar (`ValidateOnStart`): si falta, la aplicación no inicia
  y el log indica la clave que falta. Si faltan y no existe ningún
  administrador, se registra un error claro y la aplicación no arranca (`ValidateOnStart`).
  `Opciones DatosDemo.Habilitado`: `true` en `appsettings.Development.json` y `false` en
  `appsettings.json`. La semilla demo es idempotente (marca por correo o nombre) y crece por
  spec: 001 crea 2 clientes, 003 categorías y eventos en todos los estados (con fechas relativas
  a `RelojCostaRica`) y 005 compras de ejemplo, usando siempre los métodos de Domain.
- **Razón**: secretos fuera de Git; la demo se puede activar para la exposición sin afectar
  otras instalaciones.

## R14. Base de datos

- **Decisión**: SQLite con `Data Source=App_Data/eventos.db` (ruta relativa al `ContentRoot`,
  carpeta ignorada por Git). Migraciones en `Infrastructure/Persistencia/Migraciones`.
  `AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`.
- **Razón**: constitución (Code-First, cadena relativa).

## R15. UI: Tailwind v4 standalone + daisyUI 5 + Alpine.js

- **Decisión**: `scripts/tailwind.ps1` descarga `tailwindcss-windows-x64.exe` v4.3.3 y
  `daisyui.mjs`/`daisyui-theme.mjs` v5.7.47 a `tools/` (ignorada por Git). Entrada
  `src/EventosCostaRica.Web/Styles/app.css` (`@import "tailwindcss"; @plugin "../../../tools/daisyui.mjs"`,
  temas `light --default` y `dark --prefersdark`); salida `wwwroot/css/app.css`. Un target de
  MSBuild en Web ejecuta el CLI antes de compilar si el ejecutable existe; `--watch` en
  desarrollo. Alpine.js 3.17.4 copiado en `wwwroot/lib/alpinejs/` (funciona sin internet en la
  exposición). Selector claro/oscuro con `theme-controller` y preferencia en `localStorage`.
- **Razón**: la constitución exige Tailwind sin Node; recursos locales y reproducibles.
- **Alternativas**: CDN (depende de internet), npm (prohibido por la constitución).

## R16. Redirección segura tras login (FR-015)

- **Decisión**: `returnUrl` solo se usa si `Url.IsLocalUrl(returnUrl)`; si no, se va a
  `/`. Se usa `LocalRedirect`.
- **Razón**: evita open redirect (caso borde de la spec).

## R17. Estrategia de pruebas (principio IV)

- **Decisión**:
  - UnitTests: reglas de `Usuario` y servicios de Application con NSubstitute (repositorios,
    `IServicioIdentidad`, `FakeTimeProvider`), caminos de éxito y de error de `Respuesta<T>`.
  - IntegrationTests: SQLite en memoria (`DataSource=:memory:` con conexión abierta durante la
    prueba) para migraciones e índices; `WebApplicationFactory<Program>` para el login, lockout,
    expulsión de sesión y cambio obligatorio.
- **Razón**: la unitaria valida lógica aislada; la de integración, garantías de BD e Identity.

## R18. Licencia de AutoMapper

- **Decisión**: el equipo solicita la licencia Community (gratuita) en automapper.io. La clave
  se guarda en user-secrets (`AutoMapper:LicenseKey`) o en la variable de entorno
  `AUTOMAPPER_LICENSE_KEY`. Sin clave, AutoMapper solo registra una advertencia en el log y no
  cambia su funcionamiento.
- **Razón**: la constitución exige AutoMapper "con licencia configurada"; la clave no se
  versiona.

## R19. Vistas con DTOs y proyecciones con AutoMapper (constitución I)

- **Decisión**:
  - Las vistas de formularios simples se enlazan directamente a los DTOs de Application
    (`IniciarSesionDto`, `RegistroClienteDto`, `CambiarContrasenaDto`, `CrearUsuarioDto`…).
    Los datos de ruta como `returnUrl` viajan como parámetros de la acción. Los ViewModels
    existen solo en pantallas compuestas, que combinan varios DTOs o agregan listas de
    opciones: `PerfilViewModel` (perfil + cambio de contraseña), `ListadoUsuariosViewModel`,
    `RestablecerContrasenaViewModel` (usuario + formulario), `EventoFormularioViewModel` y
    `ListadoEventosAdminViewModel`.
  - Todo mapeo entidad → DTO de lectura usa perfiles de AutoMapper con
    `ProjectTo<TDto>(mapper.ConfigurationProvider, parametros)`, que se traduce a SQL. Los
    valores dependientes del momento (por ejemplo `ahora`) se pasan como parámetros de
    proyección.
  - Los conteos y sumas que no son atributos de la entidad (vendidos, ingresos) se obtienen
    con una consulta agregada aparte (`GROUP BY`) para los ids de la página y se combinan con
    los DTOs proyectados. Los reportes de 007, que solo devuelven filas agregadas, proyectan con
    LINQ y lo justifican en su Complexity Tracking.
- **Razón**: cumple el principio I (vistas con DTOs; mapeo con perfiles AutoMapper) sin perder
  rendimiento: `ProjectTo` genera el mismo SQL que un `Select` manual.
- **Alternativas**: un ViewModel por formulario (duplica los DTOs y la constitución lo
  restringe); `Select` manual (la constitución exige perfiles de AutoMapper).
