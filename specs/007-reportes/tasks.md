---

description: "Lista de tareas para implementar Reportes Administrativos"
---

# Tasks: Reportes Administrativos

**Input**: Documentos de diseño en `/specs/007-reportes/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md).
Requiere 001 (Foundational, US3 menú), 003 (Phase 2), 004 (T002 `FormatoCostaRica`) y 005
(Phase 2; semilla de compras para validar).

**Tests**: INCLUIDOS (constitución IV).

**Organization**: tareas agrupadas por historia de usuario.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: paralelizable · **[Story]**: US1…US4 de esta spec

---

## Phase 1: Setup

- [X] T001 Crear la rama `feature/007-reportes` desde `dev`; verificar que los enlaces del submenú Reportes de `_Menu.cshtml` (001 T063) apuntan a `/reportes/ocupacion`, `/reportes/ingresos` y `/reportes/ventas-por-categoria`

---

## Phase 2: Foundational (prerrequisitos bloqueantes)

- [X] T002 [P] Crear los DTOs de data-model.md (`FiltroOcupacionDto`, `FiltroRangoFechasDto`, `ReporteOcupacionDto`, `OcupacionEventoDto`, `OcupacionZonaDto`, `ReporteIngresosDto`, `IngresosEventoDto`, `IngresosZonaDto`, `ReporteCategoriasDto`, `VentasCategoriaDto` y `ArchivoGeneradoDto`) y las filas planas `OcupacionFilaDto`, `VentasEventoZonaFilaDto` y `VentasCategoriaFilaDto` en `src/EventosCostaRica.Application/Reportes/Dtos/`
- [X] T003 [P] Crear `IRepositorioReportes` en `src/EventosCostaRica.Application/Abstracciones/IRepositorioReportes.cs` e `IServicioReportes` (6 métodos de contracts/servicios.md, con `///`) en `src/EventosCostaRica.Application/Reportes/IServicioReportes.cs`
- [X] T004 [P] Crear `FiltroRangoFechasDtoValidador` en `src/EventosCostaRica.Application/Reportes/`:
  - Error si `Desde > Hasta` → "La fecha inicial no puede ser posterior a la final".
  - Helper `RangoFechas.Resolver(filtro, hoy)`: por defecto `Hasta = hoy` y `Desde = hoy - 29 días`; devuelve `desde 00:00` y `hastaExclusivo = (Hasta + 1 día) 00:00`, y marca `Aviso` si el rango supera 366 días.
- [X] T005 [P] Crear el helper `Porcentajes.Calcular(parte, total)` (`decimal`, 1 decimal, `MidpointRounding.AwayFromZero`, total 0 → 0) en `src/EventosCostaRica.Application/Reportes/Porcentajes.cs`
- [X] T006 [P] Pruebas unitarias de `RangoFechas` (valores por defecto, inclusividad, más de 366 días, Desde > Hasta) y de `Porcentajes` (45,45 → 45,5; 0/0) en `tests/EventosCostaRica.UnitTests/Application/ReportesComunPruebas.cs`
- [X] T007 Crear `ReportesController : ControladorBase` con `[Authorize(Policy = Politicas.SoloAdministrador)]` y `[Route("reportes")]`, el esqueleto de `ServicioReportes` y `RepositorioReportes`, y el registro en DI, en `src/EventosCostaRica.Web/Controllers/ReportesController.cs`, `src/EventosCostaRica.Application/Reportes/ServicioReportes.cs` y `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioReportes.cs`

**Checkpoint**: contratos, rango de fechas y porcentajes probados.

---

## Phase 3: User Story 1 - Reporte de ocupación (Priority: P1) 🎯 MVP

**Goal**: por evento, capacidad, vendidos, disponibles y % de ocupación, con desglose por zona y filtros de estado (Próximos por defecto) y categoría.

