# Contrato de rutas (MVC): Mis Boletos

Controlador `MisBoletosController` con `[Authorize(Policy = "UsuarioAutenticado")]`.

| Acción | Verbo | Ruta | Modelo | Resultado |
|---|---|---|---|---|
| `Index` | GET | `/mis-boletos?pestana=proximos\|pasados&pagina=` | `MisBoletosDto` | Pestañas con tarjetas por evento (10 por página); sin compras → "Aún no tienes boletos" con enlace a la cartelera; pestaña vacía → "No tienes eventos en esta pestaña" |

Enlaces desde cada tarjeta:

| Destino | Ruta | Spec |
|---|---|---|
| Detalle público del evento | `/eventos/{id}` | 004 (FR-009 de 006) |
| Comprobante de una compra | `/compras/{codigo}` | 005 (404 si es ajeno) |
