# Feature Specification: Cartelera y Detalle de Evento

**Feature Branch**: `004-cartelera-detalle`

**Created**: 2026-09-29

**Status**: Draft

**Input**: User description: "Página de inicio con la lista de próximos eventos publicados (búsqueda por nombre o lugar, filtro por categoría, paginación de 12, orden por fecha, insignia Agotado), accesible también sin sesión, y pantalla de detalle del evento con fecha, lugar, banner, zonas y precios, disponibilidad o vendido, y acceso a la compra."

## Clarifications

### Session 2026-10-07

- Q: ¿Qué ve quien abre el detalle de un evento cancelado? → A: Cualquier persona ve el detalle
  en solo lectura con la insignia "Cancelado" y sin botón de compra; borradores, eliminados e
  inexistentes siguen respondiendo "Evento no disponible".
- Q: ¿El detalle incluye un mapa de asientos de solo lectura o basta el conteo por zona? → A:
  Basta el conteo (disponibles por zona y total); el mapa de asientos existe solo en la compra
  de boletos (spec 005).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Ver próximos eventos (Priority: P1)

Cualquier persona (visitante, Cliente o Administrador) abre la página de inicio y ve los
próximos eventos disponibles, del más cercano al más lejano.

**Why this priority**: Es la "Página de inicio" del enunciado y el punto de entrada a la compra.

**Independent Test**: Sin iniciar sesión, abrir el inicio con datos de demostración y verificar
que solo aparecen eventos publicados futuros, ordenados por fecha.

**Acceptance Scenarios**:

1. **Given** eventos en distintos estados, **When** se abre el inicio, **Then** se muestran solo
   los publicados cuya hora de inicio es futura (incluidos los agotados), ordenados por fecha
   ascendente.
2. **Given** cada evento listado, **When** se muestra su tarjeta, **Then** incluye banner,
   nombre, fecha y hora, lugar, categoría, "Desde ₡X" (precio más bajo vigente) y la insignia
   "Agotado" si no quedan asientos, o "Reprogramado" si cambió de fecha o lugar.
3. **Given** más de 12 eventos, **When** se abre el inicio, **Then** se muestran 12 por página
   con navegación entre páginas.
4. **Given** que no hay eventos próximos, **When** se abre el inicio, **Then** se ve "No hay
   eventos próximos por ahora".

---

### User Story 2 - Buscar y filtrar (Priority: P2)

La persona busca un evento por nombre o lugar y filtra por categoría.

**Why this priority**: Facilita encontrar eventos cuando la cartelera crece.

**Independent Test**: Buscar "Nacional" y filtrar por "Concierto" verificando que la lista y la
paginación respetan ambos criterios.

**Acceptance Scenarios**:

1. **Given** un texto, **When** busca, **Then** ve eventos cuyo nombre o lugar contiene el texto
   sin distinguir mayúsculas ni tildes.
2. **Given** una categoría, **When** filtra, **Then** ve solo eventos de esa categoría; el filtro
   ofrece únicamente categorías con eventos próximos.
3. **Given** búsqueda y filtro combinados sin resultados, **When** se muestra la lista,
   **Then** ve "No se encontraron eventos" con la opción de limpiar filtros.
4. **Given** filtros aplicados, **When** cambia de página o comparte la dirección, **Then** los
   filtros se conservan.

---

### User Story 3 - Ver detalle de un evento (Priority: P1)

Al hacer clic en un evento, la persona ve su información importante y si aún hay entradas.

**Why this priority**: Es la "Pantalla de Detalle de Evento" del enunciado y el paso previo a la
compra.

**Independent Test**: Abrir un evento con ventas parciales y verificar datos, zonas con precio y
cantidad de asientos disponibles por zona.

**Acceptance Scenarios**:

1. **Given** un evento publicado, **When** se abre su detalle, **Then** se muestran banner,
   nombre, descripción, categoría, fecha y hora, lugar, zonas con su precio vigente y asientos
   disponibles por zona, y el total disponible sobre la capacidad.
2. **Given** un evento con asientos disponibles y venta abierta, **When** se ve el detalle,
   **Then** aparece el botón "Comprar boletos".
3. **Given** un evento agotado, **When** se ve el detalle, **Then** aparece "Agotado" y no hay
   botón de compra.
