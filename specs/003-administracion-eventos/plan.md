# Implementation Plan: Administración de Eventos y Categorías

**Branch**: `003-administracion-eventos` | **Date**: 2026-10-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/003-administracion-eventos/spec.md`

## Summary

CRUD administrativo de eventos y categorías. Incluye:
- Distribución configurable hasta 10×10 con 1 a 4 zonas de precio por rango de filas.
- Ciclo Borrador → Publicado → Agotado/Finalizado (calculados) o Cancelado.
- Reglas de edición según haya ventas: bloqueos y la primera reprogramación guarda los datos
  originales.
- Borrado lógico con restauración y banners validados por firma de bytes.

Todas las reglas viven en las entidades `Evento`, `Zona` y `Categoria` de Domain. La base
garantiza el nombre único por fecha con un índice filtrado y el borrado lógico con un Global
Query Filter ([research.md](research.md)).

## Technical Context

Igual que [001/plan.md](../001-acceso-usuarios/plan.md#technical-context). Particularidades:

**Storage**: tablas `Categorias`, `Eventos` y `Zonas` (migración `AgregarEventosYCategorias`);
banners en `wwwroot/uploads/eventos/`

**Performance Goals**: listado administrativo en menos de 500 ms con 100 eventos y 10.000
boletos; crear y publicar en menos de 3 min de interacción (SC-001)

**Constraints**: banner JPG, PNG o WEBP ≤ 2 MB; capacidad máxima de 100 asientos

**Scale/Scope**: 2 controladores, unas 8 vistas, 2 servicios y 3 entidades

**Dependencias**: `IConsultaVentas.ContarBoletosAsync` necesita la tabla `Boletos` de 005.
Hasta que 005 se implemente, su implementación devuelve 0, así que todos los eventos se tratan
como "sin ventas". Las pruebas de bloqueo con ventas usan dobles de prueba en las unitarias y
se completan en integración al llegar 005.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio / sección | Cumplimiento | Estado |
|---|---|---|
| I. Clean Architecture | Controladores delgados; `IRepositorioEventos`/`IRepositorioCategorias` específicos sobre `IRepositorio<T>`; archivos detrás de `IAlmacenamientoArchivos`; `IFormFile` se convierte en `ArchivoDto` en Web | ✅ |
| I. AutoMapper y DTOs | `PerfilMapeoEventos` (entidad ↔ DTO de formulario y detalle; `ProjectTo` en listado y detalle, research R8); ViewModels solo en el formulario y el listado (pantallas compuestas con categorías y filtros) | ✅ |
| II. `Respuesta<T>` | Todos los métodos; evento o categoría inexistente → 404 | ✅ |
| II. Reglas en Domain | Distribución, categoría activa, edición con ventas, reprogramación, publicar, despublicar, eliminar y restaurar en `Evento`; eliminación de categoría en `Categoria` | ✅ |
| III. Integridad | Borrado lógico (`Eliminado`, `FechaEliminacion`) con Global Query Filter; nombre único por fecha con índice filtrado más verificación previa; edición serializada con compras; hora desde `RelojCostaRica` | ✅ |
| IV. Calidad | Proyecciones `AsNoTracking`; async; `CancellationToken` en el almacenamiento de archivos | ✅ |
| IV. Pruebas | Unitarias de reglas; integración del filtro de borrado lógico (exigida por la constitución) e índices | ✅ |
| V. Documentación | Secuencias abajo; ER, clases y estados actualizados | ✅ |
| Archivos | GUID, tipo y tamaño validados, `wwwroot/uploads/eventos` | ✅ |
| Seguridad | `SoloAdministrador`; antiforgery; límite de tamaño de petición; firma de bytes | ✅ |

**Re-check post-diseño**: sin violaciones.

## Diagramas de secuencia

### Editar evento con ventas (US4)

```mermaid
sequenceDiagram
    autonumber
    actor A as Administrador
    participant C as AdminEventosController
    participant S as ServicioAdministracionEventos
    participant U as IUnidadDeTrabajo
    participant R as IRepositorioEventos
    participant V as IConsultaVentas
    participant F as IAlmacenamientoArchivos
    participant DB as SQLite
    A->>C: POST /admin/eventos/{id}/editar (multipart)
    C->>S: EditarAsync(id, dto, banner?)
    S->>S: validar formato (FluentValidation)
    alt inválido
        S-->>C: 400
    end
    S->>U: IniciarTransaccionAsync() (BEGIN IMMEDIATE)
    S->>R: ObtenerConZonasAsync(id)
    alt no existe o eliminado
        S-->>C: 404
    end
    S->>V: ContarBoletosAsync(id)
    S->>S: evento.Editar(datos, vendidos, ahora)
    alt finalizado o cancelado
        S-->>C: 400 "Este evento ya no puede modificarse"
    else cambia la distribución con ventas
        S-->>C: 400 "La distribución no puede cambiar porque hay boletos vendidos"
    else fecha pasada
        S-->>C: 400 "La fecha del evento debe ser futura"
    end
    S->>R: ExisteNombreEnFechaAsync(nombre, fecha, excluir id)
    alt duplicado
        S-->>C: 409
    end
    opt nuevo banner
        S->>F: GuardarBannerAsync(archivo)
        alt tipo, firma o tamaño inválidos
            S-->>C: 400 (rollback)
        end
    end
    S->>U: GuardarCambiosAsync() y ConfirmarAsync()
    Note over S: Si con ventas cambió fecha o lugar y era la primera vez,<br/>se guardaron FechaOriginal y LugarOriginal
    opt banner reemplazado
        S->>F: EliminarAsync(rutaAnterior)
    end
    S-->>C: 200 "Evento actualizado"
