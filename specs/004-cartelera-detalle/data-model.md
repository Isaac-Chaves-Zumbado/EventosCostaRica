# Data Model: Cartelera y Detalle de Evento

**Feature**: `004-cartelera-detalle` | **Fecha**: 2026-10-07

No crea entidades ni tablas: consulta `Evento`, `Zona` y `Categoria` (spec 003) y cuenta
`Boleto` (spec 005). Solo define modelos de lectura.

## DTOs de Application (Cartelera)

| DTO | Campos |
|---|---|
| `FiltroCarteleraDto` | `Texto?` (se recorta a 100), `CategoriaId?`, `Pagina` (≥ 1) |
| `EventoTarjetaDto` | `Id`, `Nombre`, `FechaInicio`, `Lugar`, `Categoria`, `RutaBanner`, `PrecioDesde`, `Agotado`, `Reprogramado` |
| `CategoriaOpcionDto` | `Id`, `Nombre` |
| `CarteleraDto` | `Eventos` (`ResultadoPaginado<EventoTarjetaDto>`), `Categorias` (`IReadOnlyList<CategoriaOpcionDto>`, solo con eventos próximos), `Filtro` |
| `EventoDetallePublicoDto` | `Id`, `Nombre`, `Descripcion`, `Categoria`, `FechaInicio`, `Lugar`, `RutaBanner`, `Estado` (`EstadoEvento`), `Reprogramado`, `FechaOriginal?`, `LugarOriginal?`, `Zonas`, `Disponibles`, `Capacidad`, `AdmiteVentas`, `EsVistaPrevia` |
| `ZonaDisponibilidadDto` | `Nombre`, `FilaInicial`, `FilaFinal` (se muestran como "A–B"), `Precio`, `Disponibles`, `Capacidad` |

## Reglas de lectura

| Regla | Origen |
|---|---|
| Cartelera: `Publicado`, no eliminado, `FechaInicio > ahora` (incluye agotados) | FR-002 |
| `PrecioDesde` = menor `Zona.Precio` vigente | FR-003 |
| `Agotado` = boletos ≥ `Filas * AsientosPorFila` | 003 R1 |
| `AdmiteVentas` = `Evento.AdmiteVentas(ahora, vendidos)` | 003 data-model |
| Capacidad de zona = (`FilaFinal - FilaInicial + 1`) × `AsientosPorFila` | 003 data-model |
| Visibilidad por estado y rol | research R4 |
