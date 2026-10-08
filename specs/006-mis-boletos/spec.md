# Feature Specification: Mis Boletos

**Feature Branch**: `006-mis-boletos`

**Created**: 2026-09-29

**Status**: Draft

**Input**: User description: "Pantalla donde Clientes y Administradores ven los boletos que han comprado: nombre del evento, fecha, lugar, asientos con zona y precio pagado, código de compra y estado del evento (vigente, reprogramado, finalizado, cancelado), separados en próximos y pasados, con acceso al comprobante de cada compra."

## Clarifications

### Session 2026-10-07

- Q: ¿En qué pestaña aparece un evento cancelado cuya fecha aún no llega? → A: En "Próximos",
  con la insignia "Evento cancelado", hasta su fecha original; después pasa a "Pasados".
- Q: ¿La tarjeta de un evento enlaza a su detalle público? → A: Sí; el nombre y el banner abren
  el detalle del evento (spec 004), incluido el de eventos finalizados o cancelados en solo
  lectura.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Ver mis próximos boletos (Priority: P1)

El usuario con sesión consulta los eventos a los que asistirá, con sus asientos.

**Why this priority**: Es el módulo "Ver mis boletos" del enunciado (nombre del evento, fecha y
asientos).

**Independent Test**: Con un cliente de demostración que tiene compras, abrir "Mis boletos" y
verificar que cada evento próximo muestra nombre, fecha, lugar y todos sus asientos.

**Acceptance Scenarios**:

1. **Given** un usuario con compras de eventos futuros, **When** abre "Mis boletos", **Then** ve
   la pestaña "Próximos" con una tarjeta por evento, ordenadas por fecha ascendente.
2. **Given** una tarjeta de evento, **When** se muestra, **Then** incluye banner, nombre, fecha y
   hora, lugar, cantidad de boletos y la lista de asientos (por ejemplo "A-5 · VIP · ₡25.000"),
   agrupando todas las compras del usuario para ese evento.
3. **Given** un usuario sin compras, **When** abre "Mis boletos", **Then** ve "Aún no tienes
   boletos" y un enlace a la cartelera.
4. **Given** varios usuarios, **When** cada uno abre "Mis boletos", **Then** solo ve sus propios
   boletos.
5. **Given** una tarjeta de evento, **When** pulsa el nombre o el banner, **Then** se abre el
   detalle público del evento (spec 004).

---

### User Story 2 - Estado del evento en mis boletos (Priority: P1)

El usuario se entera en sus boletos si el evento fue reprogramado o cancelado.

**Why this priority**: Única vía de aviso al comprador (no hay correos); protege la confianza
del cliente.

**Independent Test**: Reprogramar un evento con ventas y cancelar otro; verificar las insignias
en "Mis boletos" del comprador.

**Acceptance Scenarios**:

1. **Given** un evento reprogramado, **When** el comprador ve sus boletos, **Then** aparece la
   insignia "Reprogramado" con la fecha/lugar nuevos destacados y los originales como
   referencia.
2. **Given** un evento cancelado, **When** el comprador ve sus boletos, **Then** la tarjeta
   muestra "Evento cancelado" y sus boletos con ese estado, sin eliminarlos; si su fecha aún no
   llega, la tarjeta permanece en "Próximos".
3. **Given** un evento vigente sin cambios, **When** se muestra, **Then** aparece como
   "Vigente".

---

### User Story 3 - Historial de boletos pasados (Priority: P2)

El usuario consulta los eventos cuya fecha ya pasó, incluidos los que fueron cancelados.

**Why this priority**: Historial útil, pero secundario a los boletos por usar.

**Independent Test**: Con datos de demostración que incluyen un evento finalizado, abrir la
pestaña "Pasados".

**Acceptance Scenarios**:

1. **Given** compras de eventos cuya hora de inicio ya pasó (finalizados o cancelados), **When**
   abre la pestaña "Pasados", **Then** ve esos eventos ordenados del más reciente al más
   antiguo con su estado ("Finalizado" o "Evento cancelado").
2. **Given** un evento cuya hora de inicio acaba de pasar, **When** recarga "Mis boletos",
   **Then** el evento se mueve de "Próximos" a "Pasados".

---

### User Story 4 - Consultar comprobantes (Priority: P2)

Desde una tarjeta, el usuario abre el comprobante de cada compra realizada para ese evento.

**Why this priority**: Permite verificar código y detalle de cada transacción.

**Independent Test**: Con un evento comprado en dos compras separadas, abrir ambos comprobantes
desde su tarjeta.

**Acceptance Scenarios**:

1. **Given** una tarjeta de evento, **When** despliega sus compras, **Then** ve cada compra con
   código, fecha de compra, asientos y total, y un enlace a su comprobante.
2. **Given** el código de una compra de otro usuario, **When** intenta abrir su comprobante,
   **Then** ve "Compra no encontrada".

---

### Edge Cases

- Usuario con muchos eventos comprados (más de 10 en una pestaña): se pagina de 10 en 10.
- El banner del evento fue reemplazado: se muestra el banner actual.
- La categoría del evento fue desactivada: no afecta la visualización.
- Un evento borrador nunca tiene boletos (no admite ventas), por lo que no aparece aquí.
- Un usuario desactivado no puede entrar, pero sus boletos se conservan intactos.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Solo usuarios con sesión (Cliente o Administrador) MUST acceder a "Mis boletos" y
  solo a sus propias compras.
- **FR-002**: El sistema MUST agrupar los boletos del usuario por evento, mostrando nombre,
  banner, fecha y hora, lugar, cantidad de boletos y cada asiento con zona y precio pagado.
- **FR-003**: El sistema MUST separar los eventos según su hora de inicio vigente: "Próximos"
  (hora futura, incluidos los cancelados con su insignia, orden ascendente) y "Pasados" (hora
  alcanzada, finalizados o cancelados, orden descendente).
- **FR-004**: El sistema MUST mostrar el estado de cada evento: Vigente, Reprogramado (con datos
  originales), Finalizado o Evento cancelado.
- **FR-005**: El sistema MUST listar las compras de cada evento con código, fecha de compra,
  asientos y total, y permitir abrir su comprobante.
- **FR-006**: El sistema MUST impedir consultar compras o comprobantes de otros usuarios.
- **FR-007**: Los boletos MUST mostrar siempre el precio pagado, no el precio vigente.
- **FR-008**: Cada pestaña MUST paginar de 10 en 10 eventos.
- **FR-009**: Cada tarjeta MUST enlazar al detalle público del evento (spec 004), que muestra
  en solo lectura los eventos finalizados o cancelados.

### Key Entities

- **Compra y Boleto**: definidos en spec 005; aquí solo se consultan.
- **Evento**: definido en spec 003; aporta nombre, fecha, lugar, banner y estado.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El usuario identifica fecha, lugar y asientos de su próximo evento en menos de
  10 segundos.
- **SC-002**: El 100 % de los boletos de eventos cancelados o reprogramados muestran su estado
  correcto.
- **SC-003**: El 0 % de intentos de ver compras ajenas tienen éxito.

## Assumptions

- No se descargan ni imprimen boletos (sin PDF/QR); la pantalla es el comprobante.
- No hay transferencia de boletos entre usuarios.
- Un administrador ve aquí solo sus propias compras; las ventas globales se ven en reportes
  (spec 007).
