# Feature Specification: Compra de Boletos

**Feature Branch**: `005-compra-asientos`

**Created**: 2026-09-29

**Status**: Draft

**Input**: User description: "Pantalla de compra donde el usuario con sesión ve el mapa de asientos por zona (disponibles y vendidos), selecciona varios asientos con total en vivo, revisa un resumen, confirma y recibe un comprobante con código de compra. Sin pago, sin límite de asientos, venta final, un asiento nunca se vende dos veces y la venta cierra al iniciar el evento."

## Clarifications

### Session 2026-10-07

- Q: ¿Qué formato tiene el código único legible de cada compra? → A: "ECR-" seguido de 8
  caracteres aleatorios de un alfabeto sin caracteres ambiguos (sin 0/O ni 1/I/L), por ejemplo
  ECR-7K3QX9MP; único en todo el sistema.
- Q: ¿El mapa abierto se actualiza solo cuando otros compran asientos? → A: Sí, consulta la
  disponibilidad cada 15 segundos; la garantía final sigue siendo la revalidación al confirmar.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Seleccionar asientos en el mapa (Priority: P1)

El usuario con sesión abre la compra de un evento, ve la distribución de asientos coloreada por
zona, distingue los disponibles de los vendidos y selecciona los que desea, viendo el total en
todo momento.

**Why this priority**: Es la "Compra de boletos" del enunciado ("escoger asientos"), núcleo del
negocio.

**Independent Test**: Abrir la compra de un evento con ventas parciales, seleccionar 3 asientos
de 2 zonas distintas y verificar que el total corresponde a la suma de sus precios.

**Acceptance Scenarios**:

1. **Given** un evento a la venta, **When** el usuario abre la compra, **Then** ve un mapa con las
   filas (A, B, …) y números de asiento, una indicación del escenario, la leyenda de zonas con
   su precio y los estados Disponible, Vendido y Seleccionado.
2. **Given** un asiento disponible, **When** lo selecciona, **Then** se marca como Seleccionado y
   la lista de selección y el total se actualizan al instante; al seleccionarlo otra vez se
   quita.
3. **Given** un asiento vendido, **When** intenta seleccionarlo, **Then** no es seleccionable.
4. **Given** ningún asiento seleccionado, **When** mira el botón "Continuar", **Then** está
   deshabilitado.
5. **Given** un usuario que usa teclado o lector de pantalla, **When** recorre el mapa, **Then**
   cada asiento se anuncia como "Fila A, asiento 5, zona VIP, ₡25.000, disponible".
6. **Given** el mapa abierto, **When** otra persona compra asientos, **Then** en a lo sumo 15
   segundos esos asientos aparecen como Vendidos; si alguno estaba seleccionado, se quita de la
   selección, se recalcula el total y se avisa "El asiento B-4 acaba de venderse".

---

### User Story 2 - Revisar y confirmar la compra (Priority: P1)

Antes de comprar, el usuario revisa un resumen de los asientos, zonas, precios y total; al
confirmar, la compra se registra y recibe un comprobante.

**Why this priority**: Cierra la transacción; genera los boletos que verá en "Mis boletos".

**Independent Test**: Confirmar una compra de 2 asientos y verificar el comprobante con código,
evento, fecha, asientos y total; y que esos asientos aparecen vendidos para otros usuarios.

**Acceptance Scenarios**:

1. **Given** asientos seleccionados, **When** pulsa "Continuar", **Then** ve el resumen: evento,
   fecha, lugar, lista de asientos con zona y precio, cantidad y total en colones, con opciones
   "Confirmar compra" y "Volver a elegir asientos" (conservando la selección).
2. **Given** el resumen, **When** confirma y todos los asientos siguen disponibles, **Then** se
   registra una compra con un código único legible, un boleto por asiento con el precio
   vigente, y ve el comprobante con "¡Compra realizada!".
