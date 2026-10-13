# Feature Specification: Administración de Eventos y Categorías

**Feature Branch**: `003-administracion-eventos`

**Created**: 2026-09-29

**Status**: Draft

**Input**: User description: "Pantalla exclusiva de administradores para crear, actualizar, cancelar y mostrar eventos (con distribución de asientos configurable hasta 10×10 y zonas de precio por rango de filas), ciclo Borrador → Publicado → Agotado/Finalizado o Cancelado, reglas de edición cuando ya hay ventas, y administración de categorías."

## Clarifications

### Session 2026-10-07

- Q: Si un evento con ventas se reprograma más de una vez, ¿qué fecha y lugar se conservan
  como originales? → A: Los vigentes en la primera reprogramación; se guardan una sola vez y
  las reprogramaciones posteriores solo actualizan la fecha y el lugar actuales.
- Q: ¿Se puede restaurar un borrador eliminado? → A: Sí; desde el filtro "Eliminados" la
  acción Restaurar lo devuelve a Borrador, validando que su nombre no se repita en esa fecha.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Crear evento en borrador (Priority: P1)

El administrador registra un evento con sus datos, su distribución de asientos y sus zonas de
precio; el evento queda en Borrador y aún no es visible al público.

**Why this priority**: Sin eventos no existe el resto del sistema; es el "crear" del CRUD de
eventos del enunciado.

**Independent Test**: Crear un evento 8×10 con zonas "VIP" (A–B, ₡25.000) y "General" (C–H,
₡10.000) y verificar que aparece como Borrador en la lista de administración y no en el inicio
público.

**Acceptance Scenarios**:

1. **Given** datos válidos (nombre, descripción, fecha y hora futura, lugar, categoría activa,
   filas, asientos por fila y zonas), **When** el administrador guarda, **Then** el evento se
   crea en estado Borrador y ve "Evento creado".
2. **Given** el formulario nuevo, **When** se abre, **Then** la distribución viene por defecto
   en 10 filas × 10 asientos con una sola zona "General" que cubre todas las filas.
