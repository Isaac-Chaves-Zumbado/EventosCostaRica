# Implementation Plan: Acceso de Usuarios

**Branch**: `001-acceso-usuarios` | **Date**: 2026-10-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-acceso-usuarios/spec.md`

## Summary

Login y logout con correo y contraseña, registro público de Clientes, bloqueo 5/15, sesión de
30 min deslizantes sin "Recordarme", cambio obligatorio de contraseña, Mi perfil, menú por rol y
administrador inicial con datos demo configurables. Como es la primera feature, **también crea la
base técnica de toda la solución**: los 6 proyectos de Clean Architecture, `Respuesta<T>`, el
repositorio genérico con unidad de trabajo, Identity con cookie, el manejo global de errores,
`RelojCostaRica`, la semilla, el layout con Tailwind, daisyUI y Alpine, y los proyectos de
pruebas. Las decisiones están en [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (SDK 10.0.400)

**Primary Dependencies**: ASP.NET Core MVC (Razor), ASP.NET Core Identity, EF Core 10.0.12,
AutoMapper 16.2.0, FluentValidation 12.1.1, Tailwind CSS 4.3.3 (standalone), daisyUI 5.7.47 y
Alpine.js 3.17.4 (research R1)

**Storage**: SQLite (`App_Data/eventos.db`, ruta relativa), EF Core Code-First con migraciones

**Testing**: xUnit v3 4.0.1, NSubstitute 6.2.0, Microsoft.AspNetCore.Mvc.Testing y SQLite en
memoria

**Target Platform**: aplicación web servida por Kestrel (Windows o Linux) y navegadores
modernos de celular y escritorio

**Project Type**: aplicación web MVC monolítica con Clean Architecture

**Performance Goals**: login en menos de 15 s de punta a punta (SC-002); validación del
security stamp por petición en menos de 50 ms con SQLite local

**Constraints**: sin envío de correos; secretos fuera de Git; sin Node; interfaz en español con
modo claro y oscuro

**Scale/Scope**: decenas de usuarios simultáneos, cientos de cuentas; 7 features y unas 25
pantallas en total

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio / sección | Cumplimiento en esta feature | Estado |
|---|---|---|
| I. Clean Architecture | 6 proyectos; Domain sin dependencias; `IServicioIdentidad`, `IRepositorioUsuarios`, `IRepositorio<T>` e `IUnidadDeTrabajo` en Application; `ApplicationUser` en Infrastructure; controladores delgados con `ControladorBase` | ✅ |
| I. Abstracciones externas | `TimeProvider` + `RelojCostaRica`; identidad detrás de `IServicioIdentidad` | ✅ |
| I. AutoMapper y DTOs | Perfil `PerfilMapeoCuentas` (`Usuario` → `PerfilDto` y `SesionDto`); formularios simples enlazados a DTOs y ViewModel solo en Mi perfil (compuesto); decisión transversal de vistas y `ProjectTo` en research R19 | ✅ |
| II. `Respuesta<T>` | Todos los servicios la devuelven; códigos 200/400/401/403/404/409/500 | ✅ |
| II. Errores | `IExceptionHandler` global con `ILogger`; las reglas devuelven `Resultado` | ✅ |
| II. Validación | FluentValidation en Application; reglas de perfil en `Usuario` | ✅ |
| III. Integridad | Correo único (índice `NormalizedEmail`); usuarios desactivados, no borrados; semilla idempotente; hora desde `TimeProvider` | ✅ |
| IV. Calidad | `Directory.Build.props` (Nullable, TreatWarningsAsErrors, analizadores), `.editorconfig`, async con `CancellationToken`, lecturas `AsNoTracking` | ✅ |
| IV. Pruebas | Unitarias (Domain y servicios) e integración (migraciones, semilla, lockout, sesiones) | ✅ |
| V. Documentación | `///` obligatorio (`GenerateDocumentationFile`); diagramas de secuencia abajo; C4, ER y clases en `docs/diagramas/` | ✅ |
| Seguridad | Identity con cookie HttpOnly/Secure; antiforgery global; políticas por rol; registro solo de Clientes; mitigación de open redirect | ✅ |

