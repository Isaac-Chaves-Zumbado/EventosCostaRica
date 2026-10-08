# Data Model: Compra de Boletos

**Feature**: `005-compra-asientos` | **Fecha**: 2026-10-07

## Objeto de valor `PosicionAsiento` (Domain/Compras)

`readonly record struct PosicionAsiento(int Fila, int Numero)`. `ToString()` → `"B-4"` (fila
como letra A–J). `static Resultado<PosicionAsiento> Parsear(string)`.

## Entidad `Compra` (Domain/Compras), raíz del agregado

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | `int` | Identidad |
| `Codigo` | `string` (12) | `ECR-` + 8 de `23456789ABCDEFGHJKMNPQRSTUVWXYZ`; **único** |
| `CompradorId` | `Guid` | FK → `AspNetUsers` (Restrict; los usuarios no se borran) |
| `EventoId` | `int` | FK → `Eventos` (Restrict) |
| `FechaCompra` | `DateTime` | Hora de Costa Rica |
| `Total` | `int` | Suma de `PrecioPagado` de sus boletos (SC-003) |
| `TokenIdempotencia` | `Guid` | Único junto con `CompradorId` |
| `Boletos` | `List<Boleto>` | ≥ 1 |
| `Evento` | `Evento` | Navegación de solo lectura (para `ProjectTo` del comprobante y Mis boletos) |

**Método de creación (reglas)**:

`static Resultado<Compra> Crear(Evento evento, Guid compradorId, IReadOnlyCollection<PosicionAsiento> asientos, IReadOnlySet<PosicionAsiento> vendidos, string codigo, Guid token, DateTime ahora)`

| Regla | Error |
|---|---|
| Al menos un asiento, sin repetidos | "Selecciona al menos un asiento" / "Asiento repetido" |
| `evento.AdmiteVentas(ahora, vendidos.Count)` | "El evento ya no está disponible" / "La venta de este evento está cerrada" / "Evento agotado" |
| Cada asiento dentro de `Filas × AsientosPorFila` | "El asiento K-11 no existe en este evento" |
| Ningún asiento en `vendidos` | "Estos asientos ya no están disponibles: …" |
| Por cada asiento: zona = la que contiene su fila; `PrecioPagado` = precio vigente de esa zona | — |
| `Total` = Σ `PrecioPagado` | — |

## Entidad `Boleto` (Domain/Compras)

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | `int` | Identidad |
| `CompraId` | `int` | FK → `Compras` (Restrict) |
| `EventoId` | `int` | FK → `Eventos`; copia de la compra, para el índice único |
| `ZonaId` | `int` | FK → `Zonas` (Restrict: una zona con boletos no se borra) |
| `Zona` | `Zona` | Navegación de solo lectura (nombre de zona en proyecciones) |
| `Fila` | `int` | 1–10 |
| `Numero` | `int` | 1–10 |
| `PrecioPagado` | `int` | Precio de la zona al confirmar; nunca cambia (003 R4) |

**Estado derivado** (no se guarda): `Activo`, o `EventoCancelado` si
`Evento.EstadoAdministrado == Cancelado` (research R8).

## Índices y restricciones (migración `AgregarComprasYBoletos`)

| Tabla | Índice / restricción | Propósito |
|---|---|---|
| `Boletos` | **UNIQUE (`EventoId`, `Fila`, `Numero`)** | Un asiento, un boleto (constitución III) |
| `Boletos` | INDEX (`CompraId`), INDEX (`ZonaId`) | Comprobante y reportes por zona |
| `Compras` | UNIQUE (`Codigo`) | Código único |
| `Compras` | UNIQUE (`CompradorId`, `TokenIdempotencia`) | Idempotencia (FR-014) |
| `Compras` | INDEX (`CompradorId`), INDEX (`EventoId`), INDEX (`FechaCompra`) | Mis boletos (006) y reportes (007) |

## DTOs de Application (Compras)

| DTO | Campos |
|---|---|
| `MapaAsientosDto` | `EventoId`, `Nombre`, `FechaInicio`, `Lugar`, `Filas`, `AsientosPorFila`, `Zonas` (`ZonaMapaDto`: id, nombre, filas, precio, color), `Vendidos` (`IReadOnlyList<string>`), `AdmiteVentas`, `Mensaje?` |
| `DisponibilidadDto` | `AdmiteVentas`, `Mensaje?`, `Vendidos` |
| `SeleccionAsientosDto` | `EventoId`, `Asientos` (`IReadOnlyList<string>`) |
| `ResumenCompraDto` | `EventoId`, evento (nombre, fecha, lugar), `Lineas` (`LineaResumenDto`: asiento, zona, precio), `Cantidad`, `Total`, `PreciosZona` (zonaId → precio), `TokenCompra` |
| `ConfirmarCompraDto` | `EventoId`, `Asientos`, `PreciosZonaMostrados` (zonaId → precio), `TokenCompra` |
| `ConflictoCompraDto` | `Tipo` (`AsientosNoDisponibles` o `PreciosCambiados`), `AsientosNoDisponibles`, `SeleccionRestante`, `ResumenActualizado?` |
| `CompraConfirmadaDto` | `Codigo` |
| `ComprobanteDto` | `Codigo`, `FechaCompra`, evento (nombre, fecha, lugar, estado), `Boletos` (asiento, zona, precio pagado), `Total` |
