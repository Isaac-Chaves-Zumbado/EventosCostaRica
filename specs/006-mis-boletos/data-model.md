# Data Model: Mis Boletos

**Feature**: `006-mis-boletos` | **Fecha**: 2026-10-07

No crea entidades ni tablas: consulta `Compra` y `Boleto` (005), `Evento` y `Zona` (003). Usa
el índice `Compras (CompradorId)` de 005.

## Enumeraciones de Application

| Tipo | Valores |
|---|---|
| `PestanaMisBoletos` | `Proximos`, `Pasados` |
| `EstadoEventoComprado` | `Vigente`, `Reprogramado`, `Finalizado`, `EventoCancelado` (precedencia en research R3) |

## DTOs de Application (MisBoletos)

| DTO | Campos |
|---|---|
| `FiltroMisBoletosDto` | `Pestana` (por defecto `Proximos`), `Pagina` (≥ 1) |
| `MisBoletosDto` | `Pestana`, `Eventos` (`ResultadoPaginado<EventoConBoletosDto>`), `TieneCompras` (para "Aún no tienes boletos") |
| `EventoConBoletosDto` | `EventoId`, `Nombre`, `RutaBanner`, `FechaInicio`, `Lugar`, `Estado`, `FechaOriginal?`, `LugarOriginal?`, `CantidadBoletos`, `Boletos`, `Compras` |
| `BoletoDto` | `Asiento` ("A-5"), `Zona`, `PrecioPagado` |
| `CompraResumenDto` | `Codigo`, `FechaCompra`, `Asientos` (lista), `Total` |

## Reglas de lectura

| Regla | Origen |
|---|---|
| Solo compras con `CompradorId` = usuario de la sesión | FR-001, FR-006 |
| Boletos agrupados por evento, juntando todas las compras del usuario | US1.2 |
| Pestaña según `FechaInicio` vigente; cancelados futuros en Próximos | FR-003, aclaración |
| Siempre `PrecioPagado`, nunca el precio vigente | FR-007 |
| 10 eventos por página en cada pestaña | FR-008 |
