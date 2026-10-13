# Quickstart: Cartelera y Detalle de Evento

Preparación y ejecución: [001/quickstart.md](../001-acceso-usuarios/quickstart.md). Requiere
los datos demo de 003 (y las compras de 005 para el evento agotado).

## Escenarios de validación

| # | Escenario (spec) | Pasos | Resultado esperado |
|---|---|---|---|
| 1 | US1 / SC-004 | Sin sesión, abrir `/` | Solo publicados futuros (incluido el agotado), por fecha ascendente; ningún borrador ni cancelado |
| 2 | US1.2 | Revisar una tarjeta | Banner, nombre, fecha "sáb 14/11/2026, 8:00 p. m.", lugar, categoría, "Desde ₡10.000", insignias |
| 3 | US1.3 | Con más de 12 eventos | Paginación de 12 |
| 4 | US2 | Buscar "nacional" + categoría Concierto y luego página 2 | Filtros conservados en la URL |
| 5 | US2.2 | Abrir el selector de categorías | Solo categorías con eventos próximos |
| 6 | US3.1 | Abrir un evento con ventas parciales | Zonas con precio y disponibles por zona; total disponible/capacidad |
| 7 | US3.3 / SC-003 | Abrir el evento agotado | "Agotado", sin botón de compra |
| 8 | US3.4 | Visitante → "Comprar boletos" → Registrarse | Tras registrarse vuelve a la compra de ese evento |
| 9 | US3.5 | Abrir el evento reprogramado | "Reprogramado" con fecha y lugar originales |
| 10 | US3.6 | Abrir `/eventos/{id}` de un cancelado | Solo lectura, "Cancelado", sin compra |
| 11 | Caso borde | `/eventos/{id}` de un borrador como visitante y como admin | Visitante: "Evento no disponible"; admin: vista previa |
| 12 | Caso borde | Borrar el archivo de un banner | Se muestra la imagen genérica |

## Pruebas automatizadas clave

- `UnitTests/Application/FormatoCostaRicaPruebas`: cadenas exactas de fecha y colones.
- `UnitTests/Application/ServicioCarteleraPruebas`: visibilidad por estado y rol (R4).
- `IntegrationTests/Persistencia/CarteleraPruebas`: filtros traducidos a SQL, exclusión de
  borradores, cancelados, eliminados y pasados, `PrecioDesde` y `Agotado`.
- `IntegrationTests/Persistencia/CarteleraFiltrosPruebas`: texto sin tildes en nombre y lugar,
  comodines escapados, recorte a 100, categoría y selector solo con categorías con próximos.
- `IntegrationTests/Web/DetalleEventoPruebas`: disponibles por zona, reprogramado, cancelado,
  borrador como visitante (404 "Evento no disponible") y como admin (vista previa).

## Rendimiento medido (SC-002, T026)

`IntegrationTests/Web/CarteleraRendimientoPruebas` siembra 100 eventos publicados y mide una
solicitud ya calentada a `/`, a `/?texto=lugar%203&pagina=2` y a `/eventos/{id}`. Cada una debe
responder en menos de 2 s. Resultado del 2026-10-07 (SQLite en memoria, equipo de desarrollo):
las tres pasan. La prueba completa (siembra + calentamiento + medición) tardó 2,2 s, 0,5 s y
0,3 s respectivamente; la solicitud medida es una fracción de ese tiempo.