3. **Given** el comprobante, **When** lo consulta, **Then** muestra código de compra, fecha de
   compra, evento, fecha y lugar del evento, asientos con zona y precio, total y un enlace a
   "Mis boletos".
4. **Given** una compra confirmada, **When** otra persona abre el mapa del mismo evento, **Then**
   esos asientos aparecen como vendidos.
5. **Given** que se vendió el último asiento, **When** termina la compra, **Then** el evento pasa
   a mostrarse Agotado en cartelera y detalle.

---

### User Story 3 - Conflicto de asientos al confirmar (Priority: P1)

Si otra persona compró alguno de los asientos elegidos entre la selección y la confirmación, la
compra no se realiza, el usuario sabe exactamente cuáles asientos perdió y conserva el resto de
su selección.

**Why this priority**: Garantiza la regla central: un asiento nunca se vende dos veces.

**Independent Test**: Con dos usuarios, seleccionar el mismo asiento; confirmar con el primero y
luego con el segundo, verificando que el segundo recibe el aviso y que solo existe un boleto
para ese asiento.

**Acceptance Scenarios**:

1. **Given** dos usuarios confirmando el mismo asiento al mismo tiempo, **When** ambos confirman,
   **Then** exactamente uno obtiene el boleto y el otro recibe el aviso de conflicto.
2. **Given** una confirmación donde algunos asientos ya fueron vendidos, **When** se procesa,
   **Then** no se compra ningún asiento (la compra es todo o nada) y el usuario ve "Estos
   asientos ya no están disponibles: B-4, B-5", regresando al mapa actualizado con los demás
   asientos aún seleccionados.
3. **Given** que el precio de una zona cambió desde que vio el resumen, **When** confirma,
   **Then** ve el resumen actualizado con el nuevo total y debe confirmar de nuevo.

---

### User Story 4 - Venta cerrada o no disponible (Priority: P2)

La compra se impide cuando el evento ya no admite ventas.

**Why this priority**: Evita boletos para eventos iniciados, cancelados o agotados.

**Independent Test**: Intentar abrir la compra de un evento finalizado y de uno cancelado.

**Acceptance Scenarios**:

1. **Given** un evento cuya hora de inicio llegó, **When** se intenta abrir la compra o confirmar,
   **Then** ve "La venta de este evento está cerrada".
2. **Given** un evento cancelado, en borrador o inexistente, **When** se intenta comprar,
   **Then** ve "El evento ya no está disponible".
3. **Given** un evento agotado, **When** se intenta abrir la compra, **Then** ve "Evento agotado"
   y un enlace al inicio.
4. **Given** un visitante sin sesión, **When** abre la compra, **Then** se le solicita iniciar
   sesión y luego regresa a esta pantalla.

---

### Edge Cases

- El usuario deja el mapa abierto mucho tiempo: el mapa se actualiza cada 15 segundos y, además,
  al continuar o confirmar se revalida contra la disponibilidad real.
- El evento se cancela, se agota o llega su hora de inicio con el mapa abierto: en la siguiente
  actualización se informa el nuevo estado y se deshabilita "Continuar".
- Falla una actualización periódica (sin conexión): el mapa conserva lo último conocido y
  reintenta en la siguiente; la confirmación sigue revalidando.
- El usuario pulsa "Confirmar compra" varias veces o recarga el comprobante: se registra una
  sola compra.
- Se manipula la solicitud para incluir asientos inexistentes (fila K, asiento 11) o de otro
  evento: se rechaza sin registrar nada.
- El usuario selecciona todos los asientos disponibles del evento: se permite (no hay límite).
- El administrador cancela el evento mientras el usuario está en el resumen: la confirmación se
  rechaza con "El evento ya no está disponible".
- Un administrador compra boletos: se comporta igual que un Cliente.
- Usuario desactivado durante la compra: la confirmación se rechaza y se cierra su sesión.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Solo usuarios con sesión (Cliente o Administrador) MUST poder comprar.
- **FR-002**: El sistema MUST mostrar el mapa de asientos del evento con filas y números,
  coloreado por zona, indicando Disponible, Vendido y Seleccionado, con leyenda de zonas y
  precios vigentes.