4. **Given** un visitante sin sesión, **When** pulsa "Comprar boletos", **Then** se le pide
   iniciar sesión o registrarse y, al hacerlo, vuelve a la compra de ese evento.
5. **Given** un evento reprogramado, **When** se ve el detalle, **Then** se indica "Reprogramado"
   junto con la fecha y/o lugar originales.
6. **Given** un evento cancelado, **When** se abre su detalle (por ejemplo, desde "Mis
   boletos"), **Then** se muestra su información en solo lectura con la insignia "Cancelado" y
   sin botón de compra.

---

### Edge Cases

- Se abre el detalle de un evento en borrador, eliminado o inexistente (por ejemplo, desde un
  enlace viejo): se muestra "Evento no disponible" sin revelar información; un administrador
  sí puede previsualizar borradores.
- Se abre el detalle de un evento cancelado: se muestra la información con la insignia
  "Cancelado" y sin botón de compra.
- Se abre el detalle de un evento finalizado: se muestra la información con la insignia
  "Finalizado" y sin botón de compra.
- El evento se agota o se cancela mientras la persona está viendo el detalle: al intentar
  comprar se le informa el nuevo estado.
- Un evento sin banner disponible (archivo faltante): se muestra una imagen genérica.
- Página fuera de rango: se muestra la última página válida.
- Textos de búsqueda muy largos (más de 100 caracteres) se recortan.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El inicio y el detalle MUST ser accesibles para visitantes, Clientes y
  Administradores.
- **FR-002**: El inicio MUST listar solo eventos publicados no cancelados cuya hora de inicio es
  futura, ordenados por fecha ascendente, 12 por página.
- **FR-003**: Cada tarjeta MUST mostrar banner, nombre, fecha y hora, lugar, categoría, precio
  mínimo vigente e insignias "Agotado" y "Reprogramado" cuando apliquen.
- **FR-004**: El sistema MUST permitir buscar por nombre o lugar y filtrar por categoría,
  combinables y conservados al paginar.
- **FR-005**: El detalle MUST mostrar banner, nombre, descripción, categoría, fecha y hora, lugar,
  zonas con precio vigente, disponibles por zona y disponibles totales sobre la capacidad.
- **FR-006**: El detalle MUST indicar claramente si el evento está vendido (Agotado),
  finalizado, cancelado o disponible, y mostrar "Comprar boletos" solo si admite ventas.
- **FR-007**: El sistema MUST exigir inicio de sesión para comprar y devolver a la persona a la
  compra del evento tras iniciar sesión o registrarse.
- **FR-008**: Eventos en borrador, eliminados o inexistentes MUST responder "Evento no
  disponible" al público. Los eventos cancelados MUST NOT aparecer en la cartelera, pero su
  detalle MUST mostrarse en solo lectura con la insignia "Cancelado".
- **FR-009**: Fechas MUST mostrarse en formato de Costa Rica (por ejemplo, "sáb 14/11/2026,
  8:00 p. m.") y montos en colones (₡25.000).
- **FR-010**: Las páginas MUST ser utilizables en celular y computadora, con textos
  alternativos en las imágenes.

### Key Entities

- **Evento, Zona, Categoría**: definidos en spec 003; aquí solo se consultan.
- **Disponibilidad**: cantidad de asientos sin boleto activo por zona y total; determina
  Agotado.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Una persona encuentra un evento específico en menos de 15 segundos.
- **SC-002**: La cartelera y el detalle cargan en menos de 2 segundos con 100 eventos
  registrados.
- **SC-003**: El 100 % de los eventos agotados se muestran como "Agotado" y sin botón de compra.
- **SC-004**: El 0 % de borradores o eliminados son visibles para el público y el 0 % de los
  cancelados aparecen en la cartelera.

## Assumptions

- El orden por fecha más cercana es suficiente; no se requieren otros criterios de orden.
- No hay mapa geográfico ni filtros por precio o rango de fechas en la cartelera.
- El detalle no muestra el mapa de asientos; la distribución asiento por asiento se ve en la
  pantalla de compra (spec 005), a la que se avanza con "Comprar boletos".
- La disponibilidad mostrada es la del momento de cargar la página; la garantía final se da al
  confirmar la compra (spec 005).
