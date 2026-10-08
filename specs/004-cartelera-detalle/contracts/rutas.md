# Contrato de rutas (MVC): Cartelera y Detalle

Controlador `CarteleraController`, accesible a visitantes, Clientes y Administradores
(`[AllowAnonymous]`, FR-001).

| Acción | Verbo | Ruta | Modelo | Resultado |
|---|---|---|---|---|
| `Index` | GET | `/?texto=&categoriaId=&pagina=` | `CarteleraDto` | Tarjetas de 12 por página; sin eventos → "No hay eventos próximos por ahora"; sin coincidencias → "No se encontraron eventos" con "Limpiar filtros" |
| `Detalle` | GET | `/eventos/{id:int}` | `EventoDetallePublicoDto` | 200 con las insignias de research R4; botón "Comprar boletos" → `/compras/eventos/{id}` solo si `AdmiteVentas`; 404 "Evento no disponible" |

`/compras/eventos/{id}` pertenece a la spec 005 y exige sesión: el visitante va a
`/cuenta/iniciar-sesion?returnUrl=/compras/eventos/{id}`.
