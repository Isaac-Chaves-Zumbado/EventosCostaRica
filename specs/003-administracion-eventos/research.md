# Research: Administración de Eventos y Categorías

**Feature**: `003-administracion-eventos` | **Fecha**: 2026-10-07

Base técnica en [001/research.md](../001-acceso-usuarios/research.md). Aquí van solo las
decisiones de esta feature.

## R1. Estados administrados frente a calculados (FR-007)

- **Decisión**: se persiste `EstadoAdministrado` (`Borrador`, `Publicado`, `Cancelado`) y el
  booleano `Eliminado` (borrado lógico). `Agotado` y `Finalizado` se **calculan** con
  `Evento.ObtenerEstado(ahora, boletosVendidos)`, con esta precedencia: Eliminado →
  Cancelado → Borrador → Finalizado (`FechaInicio <= ahora`) → Agotado
  (`vendidos >= capacidad`) → Publicado. En las consultas de listado se proyecta la misma
  expresión en SQL con `ahora` como parámetro.
- **Razón**: no se necesitan procesos en segundo plano (la spec pide que el cambio a
  Finalizado sea automático) y no hay estados desincronizados.
- **Alternativas**: un job que actualice estados (más infraestructura y riesgo de desfase).

## R2. Filas, zonas y validación de la distribución (FR-003, FR-004)

- **Decisión**: las filas se guardan como enteros 1–10 y se muestran como letras A–J
  (`FilaHelper`). `Evento.DefinirDistribucion(filas, asientosPorFila, zonas)` valida en Domain:
  1–10 filas y 1–10 asientos por fila; 1–4 zonas; nombre de zona obligatorio (1–50) y único en
  el evento sin distinguir mayúsculas ni tildes; precio entero entre 1 y 5.000.000;
  `FilaInicial <= FilaFinal`; cada fila cubierta exactamente una vez. Mensajes de la spec: "La
  fila C no pertenece a ninguna zona" y "Las zonas VIP y General se traslapan". La interfaz
  agrega o quita filas de zonas con Alpine.js y muestra una vista previa del mapa, pero la
  validación definitiva es la de Domain.
- **Razón**: una sola fuente de reglas, probada con unitarias.

## R3. Reglas de edición según ventas (FR-009 a FR-013, aclaración de reprogramación)

- **Decisión**: `Evento.Editar(datos, boletosVendidos, ahora)` aplica:
  - Finalizado o Cancelado → error "Este evento ya no puede modificarse".
  - Sin ventas: todo es editable, incluida la distribución (las zonas se reemplazan).
  - Con ventas: nombre, descripción, banner y categoría libres; fecha y lugar solo a futuro;
    precio de cada zona existente editable; filas, asientos por fila, rangos y nombres de zona
    bloqueados (si vienen distintos → error).
  - Si con ventas cambia la fecha o el lugar y `Reprogramado == false`: se guardan
    `FechaOriginal` y `LugarOriginal` y se marca `Reprogramado = true`. En reprogramaciones
    posteriores solo se actualizan la fecha y el lugar actuales.
  El conteo de boletos vendidos se lee dentro de una transacción inmediata (001/002 R3) para
  que una venta simultánea del primer boleto rechace el cambio de distribución (caso borde).
- **Razón**: las reglas viven en la entidad; la transacción serializa la edición con las
  compras (005).

## R4. Precio pagado y cambios de precio (FR-011)

- **Decisión**: `Zona.Precio` es el precio vigente; `Boleto.PrecioPagado` (005) copia el valor
  al confirmar. Cambiar el precio de una zona no toca boletos existentes.
- **Razón**: SC-002 (100 % de los boletos conservan su precio).

## R5. Nombre único por fecha (FR-005)

- **Decisión**: columnas `NombreNormalizado` (`NormalizadorTexto`, de 002) y `FechaDia`
  (`DateOnly` derivada de `FechaInicio`). Índice único filtrado
  `(NombreNormalizado, FechaDia) WHERE EstadoAdministrado <> 'Cancelado' AND Eliminado = 0`
  más la verificación previa en el servicio (mensaje claro). La violación del índice por
  carrera se traduce a 409.
