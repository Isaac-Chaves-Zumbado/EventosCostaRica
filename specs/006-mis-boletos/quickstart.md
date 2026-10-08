# Quickstart: Mis Boletos

Preparación y ejecución: [001/quickstart.md](../001-acceso-usuarios/quickstart.md). Los
clientes demo tienen compras en eventos futuros, reprogramados, finalizados y cancelados
(005 R9).

## Escenarios de validación

| # | Escenario (spec) | Pasos | Resultado esperado |
|---|---|---|---|
| 1 | US1 (prueba independiente) | Cliente demo → Mis boletos | Próximos: una tarjeta por evento con nombre, fecha, lugar y todos sus asientos |
| 2 | US1.2 | Evento comprado en dos compras | Una sola tarjeta con los asientos de ambas |
| 3 | US1.3 | Cliente recién registrado | "Aún no tienes boletos" con enlace a la cartelera |
| 4 | US1.4 / SC-003 | Abrir `/compras/{codigo}` de otro cliente | "Compra no encontrada" |
| 5 | US1.5 | Clic en el nombre o el banner | Abre `/eventos/{id}` |
| 6 | US2.1 | Admin reprograma un evento con ventas | La tarjeta muestra "Reprogramado" con lo nuevo destacado y lo original como referencia |
| 7 | US2.2 + aclaración | Admin cancela un evento futuro | Sigue en Próximos con "Evento cancelado"; boletos intactos |
| 8 | US3 | Pestaña Pasados | Finalizados y cancelados ya ocurridos, del más reciente al más antiguo |
| 9 | US3.2 | Llega la hora de un evento y se recarga | Pasa de Próximos a Pasados |
| 10 | US4 | Desplegar compras y abrir un comprobante | Código, fecha, asientos y total |
| 11 | FR-007 | Admin cambia el precio de una zona ya comprada | La tarjeta sigue mostrando el precio pagado |

## Pruebas automatizadas clave

- `UnitTests/Application/ServicioMisBoletosPruebas`: precedencia de estados y pestaña por
  defecto.
- `IntegrationTests/Persistencia/MisBoletosPruebas`: agrupación por evento, paginación de
  eventos (no de boletos), pestañas por fecha con cancelados futuros en Próximos y aislamiento
  por comprador.
