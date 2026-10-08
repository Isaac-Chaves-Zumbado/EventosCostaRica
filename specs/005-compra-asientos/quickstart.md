# Quickstart: Compra de Boletos

Preparación y ejecución: [001/quickstart.md](../001-acceso-usuarios/quickstart.md). Requiere
los eventos demo de 003; las compras demo de esta feature dejan un evento agotado y otros con
ventas parciales.

## Escenarios de validación

| # | Escenario (spec) | Pasos | Resultado esperado |
|---|---|---|---|
| 1 | US1 (prueba independiente) | Abrir la compra de un evento con ventas parciales y seleccionar 3 asientos de 2 zonas | Total = suma de los precios; vendidos no seleccionables |
| 2 | US1.4 | Sin selección | "Continuar" deshabilitado |
| 3 | US1.5 / FR-015 | Recorrer el mapa con Tab y un lector de pantalla | "Fila A, asiento 5, zona VIP, ₡25.000, disponible" |
| 4 | US1.6 / FR-016 | Mapa abierto en dos navegadores; comprar en uno un asiento seleccionado en el otro | En 15 s o menos aparece vendido en el otro y se quita con aviso |
| 5 | US2 | Confirmar 2 asientos | Comprobante `ECR-XXXXXXXX` con evento, fecha, asientos y total; en otro navegador aparecen vendidos |
| 6 | US2.5 | Comprar los últimos asientos | El evento pasa a "Agotado" en la cartelera y en el detalle |
| 7 | US3.2 | Dos usuarios con B-4 y B-5 seleccionados; confirma A y luego B | B ve "Estos asientos ya no están disponibles: B-4, B-5"; vuelve al mapa con el resto seleccionado |
| 8 | US3.3 | Con el resumen abierto, el admin cambia el precio de la zona | Al confirmar se ve el resumen con el nuevo total y se pide confirmar otra vez |
| 9 | FR-014 | Doble clic en "Confirmar" o reenviar el formulario (F5 en el POST) | Una sola compra |
| 10 | US4.1 | Comprar en un evento cuya hora ya llegó | "La venta de este evento está cerrada" |
| 11 | Caso borde | Manipular el POST con `asientos=K-11` | Rechazado sin registrar nada |
| 12 | SC-005 | Vista móvil de 360 px | El mapa 10×10 cabe sin desplazamiento horizontal |

## Pruebas automatizadas clave

- `UnitTests/Domain/CompraPruebas`: zona y precio por fila, total, asientos fuera de rango,
  repetidos, vendidos y estados que no admiten venta.
- `UnitTests/Application/ServicioComprasPruebas`: orden de validaciones (research R2),
  idempotencia y reintento ante colisión de código (con `IGeneradorCodigoCompra` sustituido).
- `IntegrationTests/Persistencia/UnicidadAsientosPruebas`: insertar dos boletos del mismo
  asiento viola el índice único (exigida por la constitución).
- `IntegrationTests/Persistencia/CompraConcurrentePruebas`: 10 tareas confirman el mismo
  asiento sobre SQLite en archivo temporal → exactamente 1 boleto (SC-002; exigida por la
  constitución).
- `IntegrationTests/Web/ComprasPruebas` (`WebApplicationFactory`): PRG al comprobante,
  comprobante ajeno → 404 y JSON de disponibilidad.
