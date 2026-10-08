# Data Model: Reportes Administrativos

**Feature**: `007-reportes` | **Fecha**: 2026-10-07

No crea entidades ni tablas: agrega `Compra` y `Boleto` (005) con `Evento`, `Zona` y
`Categoria` (003). Solo define modelos de lectura.

## Filtros

| DTO | Campos | Reglas |
|---|---|---|
| `FiltroOcupacionDto` | `Estado` (`Proximos` por defecto, `Finalizados`, `Cancelados`, `Todos`), `CategoriaId?` | research R4 |
| `FiltroRangoFechasDto` | `Desde?`, `Hasta?` (`DateOnly`, inclusivas) | Por defecto los últimos 30 días; `Desde <= Hasta` (research R2) |

## Resultados

| DTO | Campos |
|---|---|
| `ReporteOcupacionDto` | `Filtro`, `Eventos` (`OcupacionEventoDto`) |
| `OcupacionEventoDto` | `EventoId`, `Nombre`, `FechaInicio`, `Estado`, `Capacidad`, `Vendidos`, `Disponibles`, `PorcentajeOcupacion`, `BoletosCancelados`, `Zonas` (`OcupacionZonaDto`) |
| `OcupacionZonaDto` | `Zona`, `Capacidad`, `Vendidos`, `Disponibles`, `PorcentajeOcupacion` |
| `ReporteIngresosDto` | `Filtro`, `Eventos` (`IngresosEventoDto`), `TotalBoletos`, `TotalIngresos`, `Cancelados` (`IngresosEventoDto` de eventos cancelados), `TotalCancelados`, `Aviso?` (rango > 366 días) |
| `IngresosEventoDto` | `EventoId`, `Nombre`, `FechaInicio`, `Boletos`, `Ingresos`, `Zonas` (`IngresosZonaDto`: `Zona`, `Boletos`, `Ingresos`) |
| `ReporteCategoriasDto` | `Filtro`, `Categorias` (`VentasCategoriaDto`), `FilaCancelados` (`Boletos`, `Ingresos`), `TotalIngresos`, `Aviso?` |
| `VentasCategoriaDto` | `CategoriaId`, `Nombre`, `Activa`, `EventosConVentas`, `Boletos`, `Ingresos`, `PorcentajeDelTotal` |
| `ArchivoGeneradoDto` | `NombreArchivo`, `TipoContenido` (`text/csv; charset=utf-8`), `Contenido` (`byte[]` con BOM) |

## Reglas de cálculo

| Regla | Origen |
|---|---|
| Ingresos = Σ `Boleto.PrecioPagado` (nunca el precio vigente) | FR-005, SC-002 |
| Cancelados fuera de vigentes y mostrados aparte | FR-006, research R3 |
| Σ ingresos de categorías = total de ingresos vigentes del mismo rango | SC-003 |
| Disponibles = capacidad − vendidos vigentes; ocupación = vendidos / capacidad | FR-003 |
| Borradores y eliminados nunca aparecen | Caso borde |
| Compras de usuarios desactivados cuentan normalmente | Caso borde |
| Porcentajes con 1 decimal, redondeo comercial | FR-010, research R6 |
