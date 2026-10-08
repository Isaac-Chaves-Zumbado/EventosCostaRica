# Implementation Plan: Administración de Usuarios

**Branch**: `002-administracion-usuarios` | **Date**: 2026-10-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/002-administracion-usuarios/spec.md`

## Summary

Pantalla exclusiva de administradores para listar (búsqueda sin tildes, filtros y paginación
de 10), crear usuarios de cualquier rol con contraseña temporal, editar datos y rol, desactivar,
reactivar y restablecer contraseñas. Siempre debe quedar al menos un administrador activo. Se
apoya en la base de la spec 001: `Usuario` en Domain recibe las reglas de administración e
Identity aplica el lockout y la rotación del security stamp. La protección del último
administrador se serializa con una transacción inmediata de SQLite ([research.md](research.md)).

## Technical Context

Igual que [001/plan.md](../001-acceso-usuarios/plan.md#technical-context). Particularidades:

**Storage**: agrega la columna `BusquedaNormalizada` a `AspNetUsers` (migración
`AgregarBusquedaNormalizadaUsuarios`)

**Performance Goals**: listado y búsqueda en menos de 500 ms con 1.000 usuarios (SC-001: el
admin encuentra a alguien en menos de 10 s)

**Constraints**: sin auditoría detallada; sin borrado físico de usuarios

**Scale/Scope**: 1 controlador, 6 vistas y 1 servicio de Application

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio / sección | Cumplimiento | Estado |
|---|---|---|
| I. Clean Architecture | `AdminUsuariosController` delgado → `IServicioAdministracionUsuarios`; consultas por `IRepositorioUsuarios`; Identity detrás de `IServicioIdentidad` | ✅ |
| I. AutoMapper y DTOs | `PerfilMapeoUsuarios` (`Usuario` → `UsuarioDetalleDto`) y `PerfilMapeoIdentidad` (`UsuarioConRol` → `UsuarioListadoDto` con `ProjectTo`); formularios enlazados a DTOs; ViewModels solo en el listado y en restablecer (pantallas compuestas) | ✅ |
| II. `Respuesta<T>` | Los 7 métodos devuelven `Respuesta<T>`; usuario inexistente → 404 | ✅ |
| II. Reglas en Domain | `Desactivar`, `CambiarRol`, `Reactivar` y `ValidarRestablecimiento` en `Usuario`, devolviendo `Resultado` | ✅ |
| III. Integridad | Usuarios se desactivan (`Activo = false` + lockout), nunca se borran; correo único incluidos inactivos; último admin protegido en transacción | ✅ |
| IV. Calidad | Lecturas `AsNoTracking` con proyección; async con `CancellationToken` | ✅ |
| IV. Pruebas | Unitarias de reglas y servicio; integración de búsqueda en SQL y de concurrencia del último admin | ✅ |
| V. Documentación | Secuencias abajo; `clases-dominio.md` y `er.md` actualizados | ✅ |
| Seguridad | Política `SoloAdministrador` en todo el controlador; antiforgery; confirmación de acciones de estado; restablecer invalida sesiones | ✅ |

**Re-check post-diseño**: sin violaciones.

## Diagramas de secuencia

### Desactivar usuario (US4, FR-010, FR-013)

```mermaid
sequenceDiagram
    autonumber
    actor A as Administrador
    participant C as AdminUsuariosController
    participant S as ServicioAdministracionUsuarios
    participant U as IUnidadDeTrabajo
    participant R as IRepositorioUsuarios
    participant I as IServicioIdentidad
    participant DB as SQLite
    A->>C: POST /admin/usuarios/{id}/desactivar (confirmado)
    C->>S: DesactivarAsync(actorId, id)
    S->>U: IniciarTransaccionAsync()
    U->>DB: BEGIN IMMEDIATE
    alt base ocupada más allá del timeout
        S-->>C: 409 "Intenta de nuevo"
    end
    S->>R: ObtenerPorIdAsync(id)
    alt no existe
        S-->>C: 404 "Usuario no encontrado"
    end
    S->>R: ContarAdministradoresActivosAsync()
    S->>S: usuario.Desactivar(actorId, conteo)
    alt propia cuenta o último admin
        S-->>C: 400 con el mensaje de la regla (rollback)
    end
    S->>I: ActualizarDatosAsync(usuario) y InvalidarSesionesAsync(id)
    I->>DB: Activo = 0, LockoutEnd = máx., nuevo SecurityStamp
    S->>U: ConfirmarAsync()
    S-->>C: 200 "Usuario desactivado"
    C-->>A: lista con toast
    Note over DB: La sesión del usuario afectado cae en su siguiente petición (001 R5)