- **FR-003**: El usuario MUST poder seleccionar y deseleccionar múltiples asientos disponibles,
  de una o varias zonas, sin límite de cantidad, viendo cantidad y total en tiempo real.
- **FR-004**: El sistema MUST mostrar un resumen previo con asientos, zona, precio unitario y
  total, y permitir volver al mapa sin perder la selección.
- **FR-005**: Al confirmar, el sistema MUST revalidar disponibilidad, estado del evento y precios
  vigentes; la compra MUST ser atómica (todos los asientos o ninguno).
- **FR-006**: El sistema MUST garantizar que un asiento nunca tenga más de un boleto activo,
  incluso con confirmaciones simultáneas.
- **FR-007**: Ante asientos en conflicto, el sistema MUST informar cuáles fallaron y conservar el
  resto de la selección en el mapa actualizado.
- **FR-008**: Si algún precio cambió desde el resumen, el sistema MUST mostrar el nuevo total y
  requerir una nueva confirmación.
- **FR-009**: Cada compra MUST registrar código único legible, comprador, fecha y hora, evento,
  total y un boleto por asiento con el precio pagado. El código MUST tener el formato "ECR-"
  más 8 caracteres aleatorios en mayúsculas de un alfabeto sin caracteres ambiguos (sin 0, O,
  1, I ni L), ser único en todo el sistema y no ser secuencial ni predecible.
- **FR-010**: El sistema MUST mostrar un comprobante con código, fecha de compra, evento, fecha y
  lugar, asientos con zona y precio, y total.
- **FR-011**: La venta MUST cerrarse al llegar la hora de inicio del evento y MUST rechazarse
  para eventos agotados, cancelados, en borrador o inexistentes.
- **FR-012**: Las compras MUST ser finales: no existe anulación por parte del comprador.
- **FR-013**: No se procesa ningún pago; el total es informativo.
- **FR-014**: Confirmaciones repetidas de la misma selección (doble clic, recarga) MUST producir
  una sola compra.
- **FR-015**: Cada asiento del mapa MUST ser operable con teclado y tener una etiqueta accesible
  con fila, número, zona, precio y estado; el mapa MUST ser usable en celular.
- **FR-016**: Mientras el mapa está abierto, el sistema MUST actualizar la disponibilidad cada
  15 segundos, marcando como Vendidos los asientos comprados por otros y quitándolos de la
  selección con un aviso; esta actualización no sustituye la revalidación de FR-005.

### Key Entities

- **Compra**: código único (formato ECR-XXXXXXXX), comprador, fecha y hora, evento, total, boletos.
- **Boleto**: pertenece a una compra; asiento (fila + número), zona y precio pagado. Su estado
  se deriva del evento: Activo, o Evento cancelado cuando el evento se cancela.
- **Asiento, Zona, Evento**: definidos en spec 003.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Un usuario completa la compra de 4 asientos en menos de 1 minuto desde que abre el
  mapa.
- **SC-002**: En pruebas de confirmación simultánea del mismo asiento, se registra exactamente un
  boleto en el 100 % de los casos.
- **SC-003**: El 100 % de los totales del comprobante coinciden con la suma de los precios
  pagados de sus boletos.
- **SC-004**: El 0 % de compras se registran para eventos iniciados, cancelados o agotados.
- **SC-005**: El mapa con 100 asientos se puede operar cómodamente en un celular de 360 px de
  ancho.

## Assumptions

- No hay reservas temporales: la disponibilidad se garantiza solo al confirmar.
- No hay cargos por servicio ni impuestos; el total es la suma de precios de zona.
- El comprobante es una pantalla consultable desde "Mis boletos"; no se genera PDF ni código QR.
- La indicación del escenario es referencial (frente del mapa).