**Independent Test**: los vendidos de un evento en Reportes > Ocupación coinciden con su mapa (quickstart #1-3).

### Tests for User Story 1

- [X] T008 [P] [US1] Prueba de integración `ReporteOcupacionPruebas` en `tests/EventosCostaRica.IntegrationTests/Persistencia/ReporteOcupacionPruebas.cs`:
  - Filtros Próximos, Finalizados, Cancelados y Todos.
  - Nunca aparecen borradores ni eliminados.
  - Un cancelado tiene vendidos vigentes 0 y `BoletosCancelados = N`.
  - Las métricas por zona suman las del evento.
  - Las compras de usuarios desactivados cuentan normalmente (002 SC-004).
  - Orden por fecha ascendente.
- [X] T009 [P] [US1] Prueba unitaria `ServicioReportesOcupacionPruebas`: filtro inválido → 400; composición evento → zonas; vendidos, disponibles y porcentaje con redondeo; cancelado con vendidos vigentes 0 y `BoletosCancelados`, en `tests/EventosCostaRica.UnitTests/Application/ServicioReportesOcupacionPruebas.cs`

### Implementation for User Story 1

- [X] T010 [US1] Implementar `RepositorioReportes.ConsultarOcupacionAsync(filtro, ahora)` en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioReportes.cs`:
  - Agregación `AsNoTracking` por `EventoId` y `ZonaId`: capacidad de zona = (`FilaFinal - FilaInicial + 1`) × `AsientosPorFila` y `COUNT` de boletos.
  - Condiciones de estado de research R4 con `ahora` y filtro por categoría.
- [X] T011 [US1] Implementar `ServicioReportes.ObtenerOcupacionAsync`: componer evento → zonas; vendidos, disponibles y porcentaje con `Porcentajes`; regla de cancelados de research R3; 400 si el filtro es inválido. Archivo: `src/EventosCostaRica.Application/Reportes/ServicioReportes.cs`
- [X] T012 [US1] Agregar la acción `Ocupacion` GET (`/reportes/ocupacion?estado=&categoriaId=`; usa `IServicioCategorias.ListarAsync` para el selector) en `src/EventosCostaRica.Web/Controllers/ReportesController.cs`
- [X] T013 [P] [US1] Crear `Views/Reportes/Ocupacion.cshtml` (filtros, `table` de daisyUI, `progress` de ocupación, filas desplegables por zona, `FormatoCostaRica.Porcentaje` y columna "Boletos cancelados") en `src/EventosCostaRica.Web/Views/Reportes/Ocupacion.cshtml`

**Checkpoint**: submenú Reportes funcional con un reporte.

---

## Phase 4: User Story 2 - Reporte de ingresos (Priority: P1)

**Goal**: boletos e ingresos por evento y zona en un rango inclusivo de fechas de compra, con total vigente y cancelados aparte.

**Independent Test**: el total para un rango coincide con la suma manual de los precios pagados (quickstart #4-7).

### Tests for User Story 2

- [X] T014 [P] [US2] Prueba unitaria `ServicioReportesIngresosPruebas` (rango inválido → 400; cancelados fuera de `TotalIngresos` y en `Cancelados`; zonas suman al evento; `Aviso` en rangos largos) en `tests/EventosCostaRica.UnitTests/Application/ServicioReportesIngresosPruebas.cs`
- [X] T015 [P] [US2] Prueba de integración `ReporteIngresosPruebas` (compras en los bordes del rango, a las 00:00 del día `Desde` y a las 23:59 del día `Hasta`, incluidas; `PrecioPagado` en lugar del precio vigente tras cambiar la zona; total = Σ `PrecioPagado`; compras de usuarios desactivados incluidas (002 SC-004)) en `tests/EventosCostaRica.IntegrationTests/Persistencia/ReporteIngresosPruebas.cs`

### Implementation for User Story 2

- [X] T016 [US2] Implementar `RepositorioReportes.ConsultarVentasPorEventoZonaAsync(desde, hastaExclusivo)` (`GROUP BY EventoId, ZonaId` con `Cancelado = EstadoAdministrado == Cancelado`, `COUNT` y `SUM(PrecioPagado)` filtrando `Compras.FechaCompra`) en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioReportes.cs`
- [X] T017 [US2] Implementar `ServicioReportes.ObtenerIngresosAsync` (resolver el rango → validar → consultar → componer vigentes y cancelados → totales) en `src/EventosCostaRica.Application/Reportes/ServicioReportes.cs`
- [X] T018 [US2] Agregar la acción `Ingresos` GET (`/reportes/ingresos?desde=&hasta=`) en `src/EventosCostaRica.Web/Controllers/ReportesController.cs`
- [X] T019 [P] [US2] Crear el parcial `Views/Reportes/_FiltroRangoFechas.cshtml` (inputs `date` con valores por defecto y mensaje de error) y `Ingresos.cshtml` (tabla por evento con zonas desplegables, total general y sección "Ingresos de eventos cancelados" con su subtotal, montos en colones) en `src/EventosCostaRica.Web/Views/Reportes/`

**Checkpoint**: SC-002 verificable.

---

## Phase 5: User Story 3 - Ventas por categoría (Priority: P2)

**Goal**: por categoría, eventos con ventas, boletos, ingresos y % del total, solo con ventas vigentes, más la fila "Eventos cancelados"; las categorías inactivas aparecen marcadas.

**Independent Test**: la suma de las categorías coincide con el total del reporte de ingresos del mismo rango (quickstart #8).

### Tests for User Story 3

- [X] T020 [P] [US3] Prueba de integración `ReporteCategoriasPruebas` (Σ ingresos de categorías = `TotalIngresos` de ingresos para el mismo rango (SC-003); la fila de cancelados aparte y fuera de los porcentajes; categoría inactiva con ventas incluida y marcada; orden por ingresos descendente) en `tests/EventosCostaRica.IntegrationTests/Persistencia/ReporteCategoriasPruebas.cs`
- [X] T021 [P] [US3] Prueba unitaria `ServicioReportesCategoriasPruebas`: rango inválido → 400; porcentajes sobre el total vigente; fila de cancelados fuera de los porcentajes; orden por ingresos descendente; categoría inactiva marcada, en `tests/EventosCostaRica.UnitTests/Application/ServicioReportesCategoriasPruebas.cs`

### Implementation for User Story 3

- [X] T022 [US3] Implementar `RepositorioReportes.ConsultarVentasPorCategoriaAsync(desde, hastaExclusivo)` (`GROUP BY CategoriaId, Cancelado` con `COUNT(DISTINCT EventoId)`, `COUNT` y `SUM(PrecioPagado)`) en `src/EventosCostaRica.Infrastructure/Persistencia/Repositorios/RepositorioReportes.cs`
- [X] T023 [US3] Implementar `ServicioReportes.ObtenerVentasPorCategoriaAsync` (vigentes por categoría con `Porcentajes` sobre el total vigente + `FilaCancelados`) en `src/EventosCostaRica.Application/Reportes/ServicioReportes.cs`
- [X] T024 [US3] Agregar la acción `VentasPorCategoria` GET (`/reportes/ventas-por-categoria?desde=&hasta=`) en `src/EventosCostaRica.Web/Controllers/ReportesController.cs`
- [X] T025 [P] [US3] Crear `Views/Reportes/VentasPorCategoria.cshtml` (reutiliza `_FiltroRangoFechas`; `badge` "Inactiva"; fila final "Eventos cancelados"; total) en `src/EventosCostaRica.Web/Views/Reportes/VentasPorCategoria.cshtml`

**Checkpoint**: los tres reportes funcionan.

---

## Phase 6: User Story 4 - Descargar en CSV (Priority: P2)

**Goal**: descargar cada reporte con los filtros aplicados en un CSV que Excel en español abre bien.

**Independent Test**: descargar ingresos filtrado y abrirlo en Excel: tildes, montos y columnas correctos (quickstart #9-12).

### Tests for User Story 4

- [X] T026 [P] [US4] Prueba unitaria `EscritorCsvPruebas` en `tests/EventosCostaRica.UnitTests/Application/EscritorCsvPruebas.cs`:
  - Bytes iniciales `EF BB BF` (BOM).
  - Separador `;` y fin de línea `\r\n`.
  - Campo con `;`, `"` o salto de línea entre comillas, con las comillas internas duplicadas.
  - Inyección de fórmulas: un texto que empieza con `=`, `+`, `-` o `@` se prefija con `'`.
  - Formatos: entero `25000`, decimal `45,5` y fecha `2026-11-14`.
  - Sin filas → solo encabezados.
- [X] T027 [P] [US4] Prueba de integración: `/reportes/ingresos/csv` como admin → `text/csv; charset=utf-8`, `Content-Disposition` con `ingresos_{yyyy-MM-dd}.csv` y las mismas filas que la pantalla; como Cliente → acceso denegado, en `tests/EventosCostaRica.IntegrationTests/Web/ReportesCsvPruebas.cs`
- [X] T028 [P] [US4] Prueba unitaria `ServicioReportesExportacionPruebas`: cada `Exportar*CsvAsync` devuelve 200 con nombre `{reporte}_{yyyy-MM-dd}.csv`, tipo `text/csv; charset=utf-8`, las columnas de contracts/rutas.md y las mismas filas que su `Obtener*Async`; filtro inválido → 400, en `tests/EventosCostaRica.UnitTests/Application/ServicioReportesExportacionPruebas.cs`

### Implementation for User Story 4

- [X] T029 [US4] Implementar `EscritorCsv` (`Encabezados`, `Fila`, `ObtenerBytes`) con las reglas de research R5 en `src/EventosCostaRica.Application/Reportes/EscritorCsv.cs`
- [X] T030 [US4] Implementar `ExportarOcupacionCsvAsync`, `ExportarIngresosCsvAsync` y `ExportarVentasPorCategoriaCsvAsync` reutilizando los métodos `Obtener*Async` y las columnas exactas de contracts/rutas.md (filas `Evento`/`Zona`, `Total` y `TotalCancelados`) y nombre `{reporte}_{hoy:yyyy-MM-dd}.csv`, en `src/EventosCostaRica.Application/Reportes/ServicioReportes.cs`
- [X] T031 [US4] Agregar las acciones `OcupacionCsv`, `IngresosCsv` y `VentasPorCategoriaCsv` (GET, mismos parámetros; `File(Contenido, TipoContenido, NombreArchivo)`) en `src/EventosCostaRica.Web/Controllers/ReportesController.cs`
- [X] T032 [P] [US4] Agregar el botón "Descargar CSV" (enlace con los filtros actuales) en `Ocupacion.cshtml`, `Ingresos.cshtml` y `VentasPorCategoria.cshtml` en `src/EventosCostaRica.Web/Views/Reportes/`

**Checkpoint**: SC-004 verificable en Excel.

---

## Phase 7: Polish & Cross-Cutting Concerns

- [X] T033 [P] Prueba de rendimiento en `tests/EventosCostaRica.IntegrationTests/Persistencia/ReportesRendimientoPruebas.cs`: con 100 eventos y 10.000 boletos sembrados en SQLite de archivo, cada reporte responde en menos de 3 s (SC-001)
- [X] T034 [P] Revisar `docs/diagramas/flujos-usuario.md` (flujo 8) y `clases-dominio.md`; actualizar `README.md` con el patrón Builder de `EscritorCsv` y el resumen final de paquetes y patrones
- [X] T035 Ejecutar `dotnet build` sin warnings y `dotnet test`; validar los 12 escenarios de `quickstart.md`, incluida la apertura real de los 3 CSV en Excel con configuración regional en español

---

## Dependencies & Execution Order

- **Phase 2** depende de 005 (Phase 2). **US1, US2 y US3** son independientes entre sí tras la Phase 2 (comparten `RepositorioReportes.cs` y `ServicioReportes.cs`: coordinar o hacer en secuencia).
- **US4** depende de US1, US2 y US3 (exporta sus resultados).

### Parallel Opportunities

- T002–T006 en paralelo; vistas y pruebas [P] de cada historia en paralelo; T026 (CSV) puede empezar en paralelo con US1.

## Parallel Example: User Story 4

```text
Task: "T026 EscritorCsvPruebas"
Task: "T027 ReportesCsvPruebas"
Task: "T032 Botones Descargar CSV"
```

## Implementation Strategy

- **MVP**: Phase 2 + US1 (ocupación): cumple el submenú de reportes del enunciado.
- **Incremental**: US2 (ingresos) → US3 (categorías) → US4 (CSV) → rendimiento y pulido.