- **Razón**: la constitución (III) pide validar duplicados antes de persistir y garantizarlos
  en la base.

## R6. Borrado lógico, cancelación y restauración (FR-014, aclaración de restauración)

- **Decisión**: Global Query Filter `!e.Eliminado` en `Evento`. Eliminar un borrador pone
  `Eliminado = true` y `FechaEliminacion = ahora`; eliminar un publicado (o agotado) pone
  `EstadoAdministrado = Cancelado` y `FechaCancelacion = ahora`; un evento finalizado no se
  cancela. Restaurar (solo desde el filtro "Eliminados", con `IgnoreQueryFilters`) devuelve a
  Borrador si el nombre no choca en esa fecha. Los boletos nunca se borran; su estado "Evento
  cancelado" se deriva del evento (ver 005).
- **Razón**: la constitución (III) exige borrado lógico con filtro global y conservar el
  historial.

## R7. Banners (FR-015, constitución "Archivos")

- **Decisión**: `IAlmacenamientoArchivos` (Application) con `GuardarBannerAsync(ArchivoDto, ct)`
  → `Resultado<string>` (ruta relativa) y `EliminarAsync(ruta, ct)`.
  `AlmacenamientoArchivosLocal` (Infrastructure) guarda en `wwwroot/uploads/eventos/{guid}.{ext}`,
  valida la extensión (jpg, jpeg, png, webp), el tipo de contenido, la **firma de bytes**
  (`FF D8 FF`, `89 50 4E 47`, `RIFF....WEBP`) y el tamaño ≤ 2 MB (opción `Banners:TamanoMaximoBytes`).
  `[RequestSizeLimit(3 MB)]` en las acciones de carga. Al reemplazar un banner, el archivo
  anterior se elimina después de confirmar el guardado. `uploads/` está ignorado por Git; los
  banners demo viven en `wwwroot/img/demo/` y se copian al sembrar. Si un archivo falta, la
  vista usa `img/banner-generico.webp`.
- **Razón**: nombre GUID (sin colisiones ni rutas inyectadas) y validación real del contenido,
  no solo de la extensión.
- **Alternativas**: guardar en BD como BLOB (la constitución fija el sistema de archivos).

## R8. Listado administrativo (FR-016, US3)

- **Decisión**: proyección `AsNoTracking` a `EventoAdminListadoDto` con
  `Vendidos = COUNT(boletos)` mediante subconsulta, `Capacidad = Filas * AsientosPorFila` y el
  estado calculado. Filtros por estado (Borrador, Publicado, Agotado, Finalizado, Cancelado,
  Eliminados), categoría y texto sobre `BusquedaNormalizada` (nombre + lugar). Orden por
  `FechaInicio` descendente; 10 por página; la página fuera de rango se ajusta (002 R2).
- **Razón**: una sola consulta SQL por página.

## R9. Categorías (FR-017, FR-018)

- **Decisión**: `Categoria` con `Nombre` (2–50), `NombreNormalizado` (índice único) y `Activa`.
  Eliminar solo si no tiene eventos, contando también los eliminados (`IgnoreQueryFilters`); la
  FK `Evento → Categoria` es `Restrict`. Al crear o editar un evento, el selector ofrece las
  activas más la actual del evento aunque esté inactiva.
- **Razón**: integridad referencial y regla de la spec.

## R10. Confirmaciones con impacto (FR-019)

- **Decisión**: `ObtenerImpactoAsync(id)` devuelve la acción resultante (Eliminar borrador,
  Cancelar o Despublicar) y los boletos afectados; el modal de daisyUI la muestra antes del
  POST.

## R11. Semilla de demostración (001 R13)

- **Decisión**: con `DatosDemo.Habilitado`, se crean 4 categorías (Concierto, Deportes,
  Teatro, Familiar; una inactiva) y 8 eventos: 2 borradores (uno con fecha pasada), 3
  publicados futuros (uno reprogramado), 1 que quedará agotado con las compras de 005, 1
  finalizado y 1 cancelado. Se usan los métodos de Domain pasando un `ahora` anterior para
  los eventos pasados.
