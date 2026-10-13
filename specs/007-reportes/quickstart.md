# Quickstart: Reportes Administrativos

Preparación y ejecución: [001/quickstart.md](../001-acceso-usuarios/quickstart.md). Las
compras demo (005 R9) cubren eventos vigentes, agotados, finalizados y cancelados.

## Escenarios de validación

| # | Escenario (spec) | Pasos | Resultado esperado |
|---|---|---|---|
| 1 | US1 (prueba independiente) | Admin → Reportes > Ocupación | Próximos por defecto; los vendidos de un evento coinciden con su mapa (005) |
| 2 | US1.2 | Desplegar un evento | Métricas por zona |
| 3 | US1.4 | Filtro Cancelados | Ocupación 0 % y "Boletos cancelados = N" |
| 4 | US2 / SC-002 | Ingresos con un rango que incluya solo algunas compras demo | El total coincide con la suma manual de los precios pagados |
| 5 | US2.3 | Cambiar el precio de una zona con ventas y regenerar | Los ingresos no cambian |
| 6 | US2.4 | Desde > Hasta | "La fecha inicial no puede ser posterior a la final" |
| 7 | US2.5 | Rango con el evento cancelado | Aparece en "Ingresos de eventos cancelados", fuera del total |
| 8 | US3 / SC-003 | Ventas por categoría con el mismo rango | Σ categorías = total del reporte de ingresos; fila "Eventos cancelados" aparte; categoría inactiva marcada |
| 9 | US4 / SC-004 | Descargar los 3 CSV y abrirlos en Excel (configuración regional en español) | Columnas separadas, tildes y "ñ" correctas, montos y porcentajes numéricos |
| 10 | US4.3 | CSV de un rango sin compras | Solo encabezados |
| 11 | Caso borde | Evento llamado `=SUMA(A1)` o con `;` y comillas | El CSV lo muestra como texto y sin romper columnas |
| 12 | FR-001 | Como Cliente, abrir `/reportes/ingresos/csv` | "Acceso denegado" |

## Pruebas automatizadas clave

- `UnitTests/Application/EscritorCsvPruebas`: BOM, `;`, escape de comillas y saltos,
  inyección de fórmulas, coma decimal y solo encabezados.
- `UnitTests/Application/ServicioReportesPruebas`: rango por defecto e inclusivo, separación
  de cancelados, porcentajes y redondeo, Σ categorías = total.
- `IntegrationTests/Persistencia/ReportesPruebas`: agregaciones traducidas a SQL; con 10.000
  boletos sembrados, cada reporte en menos de 3 s (SC-001).

## Estado de la validación (2026-10-07)

- `dotnet build` sin warnings y `dotnet test` en verde (479 pruebas), incluidas las de formato CSV
  (BOM, `;`, CRLF, comillas, inyección de fórmulas) y la de rendimiento con 100 eventos y
  10.000 boletos (cada reporte por debajo de 3 s).
- Escenario 9 validado a mano el 2026-10-12: los 3 CSV abren en Excel con configuración
  regional en español con columnas separadas, tildes correctas y montos numéricos (T035 cerrada).