```

### Eliminar o cancelar (US5)

```mermaid
sequenceDiagram
    autonumber
    actor A as Administrador
    participant C as AdminEventosController
    participant S as ServicioAdministracionEventos
    participant R as IRepositorioEventos
    participant V as IConsultaVentas
    participant DB as SQLite
    A->>C: GET /admin/eventos/{id}/eliminar
    C->>S: ObtenerImpactoEliminacionAsync(id)
    S-->>C: 200 {Accion: Cancelar, BoletosAfectados: 37}
    C-->>A: modal "Se cancelarán 37 boletos"
    A->>C: POST /admin/eventos/{id}/eliminar
    C->>S: EliminarAsync(id)
    S->>R: ObtenerConZonasAsync(id)
    alt no existe
        S-->>C: 404
    end
    S->>V: ContarBoletosAsync(id)
    S->>S: evento.Eliminar(ahora, vendidos)
    alt finalizado
        S-->>C: 400 "Un evento finalizado no puede cancelarse"
    else borrador
        S->>DB: UPDATE Eliminado = 1, FechaEliminacion
        S-->>C: 200 "Evento eliminado"
    else publicado o agotado
        S->>DB: UPDATE EstadoAdministrado = 'Cancelado'
        S-->>C: 200 "Evento cancelado"
    end
```

### Publicar (US2)

```mermaid
sequenceDiagram
    autonumber
    actor A as Administrador
    participant C as AdminEventosController
    participant S as ServicioAdministracionEventos
    participant R as IRepositorioEventos
    participant DB as SQLite
    A->>C: POST /admin/eventos/{id}/publicar
    C->>S: PublicarAsync(id)
    S->>R: ObtenerConZonasAsync(id)
    alt no existe
        S-->>C: 404
    end
    S->>S: evento.Publicar(ahora)
    alt sin banner
        S-->>C: 400 "Agrega un banner antes de publicar"
    else fecha pasada
        S-->>C: 400 "La fecha del evento debe ser futura"
    else no es borrador
        S-->>C: 400
    end
    S->>DB: UPDATE EstadoAdministrado = 'Publicado'
    S-->>C: 200 "Evento publicado"
```

## Project Structure

### Documentation (this feature)

```text
specs/003-administracion-eventos/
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
├── Comun/Resultado{T}.cs
└── Eventos/                       # Evento, Zona, Categoria, EstadoAdministradoEvento, EstadoEvento, FilaHelper
src/EventosCostaRica.Application/
├── Abstracciones/                 # IRepositorioEventos, IRepositorioCategorias, IConsultaVentas, IAlmacenamientoArchivos
└── Eventos/                       # Dtos/, Validadores/, ServicioAdministracionEventos, ServicioCategorias, PerfilMapeoEventos
src/EventosCostaRica.Infrastructure/
├── Persistencia/Configuraciones/  # EventoConfiguracion (filtro global, índice filtrado), ZonaConfiguracion, CategoriaConfiguracion
├── Persistencia/Repositorios/     # RepositorioEventos, RepositorioCategorias, ConsultaVentas
├── Archivos/                      # AlmacenamientoArchivosLocal, OpcionesBanners, FirmasArchivo
└── Semilla/SemillaEventos.cs
src/EventosCostaRica.Web/
├── Controllers/                   # AdminEventosController, AdminCategoriasController
├── Models/Eventos/
├── Views/AdminEventos/            # Index, Detalle, Formulario (crear/editar), _EditorZonas (Alpine), _ModalImpacto
├── Views/AdminCategorias/Index.cshtml
└── wwwroot/img/                   # banner-generico.webp, demo/*.webp
tests/
├── EventosCostaRica.UnitTests/Domain/{EventoDistribucionPruebas, EventoEdicionPruebas, CategoriaPruebas}.cs
├── EventosCostaRica.UnitTests/Application/{ServicioAdministracionEventosPruebas, ServicioCategoriasPruebas}.cs
└── EventosCostaRica.IntegrationTests/{Persistencia/EventosPruebas, Infraestructura/AlmacenamientoArchivosPruebas}.cs
```

**Structure Decision**: módulo `Eventos` en cada capa; las categorías pertenecen al mismo
módulo porque solo existen para clasificar eventos.

## Complexity Tracking

Sin violaciones que justificar.
