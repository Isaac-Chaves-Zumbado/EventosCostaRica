# Implementation Plan: Cartelera y Detalle de Evento

**Branch**: `004-cartelera-detalle` | **Date**: 2026-10-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/004-cartelera-detalle/spec.md`

## Summary

Página de inicio pública con los próximos eventos publicados: búsqueda sin tildes, filtro por
categoría, 12 por página, "Desde ₡X" e insignias Agotado y Reprogramado. Incluye el detalle
del evento con zonas, precios y disponibles por zona. El detalle de un evento cancelado se ve
en solo lectura; los borradores solo los ve un administrador como vista previa. Todo es de
solo lectura: proyecciones SQL con `AsNoTracking` sobre las entidades de 003 y los boletos de
005, más formatos de Costa Rica deterministas ([research.md](research.md)).

## Technical Context

Igual que [001/plan.md](../001-acceso-usuarios/plan.md#technical-context). Particularidades:

**Storage**: sin cambios de esquema; usa el índice (`EstadoAdministrado`, `Eliminado`,
`FechaInicio`) de 003

**Performance Goals**: cartelera y detalle en menos de 2 s con 100 eventos (SC-002); objetivo
interno: menos de 200 ms en el servidor

**Constraints**: accesible sin sesión; textos alternativos en imágenes; responsivo

**Scale/Scope**: 1 controlador, 2 vistas y 1 servicio de lectura

**Dependencias**: 003 (eventos y zonas) y 005 (conteo de boletos; hasta entonces, 0
vendidos).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio / sección | Cumplimiento | Estado |
|---|---|---|
| I. Clean Architecture | `CarteleraController` delgado → `IServicioCartelera` → `IRepositorioCartelera` (lectura) | ✅ |
| I. AutoMapper | `PerfilMapeoCartelera`: `ProjectTo<EventoTarjetaDto>` y `ProjectTo<EventoDetallePublicoDto>` (`PrecioDesde` = `Zonas.Min(Precio)` en el perfil); vendidos por consulta agregada de la página (001 R19) | ✅ |
| II. `Respuesta<T>` | Ambos métodos; evento no visible → 404 (nunca `null`) | ✅ |
| III. Integridad | Respeta el filtro de borrado lógico; la hora sale de `RelojCostaRica` | ✅ |
| IV. Calidad | Solo lecturas `AsNoTracking` con proyección; async | ✅ |
| IV. Pruebas | Unitarias de visibilidad y formatos; integración de las consultas | ✅ |
| V. Documentación | Secuencias abajo; flujo 6 de `flujos-usuario.md` ya cubre el recorrido | ✅ |
| Seguridad | `[AllowAnonymous]` solo en lectura; los borradores no se filtran al público | ✅ |

**Re-check post-diseño**: sin violaciones.

## Diagramas de secuencia

### Cartelera (US1, US2)

```mermaid
sequenceDiagram
    autonumber
    actor P as Persona
    participant C as CarteleraController
    participant S as ServicioCartelera
    participant R as IRepositorioCartelera
    participant DB as SQLite
    P->>C: GET /?texto=nacional&categoriaId=2&pagina=1
    C->>S: ObtenerCarteleraAsync(filtro)
    S->>S: validar filtro, recortar y normalizar el texto
    alt filtro inválido
        S-->>C: 400 (se muestra la cartelera sin filtros y un aviso)
    end
    S->>R: ListarProximosAsync(filtro, ahora)
    R->>DB: SELECT ... MIN(Zonas.Precio), COUNT(Boletos) WHERE Publicado AND FechaInicio > ahora ORDER BY FechaInicio LIMIT 12
    S->>R: ListarCategoriasConEventosProximosAsync(ahora)
    S-->>C: 200 CarteleraDto
    alt sin eventos
        C-->>P: "No hay eventos próximos por ahora" o "No se encontraron eventos"
    else
        C-->>P: tarjetas y paginación con filtros en la URL
    end
```

### Detalle (US3)

```mermaid
sequenceDiagram
    autonumber
    actor P as Persona
    participant C as CarteleraController
    participant S as ServicioCartelera
    participant R as IRepositorioCartelera
    participant DB as SQLite
    P->>C: GET /eventos/{id}
    C->>S: ObtenerDetalleAsync(id, esAdministrador)
    S->>R: ObtenerDetalleAsync(id, ahora)
    R->>DB: evento + zonas + boletos por zona (filtro global de eliminados)
    alt inexistente o eliminado
        S-->>C: 404 "Evento no disponible"
    else borrador y no es admin
        S-->>C: 404 "Evento no disponible"
    else borrador y es admin
        S-->>C: 200 EsVistaPrevia = true
    else cancelado, finalizado o agotado
        S-->>C: 200 AdmiteVentas = false + insignia
    else publicado con venta abierta
        S-->>C: 200 AdmiteVentas = true
    end
    C-->>P: vista de detalle (botón "Comprar boletos" solo si AdmiteVentas)
```

## Project Structure

### Documentation (this feature)

```text
specs/004-cartelera-detalle/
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

```text
src/EventosCostaRica.Application/
├── Comun/FormatoCostaRica.cs
├── Abstracciones/IRepositorioCartelera.cs
└── Cartelera/                      # Dtos/, Validadores/FiltroCarteleraDtoValidador, ServicioCartelera
src/EventosCostaRica.Infrastructure/
└── Persistencia/Repositorios/RepositorioCartelera.cs
src/EventosCostaRica.Web/
├── Controllers/CarteleraController.cs   # ruta "/" (reemplaza el Home por defecto)
├── Views/Cartelera/                     # Index, Detalle, _TarjetaEvento, _Paginacion (compartida)
└── wwwroot/img/banner-generico.webp
tests/
├── EventosCostaRica.UnitTests/Application/{ServicioCarteleraPruebas, FormatoCostaRicaPruebas}.cs
└── EventosCostaRica.IntegrationTests/Persistencia/CarteleraPruebas.cs
```

**Structure Decision**: módulo `Cartelera` de solo lectura con su propio repositorio de
consultas, para no mezclar proyecciones públicas con el repositorio administrativo de 003.

## Complexity Tracking

| Desviación | Por qué se necesita | Alternativa más simple descartada porque |
|---|---|---|
| Repositorio de lectura `IRepositorioCartelera` que no corresponde a un agregado | La pantalla combina datos de varios agregados (`Evento`, `Zona`, `Categoria`, `Boleto`) en un modelo de solo lectura | Componerla desde los repositorios por agregado cargaría entidades completas y haría N+1 consultas |
