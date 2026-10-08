# Implementation Plan: Reportes Administrativos

**Branch**: `007-reportes` | **Date**: 2026-10-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/007-reportes/spec.md`

## Summary

Submenú "Reportes" exclusivo de administradores con tres reportes, cada uno descargable en CSV
para Excel en español (`;`, UTF-8 con BOM):
- **Ocupación**: por evento y zona.
- **Ingresos**: por evento y zona en un rango inclusivo de fechas de compra, con los cancelados
  aparte.
- **Ventas por categoría**: solo vigentes, con una fila de cancelados.

Las agregaciones se resuelven en SQL y los totales cuadran entre reportes (SC-003). Ver
[research.md](research.md).

## Technical Context

Igual que [001/plan.md](../001-acceso-usuarios/plan.md#technical-context). Particularidades:

**Storage**: sin cambios de esquema; usa los índices de `Compras` y `Boletos` de 005

**Performance Goals**: cada reporte en menos de 3 s con 100 eventos y 10.000 boletos (SC-001);
objetivo interno: menos de 500 ms

**Constraints**: CSV compatible con Excel en español (R5); sin PDF ni Excel nativo; sin
gráficos obligatorios

**Scale/Scope**: 1 controlador, 3 vistas, 1 servicio, 1 repositorio de lectura y `EscritorCsv`

**Dependencias**: 003 (eventos, zonas, categorías y estados) y 005 (compras y boletos).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio / sección | Cumplimiento | Estado |
|---|---|---|
| I. Clean Architecture | `ReportesController` delgado → `IServicioReportes` → `IRepositorioReportes`; `EscritorCsv` en Application (sin E/S) y el controlador solo devuelve `File(...)` | ✅ |
| I. AutoMapper | Sin mapeo entidad → DTO: las consultas devuelven filas agregadas (`GROUP BY`) que el servicio compone; justificado en Complexity Tracking | ✅ |
| II. `Respuesta<T>` | Los 6 métodos, incluidas las exportaciones (`Respuesta<ArchivoGeneradoDto>`) | ✅ |
| II. Validación | `FiltroRangoFechasDtoValidador` (Desde ≤ Hasta) y `FiltroOcupacionDtoValidador` | ✅ |
| III. Integridad | Ingresos con `PrecioPagado`; cancelados separados; fechas en hora de Costa Rica | ✅ |
| IV. Calidad | Agregación en SQL con `AsNoTracking`; async | ✅ |
| IV. Pruebas | Unitarias de CSV y cálculos; integración de agregaciones y rendimiento | ✅ |
| V. Documentación | Secuencia abajo; flujo 8 de `flujos-usuario.md` vigente | ✅ |
| Seguridad | `SoloAdministrador` también en las descargas; mitigación de inyección de fórmulas CSV | ✅ |

**Re-check post-diseño**: sin violaciones.

## Diagramas de secuencia

### Reporte de ingresos y descarga CSV (US2, US4)

```mermaid
sequenceDiagram
    autonumber
    actor A as Administrador
    participant C as ReportesController
    participant S as ServicioReportes
    participant R as IRepositorioReportes
    participant W as EscritorCsv
    participant DB as SQLite
    A->>C: GET /reportes/ingresos?desde=2026-09-01&hasta=2026-09-30
    C->>S: ObtenerIngresosAsync(filtro)
    S->>S: completar valores por defecto (últimos 30 días) y validar
    alt Desde > Hasta
        S-->>C: 400 "La fecha inicial no puede ser posterior a la final"
        C-->>A: formulario con el error
    end
    S->>R: ConsultarVentasPorEventoZonaAsync(desde 00:00, hasta+1 00:00)
    R->>DB: SELECT EventoId, ZonaId, Cancelado, COUNT(*), SUM(PrecioPagado) ... GROUP BY
    R-->>S: filas agregadas
    S->>S: componer evento → zonas, separar cancelados, totales y aviso si > 366 días
    S-->>C: 200 ReporteIngresosDto
    C-->>A: tabla + total + "Ingresos de eventos cancelados"
    A->>C: GET /reportes/ingresos/csv?desde=…&hasta=…
    C->>S: ExportarIngresosCsvAsync(filtro)
    S->>S: mismo cálculo (mismas filas que la pantalla)
    S->>W: Encabezados(...), Fila(...) × n
    W-->>S: bytes (UTF-8 con BOM, separador punto y coma)
    S-->>C: 200 ArchivoGeneradoDto
    C-->>A: File(bytes, text/csv UTF-8, ingresos_2026-10-07.csv)
```

### Ventas por categoría (US3)

```mermaid
sequenceDiagram
    autonumber
    actor A as Administrador
    participant C as ReportesController
    participant S as ServicioReportes
    participant R as IRepositorioReportes
    participant DB as SQLite
    A->>C: GET /reportes/ventas-por-categoria?desde=&hasta=
    C->>S: ObtenerVentasPorCategoriaAsync(filtro)
    alt rango inválido
        S-->>C: 400
    end
    S->>R: ConsultarVentasPorCategoriaAsync(desde, hastaExclusivo)
    R->>DB: GROUP BY CategoriaId, Cancelado (COUNT DISTINCT EventoId, COUNT, SUM)
    S->>S: vigentes por categoría (% del total vigente) + fila "Eventos cancelados"
    S-->>C: 200 ReporteCategoriasDto (orden por ingresos descendente)
    C-->>A: tabla (categorías inactivas marcadas)
```

## Project Structure

### Documentation (this feature)

```text
specs/007-reportes/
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
├── Abstracciones/IRepositorioReportes.cs
└── Reportes/                       # Dtos/, Validadores/, ServicioReportes, EscritorCsv
src/EventosCostaRica.Infrastructure/
└── Persistencia/Repositorios/RepositorioReportes.cs
src/EventosCostaRica.Web/
├── Controllers/ReportesController.cs
└── Views/Reportes/                 # Ocupacion, Ingresos, VentasPorCategoria, _FiltroRangoFechas
tests/
├── EventosCostaRica.UnitTests/Application/{EscritorCsvPruebas, ServicioReportesPruebas}.cs
└── EventosCostaRica.IntegrationTests/Persistencia/ReportesPruebas.cs
```

**Structure Decision**: módulo `Reportes` de solo lectura con su repositorio de agregaciones;
el CSV se genera en Application para poder probarlo sin servidor web.

## Complexity Tracking

| Desviación | Por qué se necesita | Alternativa más simple descartada porque |
|---|---|---|
| Repositorio de lectura `IRepositorioReportes` que no corresponde a un agregado | Los reportes agregan datos de `Evento`, `Zona`, `Categoria`, `Compra` y `Boleto` | Calcular desde los repositorios por agregado cargaría miles de boletos en memoria (SC-001) |
| Proyección LINQ de filas agregadas sin AutoMapper | Las filas `*FilaDto` son resultados de `COUNT` y `SUM` por grupo, no representaciones de una entidad | Un perfil de AutoMapper no aplica a resultados de `GROUP BY`; forzarlo agregaría tipos intermedios sin valor |