**Re-check post-diseño**: sin violaciones. La entidad `Usuario` de Domain se persiste a través
de Identity y no de `IRepositorio<T>`; la desviación queda justificada en Complexity Tracking.

## Diagramas de secuencia

### Iniciar sesión (US1, US4, FR-018)

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario
    participant C as CuentaController
    participant S as ServicioCuenta
    participant V as IValidator<IniciarSesionDto>
    participant I as IServicioIdentidad
    participant DB as SQLite (Identity)
    U->>C: POST /cuenta/iniciar-sesion
    C->>S: IniciarSesionAsync(dto)
    S->>V: ValidateAsync(dto)
    alt campos vacíos o inválidos
        V-->>S: errores
        S-->>C: Respuesta 400
        C-->>U: formulario con errores
    end
    S->>I: IniciarSesionAsync(correo, contraseña)
    I->>DB: buscar por NormalizedEmail
    alt no existe
        I-->>S: CredencialesInvalidas
        S-->>C: 401 "Correo o contraseña incorrectos"
    else desactivado (Activo = 0)
        I->>DB: CheckPassword (sin sumar intento)
        I-->>S: Desactivado o CredencialesInvalidas
        S-->>C: 403 "Tu cuenta está desactivada…" o 401
    else activo
        I->>DB: PasswordSignIn(lockoutOnFailure: true)
        alt bloqueado o 5.º fallo
            I-->>S: Bloqueado
            S-->>C: 403 "Cuenta bloqueada temporalmente…"
        else contraseña incorrecta
            I-->>S: CredencialesInvalidas
            S-->>C: 401
        else correcto
            I->>DB: reinicia AccessFailedCount
            I-->>S: Exitoso(SesionDto) y cookie de sesión
            S-->>C: Respuesta 200
            alt DebeCambiarContrasena
                C-->>U: redirige a /cuenta/cambiar-contrasena-obligatoria
            else returnUrl local
                C-->>U: LocalRedirect(returnUrl)
            else
                C-->>U: redirige a /
            end
        end
    end
```

### Registro de cliente (US2)

```mermaid
sequenceDiagram
    autonumber
    actor V as Visitante
    participant C as CuentaController
    participant S as ServicioCuenta
    participant R as IRepositorioUsuarios
    participant I as IServicioIdentidad
    participant DB as SQLite
    V->>C: POST /cuenta/registrarse
    C->>S: RegistrarClienteAsync(dto)
    S->>S: validar (FluentValidation: campos, política, confirmación)
    alt inválido
        S-->>C: 400 con errores por campo
    end
    S->>R: ExisteCorreoAsync(correo normalizado)
    R->>DB: SELECT NormalizedEmail
    alt ya existe
        S-->>C: 409 "Ya existe una cuenta con este correo"
    end
    S->>S: Usuario.RegistrarCliente(..., reloj.AhoraCostaRica())
    S->>I: CrearUsuarioAsync(usuario, contraseña) con rol Cliente
    I->>DB: INSERT AspNetUsers y AspNetUserRoles
    alt índice único violado (carrera)
        I-->>S: Resultado.Error
        S-->>C: 409
    end
    S->>I: IniciarSesionDirectaAsync(id)
    S-->>C: 200 SesionDto
    C-->>V: redirige a / con sesión iniciada
