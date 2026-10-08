# Quickstart: Administración de Eventos y Categorías

Preparación y ejecución: [001/quickstart.md](../001-acceso-usuarios/quickstart.md). Con datos
demo habilitados existen 4 categorías y 8 eventos en todos los estados (research R11).

## Escenarios de validación

| # | Escenario (spec) | Pasos | Resultado esperado |
|---|---|---|---|
| 1 | US1 (prueba independiente) | Crear un evento 8×10 con VIP (A–B, ₡25.000) y General (C–H, ₡10.000) | Queda en Borrador; no aparece en `/` |
| 2 | US1.2 | Abrir "Nuevo evento" | 10×10 con la zona "General" A–J |
| 3 | US1.3 / SC-004 | Zonas A–B y D–J | "La fila C no pertenece a ninguna zona" |
| 4 | US1.3 | Zonas A–C y C–J | "Las zonas VIP y General se traslapan" |
| 5 | US1.4 | Mismo nombre ("CONCIERTO x" con tilde distinta) y misma fecha que otro evento | "Ya existe un evento con ese nombre en esa fecha" |
| 6 | US2.2 | Publicar un borrador sin banner | "Agrega un banner antes de publicar" |
| 7 | FR-015 | Subir un `.exe` renombrado a `.png` o un JPG de 3 MB | Rechazado con mensaje claro |
| 8 | US4.2 / US4.3 | En un evento con ventas, cambiar descripción y precio de VIP | Distribución bloqueada; los boletos existentes conservan su precio |
| 9 | US4.4 + aclaración | Cambiar la fecha dos veces en un evento con ventas | "Reprogramado"; los originales son los de antes del primer cambio |
| 10 | US5.2 / US5.3 | Eliminar un evento publicado con ventas | El modal indica N boletos; queda Cancelado y sale de la cartelera |
| 11 | US5.5 / US5.6 | Filtro "Eliminados" → Restaurar | Vuelve a Borrador; si el nombre choca, error y sigue eliminado |
| 12 | US6 | Crear "Comedia", usarla, intentar eliminarla, desactivarla | Ofrece desactivar; no aparece en eventos nuevos y el evento la conserva |
| 13 | Caso borde | Evento publicado cuya hora pasa | Se muestra Finalizado sin intervención |

## Pruebas automatizadas clave

- `UnitTests/Domain/EventoDistribucionPruebas`: cobertura, traslape, límites 1/10, 4 zonas,
  precios.
- `UnitTests/Domain/EventoEdicionPruebas`: bloqueos con ventas, primera reprogramación,
  solo lectura, transiciones Publicar, Despublicar, Eliminar y Restaurar, y precedencia de
  `ObtenerEstado`.
- `UnitTests/Application/ServicioAdministracionEventosPruebas`: códigos y eliminación del
  banner anterior.
- `IntegrationTests/Persistencia/EventosPruebas`: filtro de borrado lógico, índice único
  filtrado nombre+fecha (cancelados y eliminados no chocan) y FK `Restrict` de categoría.
- `IntegrationTests/Infraestructura/AlmacenamientoArchivosPruebas`: firmas de bytes y límite de
  tamaño.