3. **Given** zonas que dejan filas sin zona, se traslapan o no son contiguas, **When** guarda,
   **Then** ve el error correspondiente ("La fila C no pertenece a ninguna zona", "Las zonas
   VIP y General se traslapan") y no se guarda.
4. **Given** un nombre ya usado por otro evento no cancelado en la misma fecha, **When** guarda,
   **Then** ve "Ya existe un evento con ese nombre en esa fecha".
5. **Given** una fecha y hora pasada, **When** guarda, **Then** ve "La fecha del evento debe ser
   futura".

---

### User Story 2 - Publicar evento (Priority: P1)

El administrador publica un evento completo para que aparezca en la cartelera y se pueda
comprar.

**Why this priority**: Controla qué ve el público; sin publicación no hay ventas.

**Independent Test**: Publicar un borrador con banner y verificar que aparece en el inicio
público.

**Acceptance Scenarios**:

1. **Given** un borrador con banner y fecha futura, **When** el administrador lo publica,
   **Then** pasa a Publicado y aparece en la cartelera.
2. **Given** un borrador sin banner, **When** intenta publicarlo, **Then** ve "Agrega un banner
   antes de publicar".
3. **Given** un evento publicado sin ventas, **When** el administrador lo regresa a borrador,
   **Then** deja de ser visible al público.
4. **Given** un evento publicado con al menos un boleto vendido, **When** intenta regresarlo a
   borrador, **Then** ve "No se puede despublicar un evento con boletos vendidos".

---

### User Story 3 - Consultar eventos (Priority: P1)

El administrador ve todos los eventos (cualquier estado) con su ocupación y los filtra.

**Why this priority**: "Mostrar" del CRUD; punto de partida para editar, publicar o cancelar.

**Independent Test**: Filtrar la lista por "Cancelado" y por una categoría con los datos de
demostración.

**Acceptance Scenarios**:

1. **Given** un administrador, **When** abre Administración > Eventos, **Then** ve una tabla
   paginada (10 por página) con miniatura del banner, nombre, fecha, lugar, categoría, estado y
   vendidos/capacidad, ordenada por fecha descendente.
2. **Given** filtros por estado, categoría y texto (nombre o lugar), **When** los aplica,
   **Then** la lista respeta todos los filtros combinados.
3. **Given** un evento, **When** abre su detalle administrativo, **Then** ve todos sus datos,
   zonas con precio y vendidos por zona.

---

### User Story 4 - Editar evento según su situación (Priority: P1)

El administrador modifica un evento; lo que puede cambiar depende de si ya tiene ventas, como
en las boleterías reales.

**Why this priority**: "Actualizar" del CRUD, protegiendo a quienes ya compraron.

**Independent Test**: En un evento con ventas, cambiar descripción, fecha y precio de una zona,
verificar que las filas/zonas están bloqueadas y que los boletos ya vendidos conservan su
precio.

**Acceptance Scenarios**:

1. **Given** un evento sin boletos vendidos y no finalizado, **When** el administrador lo edita,
   **Then** puede cambiar todos sus datos, incluida la distribución y las zonas.
2. **Given** un evento con boletos vendidos, **When** lo edita, **Then** puede cambiar nombre,
   descripción, banner y categoría libremente; fecha y lugar solo a una fecha futura; y precios
   de zona; pero filas, asientos por fila y rangos de zonas aparecen bloqueados.
3. **Given** un evento con ventas, **When** cambia el precio de una zona, **Then** el nuevo
   precio aplica solo a compras nuevas y los boletos existentes conservan el precio pagado.
4. **Given** un evento con ventas, **When** cambia la fecha o el lugar, **Then** el evento queda
   marcado como Reprogramado (conservando la fecha y el lugar originales) y los boletos siguen
   siendo válidos.
5. **Given** un evento ya Reprogramado, **When** vuelve a cambiar la fecha o el lugar, **Then**
   se actualizan la fecha y el lugar actuales y se mantienen la fecha y el lugar originales
   guardados en la primera reprogramación.
6. **Given** un evento Finalizado o Cancelado, **When** intenta editarlo, **Then** ve "Este
   evento ya no puede modificarse" y todo aparece en solo lectura.

---

### User Story 5 - Eliminar / cancelar evento (Priority: P1)

El administrador elimina un evento. Si es un borrador, simplemente desaparece; si ya fue
publicado, queda Cancelado, deja de venderse y sus compradores lo ven como cancelado.

**Why this priority**: "Borrar" del CRUD sin perder el historial de boletos.

**Independent Test**: Cancelar un evento con ventas y verificar que desaparece de la cartelera,
que no se puede comprar y que en "Mis boletos" del comprador aparece "Evento cancelado".

**Acceptance Scenarios**:

1. **Given** un borrador, **When** el administrador lo elimina confirmando, **Then** deja de
   aparecer en la administración (salvo filtro "Eliminados") y ve "Evento eliminado".
2. **Given** un evento publicado (con o sin ventas), **When** lo elimina confirmando, **Then**
   pasa a Cancelado, desaparece de la cartelera, no admite compras y sus boletos se muestran
   como "Evento cancelado".
3. **Given** la confirmación, **When** el evento tiene ventas, **Then** el diálogo advierte
   cuántos boletos serán marcados como cancelados antes de confirmar.
4. **Given** un evento Finalizado, **When** intenta eliminarlo, **Then** ve "Un evento
   finalizado no puede cancelarse".
5. **Given** un borrador eliminado, **When** el administrador lo restaura confirmando, **Then**
   vuelve a Borrador con todos sus datos y ve "Evento restaurado".
6. **Given** un borrador eliminado cuyo nombre ya usa otro evento no cancelado en la misma
   fecha, **When** intenta restaurarlo, **Then** ve "Ya existe un evento con ese nombre en esa
   fecha" y sigue eliminado.

---

### User Story 6 - Administrar categorías (Priority: P2)

El administrador mantiene la lista de categorías (Concierto, Deportes, Teatro, …) usada para
clasificar, filtrar y reportar eventos.

**Why this priority**: Necesaria para crear eventos, pero los datos de demostración ya traen
categorías.

**Independent Test**: Crear la categoría "Comedia", usarla en un evento, intentar eliminarla
(se ofrece desactivar), desactivarla y verificar que no aparece al crear eventos nuevos pero el
evento existente la conserva.

**Acceptance Scenarios**:

1. **Given** un nombre nuevo, **When** crea la categoría, **Then** queda activa y disponible al
   crear eventos.
2. **Given** un nombre existente (sin distinguir mayúsculas ni tildes), **When** crea o renombra,
   **Then** ve "Ya existe una categoría con ese nombre".
3. **Given** una categoría sin eventos, **When** la elimina, **Then** desaparece.
4. **Given** una categoría con eventos, **When** intenta eliminarla, **Then** ve "La categoría
   tiene eventos; solo puede desactivarse" y puede desactivarla.
5. **Given** una categoría desactivada, **When** se crea o edita otro evento, **Then** no aparece
   como opción, pero los eventos que ya la usan la conservan y puede reactivarse.

---

### Edge Cases

- Un cliente está comprando mientras el administrador cancela el evento: la compra se rechaza
  al confirmar con "El evento ya no está disponible".
- Un cliente compra mientras el administrador cambia un precio: se cobra el precio vigente al
  momento de confirmar; el resumen muestra el precio actualizado si cambió.
- El administrador intenta cambiar la distribución justo cuando se vende el primer boleto: la
  edición de distribución se rechaza al guardar.
- Banner con formato distinto de JPG/PNG/WEBP o mayor a 2 MB: se rechaza con mensaje claro.
- Al reemplazar el banner, el anterior deja de usarse.
- Distribución fuera de rango (0 filas, 11 filas, 0 asientos, 11 asientos por fila): rechazada.
- Más de 4 zonas o zona sin nombre, nombre repetido dentro del evento o precio no positivo:
  rechazada.
- Un evento publicado cuya hora de inicio pasa: se muestra automáticamente como Finalizado,
  sin intervención.
- Un evento en borrador cuya fecha ya pasó: no puede publicarse hasta reprogramarlo a futuro.
- Categoría desactivada del evento que se está editando: se mantiene seleccionada para ese
  evento.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Solo usuarios con rol Administrador MUST acceder a la administración de eventos y
  categorías.
- **FR-002**: Un evento MUST tener nombre (3–150), descripción (hasta 2.000), fecha y hora de
  inicio en hora de Costa Rica, lugar (3–200), categoría activa, banner (obligatorio para
  publicar) y distribución de asientos.
- **FR-003**: La distribución MUST definirse con 1 a 10 filas (identificadas A–J) y 1 a 10
  asientos por fila (numerados desde 1); por defecto 10 × 10.
- **FR-004**: Un evento MUST tener de 1 a 4 zonas; cada zona tiene nombre único dentro del
  evento, un rango contiguo de filas y un precio entero positivo en colones (máximo
  ₡5.000.000). Toda fila pertenece exactamente a una zona.
- **FR-005**: El sistema MUST rechazar nombres de evento repetidos en la misma fecha entre
  eventos no cancelados ni eliminados, comparando sin distinguir mayúsculas ni tildes.
- **FR-006**: La fecha de inicio MUST ser futura al crear, publicar y reprogramar.
- **FR-007**: Los eventos MUST tener estados: Borrador y Publicado (asignados por el
  administrador), Cancelado (al eliminar un evento publicado), y los calculados Agotado (sin
  asientos disponibles) y Finalizado (hora de inicio alcanzada).
- **FR-008**: Solo eventos publicados, no agotados y no finalizados MUST admitir ventas.
- **FR-009**: Un evento MUST poder regresar a Borrador solo si no tiene boletos vendidos.
- **FR-010**: Con boletos vendidos, el sistema MUST bloquear la modificación de filas, asientos
  por fila, rangos y nombres de zonas, y permitir editar datos descriptivos, fecha/lugar (a
  futuro) y precios.
- **FR-011**: Cada boleto MUST conservar el precio pagado; los cambios de precio aplican solo a
  compras posteriores.
- **FR-012**: Cambiar fecha o lugar de un evento con ventas MUST marcarlo como Reprogramado,
  conservando la fecha y el lugar originales. Los originales MUST guardarse solo en la primera
  reprogramación; las siguientes actualizan únicamente la fecha y el lugar actuales.
- **FR-013**: Eventos Finalizados o Cancelados MUST ser de solo lectura.
- **FR-014**: Eliminar un borrador MUST ocultarlo (borrado lógico); eliminar un publicado MUST
  cancelarlo; nunca se eliminan físicamente eventos ni boletos. Un borrador eliminado MUST
  poder restaurarse a Borrador, aplicando la validación de nombre de FR-005.
- **FR-015**: El banner MUST ser JPG, PNG o WEBP de máximo 2 MB.
- **FR-016**: La lista de administración MUST paginar (10 por página) y filtrar por estado,
  categoría y texto, mostrando vendidos/capacidad.
- **FR-017**: El administrador MUST poder crear, renombrar, desactivar, reactivar y eliminar
  categorías; los nombres son únicos; solo se eliminan categorías sin eventos.
- **FR-018**: Las categorías desactivadas MUST NOT ofrecerse para eventos nuevos, pero se
  conservan en los eventos que ya las usan.
- **FR-019**: Toda eliminación, cancelación o despublicación MUST pedir confirmación, indicando
  cuántos boletos se verán afectados.

### Key Entities

- **Evento**: nombre, descripción, fecha y hora de inicio, lugar, categoría, banner, estado
  administrado (Borrador/Publicado/Cancelado), indicador de reprogramado con fecha y lugar
  originales (los de la primera reprogramación), filas y asientos por fila.
- **Zona**: pertenece a un evento; nombre, fila inicial, fila final y precio vigente.
- **Asiento**: posición fila + número dentro de un evento, derivada de la distribución; su
  disponibilidad depende de si tiene un boleto activo.
- **Categoría**: nombre único y estado activa/inactiva.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Un administrador crea y publica un evento completo en menos de 3 minutos.
- **SC-002**: El 100 % de los boletos vendidos conservan asiento y precio pagado tras cualquier
  edición permitida del evento.
- **SC-003**: El 100 % de los eventos cancelados desaparecen de la cartelera y rechazan compras
  inmediatamente.
- **SC-004**: El 100 % de las distribuciones con filas sin zona o zonas traslapadas son
  rechazadas.

## Assumptions

- Todos los eventos se realizan en Costa Rica y su hora se expresa en hora local.
- Solo existe hora de inicio; el evento se considera finalizado al iniciar.
- La notificación a compradores por cancelación o reprogramación se limita a lo que ven en
  "Mis boletos" (no hay correos).
- Un evento tiene capacidad máxima de 100 asientos, suficiente para "aproximadamente 100
  personas" del enunciado.
