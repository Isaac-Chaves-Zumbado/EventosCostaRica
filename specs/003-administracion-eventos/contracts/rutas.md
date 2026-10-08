# Contrato de rutas (MVC): Administración de Eventos y Categorías

Controladores `AdminEventosController` y `AdminCategoriasController` con
`[Authorize(Policy = "SoloAdministrador")]`. Todo `POST` lleva antiforgery. Los formularios
de evento usan `multipart/form-data` con `[RequestSizeLimit(3_145_728)]`.

## Eventos

| Acción | Verbo | Ruta | Modelo | Resultado |
|---|---|---|---|---|
| `Index` | GET | `/admin/eventos?texto=&estado=&categoriaId=&pagina=` | `ListadoEventosAdminViewModel` | Tabla de 10 con miniatura, estado y vendidos/capacidad; orden por fecha descendente |
| `Detalle` | GET | `/admin/eventos/{id:int}` | `EventoAdminDetalleDto` | Datos, zonas con precio y vendidos por zona; 404 |
| `Crear` | GET | `/admin/eventos/crear` | `EventoFormularioViewModel` | 10×10 con zona "General" A–J por defecto |
| `Crear` | POST | `/admin/eventos/crear` | `EventoFormularioViewModel` + `IFormFile? Banner` | 200 → detalle con "Evento creado"; 400 (campos, zonas, fecha pasada, banner inválido); 409 nombre en la fecha |
| `Editar` | GET | `/admin/eventos/{id:int}/editar` | `EventoFormularioViewModel` | Campos bloqueados según ventas; solo lectura si está finalizado o cancelado; 404 |
| `Editar` | POST | `/admin/eventos/{id:int}/editar` | `EventoFormularioViewModel` + `IFormFile? Banner` | 200 "Evento actualizado" (marca Reprogramado si aplica); 400 (incluye cambios de distribución con ventas, "Este evento ya no puede modificarse"); 404; 409 |
| `Publicar` | POST | `/admin/eventos/{id:int}/publicar` | — | 200 "Evento publicado"; 400 sin banner o fecha pasada; 404 |
| `Despublicar` | POST | `/admin/eventos/{id:int}/despublicar` | — | 200; 400 con ventas; 404 |
| `ConfirmarEliminacion` | GET | `/admin/eventos/{id:int}/eliminar` | `ImpactoAccionDto` | Página o modal con la acción resultante y los boletos afectados |
| `Eliminar` | POST | `/admin/eventos/{id:int}/eliminar` | — | 200 "Evento eliminado" (borrador) o "Evento cancelado"; 400 finalizado; 404 |
| `Restaurar` | POST | `/admin/eventos/{id:int}/restaurar` | — | 200 "Evento restaurado"; 400 no eliminado; 404; 409 nombre en la fecha |

## Categorías

| Acción | Verbo | Ruta | Modelo | Resultado |
|---|---|---|---|---|
| `Index` | GET | `/admin/categorias` | `IReadOnlyList<CategoriaDto>` | Lista con estado y cantidad de eventos |
| `Crear` | POST | `/admin/categorias` | `CategoriaFormularioDto` | 200; 400; 409 "Ya existe una categoría con ese nombre" |
| `Renombrar` | POST | `/admin/categorias/{id:int}/renombrar` | `CategoriaFormularioDto` | 200; 400; 404; 409 |
| `Desactivar` | POST | `/admin/categorias/{id:int}/desactivar` | — | 200; 404 |
| `Reactivar` | POST | `/admin/categorias/{id:int}/reactivar` | — | 200; 404 |
| `Eliminar` | POST | `/admin/categorias/{id:int}/eliminar` | — | 200; 400 "La categoría tiene eventos; solo puede desactivarse" (ofrece desactivar); 404 |
