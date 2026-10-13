# Research: Cartelera y Detalle de Evento

**Feature**: `004-cartelera-detalle` | **Fecha**: 2026-10-07

Base técnica en [001/research.md](../001-acceso-usuarios/research.md); entidades y estados en
[003/data-model.md](../003-administracion-eventos/data-model.md).

## R1. Consulta de cartelera (FR-002, FR-003, SC-002)

- **Decisión** (001 R19): el repositorio de lectura `IRepositorioCartelera` filtra con
  `EstadoAdministrado == Publicado`, `!Eliminado` (filtro global) y `FechaInicio > ahora`, ordena
  por `FechaInicio` ascendente, pagina de 12 en 12 (la página fuera de rango se ajusta, 002 R2) y
  proyecta con `ProjectTo<EventoTarjetaDto>` (perfil `PerfilMapeoCartelera`, con
  `PrecioDesde = Zonas.Min(z => z.Precio)` traducido a SQL). Los vendidos de los ≤ 12 eventos
  se obtienen con `IConsultaVentas.ContarPorEventosAsync(ids)` y `Agotado = vendidos >= Filas *
  AsientosPorFila`. Usa el índice (`EstadoAdministrado`, `Eliminado`, `FechaInicio`) de 003.
- **Razón**: dos consultas acotadas por página, sin cargar entidades; con 100 eventos
  responde en milisegundos (SC-002 pide menos de 2 s).

## R2. Búsqueda y filtro de categoría (FR-004, US2)

- **Decisión**: el texto se recorta a 100 caracteres, se normaliza (`NormalizadorTexto`) y se
  busca con `LIKE` en `Eventos.BusquedaNormalizada` (nombre + lugar), escapando comodines. El
  selector de categorías ofrece solo las que tienen eventos próximos (consulta `DISTINCT` con
  las mismas condiciones de R1). Los filtros viajan en la URL (GET), así que se conservan al
  paginar y al compartir la dirección.
- **Razón**: reutiliza la columna de 003; URL compartible (US2.4).

## R3. Formatos de Costa Rica (FR-009)

- **Decisión**: helper `FormatoCostaRica` en `Application/Comun` (sin dependencias de MVC; lo usan las vistas y el CSV de 007):
  - `Fecha(DateTime)` → `"sáb 14/11/2026, 8:00 p. m."` con cultura `es-CR` y formato
    `ddd dd/MM/yyyy, h:mm tt`, quitando el punto final de la abreviatura del día si la cultura
    lo incluye.
  - `Colones(int)` → `"₡25.000"` con `NumberGroupSeparator = "."` y 0 decimales, fijados de
    forma explícita porque los datos CLDR de `es-CR` agrupan con espacio.

  `RequestLocalization` con cultura por defecto `es-CR`. Pruebas unitarias fijan las cadenas
  esperadas.
- **Razón**: el formato pedido por la spec no coincide al 100 % con la cultura del sistema;
  los helpers lo hacen determinista en cualquier equipo.

## R4. Visibilidad del detalle (FR-008 y aclaración de cancelados)

- **Decisión**: `ObtenerDetalleAsync(id, esAdministrador)`:
  - Eliminado o inexistente → 404 "Evento no disponible" (para todos).
  - Borrador → 404 para el público; un administrador ve la vista previa con la insignia
    "Vista previa".
  - Cancelado → 200 en solo lectura con la insignia "Cancelado", sin compra.
  - Finalizado → 200 con la insignia "Finalizado", sin compra.
  - Agotado → 200 con "Agotado", sin compra.
  - Publicado con venta abierta → 200 con "Comprar boletos".
- **Razón**: aplica las aclaraciones de la sesión 2026-10-07 y no revela borradores.

## R5. Acceso a la compra desde el detalle (FR-007, US3.4)

- **Decisión**: "Comprar boletos" enlaza a `/compras/eventos/{id}` (005), protegido con
  `[Authorize]`. Un visitante va al login con `returnUrl`; la página de login enlaza a
  Registrarse conservando ese `returnUrl`, y tras registrarse vuelve a la compra (001 FR-015).
- **Razón**: reutiliza el mecanismo de cookie y la redirección segura de 001.

## R6. Banner faltante y accesibilidad (caso borde, FR-010)

- **Decisión**: `<img>` con `alt="Banner de {nombre}"`, `loading="lazy"` en la cartelera y
  `onerror` que cambia a `/img/banner-generico.webp`. Tarjetas con `card` de daisyUI en una
  rejilla responsiva (1 columna en celular, 2–4 en escritorio).
- **Razón**: sin consultas extra al sistema de archivos; accesible y responsivo.

## R7. Disponibilidad mostrada (Assumptions)

- **Decisión**: el detalle se proyecta con `ProjectTo<EventoDetallePublicoDto>` y los
  vendidos por zona salen de `IConsultaVentas.ContarPorZonaAsync(eventoId)`; disponibles de la
  zona = (filas de la zona × asientos por fila) − vendidos de la zona. Es la foto del momento; la garantía
  final está en la confirmación de 005.