```

### Restablecer contraseña (US5, FR-011, FR-014)

```mermaid
sequenceDiagram
    autonumber
    actor A as Administrador
    participant C as AdminUsuariosController
    participant S as ServicioAdministracionUsuarios
    participant R as IRepositorioUsuarios
    participant I as IServicioIdentidad
    participant DB as SQLite
    A->>C: POST /admin/usuarios/{id}/restablecer-contrasena
    C->>S: RestablecerContrasenaAsync(actorId, id, dto)
    S->>S: validar política y confirmación
    alt inválido
        S-->>C: 400 reglas incumplidas
    end
    S->>R: ObtenerPorIdAsync(id)
    alt no existe
        S-->>C: 404
    end
    S->>S: usuario.ValidarRestablecimiento(actorId)
    alt actor = usuario
        S-->>C: 400 "Para cambiar tu contraseña usa Mi perfil"
    end
    S->>I: RestablecerContrasenaAsync(id, nueva)
    I->>DB: nuevo hash, nuevo SecurityStamp, LockoutEnd = null, intentos = 0
    S->>S: usuario.MarcarCambioObligatorio()
    S->>I: ActualizarDatosAsync(usuario)
    S-->>C: 200 "Contraseña restablecida"
```

### Listar y buscar (US1)

```mermaid
sequenceDiagram
    autonumber
    actor A as Administrador
    participant C as AdminUsuariosController
    participant S as ServicioAdministracionUsuarios
    participant R as IRepositorioUsuarios
    participant DB as SQLite
    A->>C: GET /admin/usuarios?busqueda=jose&rol=Cliente&pagina=2
    C->>S: ListarAsync(filtro)
    S->>S: validar filtro y normalizar término (NormalizadorTexto)
    alt filtro inválido
        S-->>C: 400 (se muestra la lista sin filtrar con aviso)
    end
    S->>R: ListarAsync(filtro)
    R->>DB: COUNT y SELECT ... WHERE BusquedaNormalizada LIKE '%jose%' ORDER BY Nombre LIMIT 10 OFFSET n
    R-->>S: ResultadoPaginado (página ajustada si excede)
    S-->>C: 200
    C-->>A: tabla o "No se encontraron usuarios"
```

## Project Structure

### Documentation (this feature)

```text
specs/002-administracion-usuarios/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── rutas.md
│   └── servicios.md
└── tasks.md
```

### Source Code (repository root)

Sobre la estructura de [001](../001-acceso-usuarios/plan.md#source-code-repository-root):

```text
src/EventosCostaRica.Domain/
├── Comun/NormalizadorTexto.cs
└── Usuarios/Usuario.cs                       # + reglas de administración
src/EventosCostaRica.Application/
└── Usuarios/                                 # Dtos/, Validadores/, ServicioAdministracionUsuarios, PerfilMapeoUsuarios
src/EventosCostaRica.Infrastructure/
├── Identidad/RepositorioUsuarios.cs          # + ListarAsync, ContarAdministradoresActivosAsync
├── Identidad/ServicioIdentidad.cs            # + RestablecerContrasenaAsync, InvalidarSesionesAsync
└── Persistencia/Migraciones/                 # AgregarBusquedaNormalizadaUsuarios
src/EventosCostaRica.Web/
├── Controllers/AdminUsuariosController.cs
├── Models/Usuarios/                          # ViewModels
└── Views/AdminUsuarios/                      # Index, Crear, Editar, ConfirmarCambioEstado, RestablecerContrasena, _ModalConfirmacion
tests/
├── EventosCostaRica.UnitTests/Domain/UsuarioAdministracionPruebas.cs
├── EventosCostaRica.UnitTests/Application/ServicioAdministracionUsuariosPruebas.cs
└── EventosCostaRica.IntegrationTests/Persistencia/{UltimoAdministradorPruebas, BusquedaUsuariosPruebas}.cs
```

**Structure Decision**: módulo `Usuarios` en cada capa, siguiendo la estructura base de 001.

## Complexity Tracking

Sin violaciones que justificar.
