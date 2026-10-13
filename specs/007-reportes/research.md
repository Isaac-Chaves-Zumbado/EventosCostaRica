# Research: Reportes Administrativos

**Feature**: `007-reportes` | **Fecha**: 2026-10-07

Base técnica en [001/research.md](../001-acceso-usuarios/research.md); datos de 003 y 005.

## R1. Agregaciones en SQL (FR-003, FR-004, FR-007, SC-001)

- **Decisión**: `IRepositorioReportes` ejecuta, con `AsNoTracking`, una consulta agregada por
  reporte (`GROUP BY EventoId, ZonaId` o `GROUP BY CategoriaId`) con `COUNT` y `SUM(PrecioPagado)`.
  La composición evento → zonas y los porcentajes se calculan en memoria sobre el resultado
  agregado (cientos de filas como máximo). Se usan los índices `Compras (FechaCompra)`,
  `Boletos (CompraId)` y `Boletos (ZonaId)` de 005.
- **Razón**: con 100 eventos y 10.000 boletos, la base devuelve unas 400 filas agregadas en
  milisegundos (SC-001 pide menos de 3 s).
- **Alternativas**: cargar boletos y agrupar en memoria (10.000 filas por petición); vistas
  SQL (no gestionadas por las migraciones de EF con la misma facilidad).

## R2. Rango de fechas de compra (FR-004, FR-009, Assumptions)

- **Decisión**: `Desde` y `Hasta` son fechas (`DateOnly`) en hora de Costa Rica, **ambas
  inclusivas**. Se consulta `FechaCompra >= Desde 00:00` y `FechaCompra < (Hasta + 1 día) 00:00`.
  Por defecto: `Hasta = hoy` y `Desde = hoy - 29 días` (30 días contando hoy). Si
  `Desde > Hasta` → 400 "La fecha inicial no puede ser posterior a la final". Un rango mayor a
  366 días se permite con el aviso "El reporte puede tardar más".
- **Razón**: resuelve la ambigüedad diferida en la clarificación (inclusividad y zona horaria)
  de forma intuitiva para el administrador.

## R3. Eventos cancelados (FR-006, aclaración de categorías)

- **Decisión**:
  - Ocupación: un evento cancelado muestra `Vendidos vigentes = 0`, `Ocupación = 0 %` y la
    columna "Boletos cancelados = N".
  - Ingresos: sección aparte "Ingresos de eventos cancelados" con su subtotal, fuera del total
    vigente.
  - Ventas por categoría: las categorías suman solo lo vigente; una fila final "Eventos
    cancelados" lleva boletos e ingresos y no participa en los porcentajes.

  El total de ingresos vigentes es igual a la suma de las categorías (SC-003).
- **Razón**: aplica la spec y la aclaración; los totales cuadran entre reportes.

## R4. Filtros de ocupación (US1.3)

- **Decisión**: estados `Proximos` (publicados o agotados con fecha futura; por defecto),
  `Finalizados`, `Cancelados` y `Todos` (los tres anteriores). Nunca se incluyen borradores ni
  eliminados. Orden por `FechaInicio` ascendente. Sin paginación: con 100 eventos la tabla es
  manejable y el CSV debe tener las mismas filas.
- **Razón**: la spec no pide paginar y así el CSV coincide 1:1 con la pantalla.

## R5. CSV compatible con Excel en español (FR-008, aclaración)

- **Decisión**: `EscritorCsv` propio en `Application/Reportes`, sin dependencias externas:
  - Separador `;`, fin de línea `\r\n`, UTF-8 **con BOM**.
  - Campos con `;`, `"`, `\r` o `\n` entre comillas dobles, con las comillas internas
    duplicadas.
  - Montos enteros sin símbolo ni separador de miles (`25000`); porcentajes con coma decimal y
    un decimal (`45,5`); fechas `yyyy-MM-dd` (y `yyyy-MM-dd HH:mm` para la fecha del evento).
  - **Inyección de fórmulas**: un texto que empiece con `=`, `+`, `-`, `@`, tabulador o retorno
    se prefija con `'`.
  - Nombre: `{reporte}_{yyyy-MM-dd}.csv` (`ocupacion`, `ingresos`, `ventas-por-categoria`).
    Respuesta `text/csv; charset=utf-8` con `Content-Disposition: attachment`.
  - Sin datos → solo encabezados.
- **Razón**: unas 60 líneas de código probadas contra los casos de la spec. CsvHelper
  agregaría una dependencia para algo que no la necesita.
- **Alternativas**: CsvHelper (válido; descartado por simplicidad y control total del formato).

## R6. Porcentajes (FR-010)

- **Decisión**: `decimal` con `Math.Round(valor, 1, MidpointRounding.AwayFromZero)`. Si la
  capacidad o el total es 0, el porcentaje es 0. En pantalla: `45,5 %` con `FormatoCostaRica`
  (004 R3); en CSV: `45,5`.
- **Razón**: redondeo comercial y sin división por cero.

## R7. Presentación (Assumptions)

- **Decisión**: tablas `table` de daisyUI con filas desplegables (`collapse`) para el detalle
  por zona y barras `progress` para la ocupación. No se agregan gráficos ni librerías de
  gráficos.
- **Razón**: la spec dice que las tablas bastan.