```

### Cambiar contraseña en Mi perfil (US5, aclaración de sesiones)

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuario
    participant C as PerfilController
    participant S as ServicioPerfil
    participant I as IServicioIdentidad
    participant DB as SQLite
    U->>C: POST /perfil/contrasena
    C->>S: CambiarContrasenaAsync(usuarioId, dto)
    S->>S: validar política y confirmación
    alt inválido
        S-->>C: 400
    end
    S->>I: CambiarContrasenaAsync(id, actual, nueva)
    I->>DB: verificar hash actual
    alt actual incorrecta
        I-->>S: Resultado.Error
        S-->>C: 400 "La contraseña actual no es correcta"
    else correcta
        I->>DB: nuevo hash y nuevo SecurityStamp
        I->>I: RefreshSignIn (solo la sesión actual)
        S-->>C: 200 "Contraseña actualizada"
    end
    Note over DB: Otras sesiones: en su siguiente petición<br/>el stamp no coincide y se cierran (research R5)
```

## Project Structure

### Documentation (this feature)

```text
specs/001-acceso-usuarios/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── rutas.md
│   └── servicios.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

Estructura de **toda la solución**. Esta feature crea la base y las carpetas de `Cuentas`; las
specs 002 a 007 agregan sus carpetas al lado.

```text
EventosCostaRica.slnx
global.json
Directory.Build.props
Directory.Packages.props
.editorconfig
scripts/
└── tailwind.ps1
src/
├── EventosCostaRica.Domain/
│   ├── Comun/              # Entidad<TId>, Resultado
│   └── Usuarios/           # Usuario, RolUsuario
├── EventosCostaRica.Application/
│   ├── Comun/              # Respuesta<T>, ResultadoPaginado<T>, RelojCostaRica, Roles
│   ├── Abstracciones/      # IRepositorio<T>, IUnidadDeTrabajo, ITransaccion, IRepositorioUsuarios, IServicioIdentidad
│   ├── Cuentas/            # Dtos/, Validadores/, ServicioCuenta, ServicioPerfil, PerfilMapeoCuentas
│   └── DependencyInjection.cs
├── EventosCostaRica.Infrastructure/
│   ├── Persistencia/       # AppDbContext, Configuraciones/, Migraciones/, Repositorio<T>, UnidadDeTrabajo
│   ├── Identidad/          # ApplicationUser, ServicioIdentidad, RepositorioUsuarios, FabricaPrincipalUsuario, DescriptorErroresIdentidad, ValidadorSesion
│   ├── Semilla/            # InicializadorBaseDatos, OpcionesAdministradorInicial, OpcionesDatosDemo
│   └── DependencyInjection.cs
└── EventosCostaRica.Web/
    ├── Controllers/        # CuentaController, PerfilController, ErrorController, ControladorBase
    ├── Filtros/            # FiltroCambioContrasenaObligatorio
    ├── Infraestructura/    # ManejadorExcepcionesGlobal, extensiones de TempData (toasts)
    ├── Models/             # ViewModels de Cuenta y Perfil
    ├── Views/              # Shared/_Layout, _Menu, _Toasts; Cuenta/; Perfil/; Error/
    ├── Styles/app.css      # entrada de Tailwind
    ├── wwwroot/            # css/ (generado), lib/alpinejs/, img/
    ├── App_Data/           # eventos.db (ignorado por Git)
    └── Program.cs
tests/
├── EventosCostaRica.UnitTests/
│   ├── Domain/
│   └── Application/
└── EventosCostaRica.IntegrationTests/
    ├── Infraestructura/    # FabricaAplicacionPruebas, BaseDatosSqliteEnMemoria
    ├── Persistencia/
    └── Web/
```

**Structure Decision**: Clean Architecture en 4 proyectos de código y 2 de pruebas, como exige
la constitución (principio I). Los módulos se organizan por funcionalidad dentro de cada capa
(`Cuentas`, `Usuarios`, `Eventos`, `Compras`, `Reportes`).

## Complexity Tracking

| Desviación | Por qué se necesita | Alternativa más simple descartada porque |
|---|---|---|
| `IRepositorioUsuarios` no hereda de `IRepositorio<T>` | `Usuario` se persiste a través de Identity (`UserManager`), que gestiona hash, lockout y security stamp | Un `IRepositorio<Usuario>` genérico sobre `AspNetUsers` saltaría las reglas de Identity y duplicaría su lógica |
