# Research: Compra de Boletos

**Feature**: `005-compra-asientos` | **Fecha**: 2026-10-07

Base técnica en [001/research.md](../001-acceso-usuarios/research.md); evento, zonas y
estados en [003](../003-administracion-eventos/data-model.md).

## R1. Garantía "un asiento nunca se vende dos veces" (FR-006, SC-002, constitución III)

- **Decisión**: dos capas.
  1. **Base de datos**: índice único `Boletos (EventoId, Fila, Numero)`. `Boleto` guarda
     `EventoId` (desnormalizado de `Compra`) para poder indexarlo. El índice no tiene filtro:
     la venta es final (FR-012) y un evento cancelado no vuelve a vender, así que nunca existe
     un segundo boleto legítimo para el mismo asiento.
  2. **Transacción inmediata**: la confirmación abre `IUnidadDeTrabajo.IniciarTransaccionAsync`
     (`BEGIN IMMEDIATE` en SQLite, ver 002 R3), lee los asientos vendidos y el estado del
     evento, valida e inserta, y luego confirma. Las confirmaciones concurrentes quedan
     serializadas: la segunda ve los asientos ya vendidos y responde 409 con la lista.

  Si a pesar de todo el índice se viola (`DbUpdateException` con `SQLITE_CONSTRAINT_UNIQUE`),
  se traduce a 409 y se recalculan los asientos en conflicto.
- **Razón**: la constitución exige la garantía en la base y la compra en transacción; la
  transacción inmediata produce un mensaje preciso en lugar de un error genérico.
- **Alternativas**: reservas temporales con expiración (descartadas en la spec); bloqueo
  optimista por versión del evento (más reintentos, mismo resultado).

## R2. Orden de validaciones al confirmar (FR-005, FR-007, FR-008, FR-011)

1. Formato (al menos un asiento, sin duplicados, token presente) → 400.
2. Idempotencia (R3) → si la compra ya existe, se devuelve la misma (200).
3. Dentro de la transacción: evento inexistente, borrador, eliminado o cancelado → 400 "El
   evento ya no está disponible"; hora de inicio alcanzada → 400 "La venta de este evento
   está cerrada"; agotado → 400 "Evento agotado".
4. Usuario inactivo → 403; el controlador cierra la sesión (la cookie ya lo detecta en la
   petición, 001 R5; esto es defensa en profundidad).
5. Asientos fuera de la distribución o de otro evento → 400 sin registrar nada.
6. Asientos ya vendidos → 409 `AsientosNoDisponibles` ("Estos asientos ya no están
   disponibles: B-4, B-5"); se vuelve al mapa con el resto seleccionado.
7. Precio de alguna zona distinto del mostrado en el resumen → 409 `PreciosCambiados` con el
   resumen recalculado; se pide confirmar de nuevo.
8. `Compra.Crear(...)` en Domain revalida las invariantes, se inserta, se guarda y se
   confirma.
- **Razón**: el conflicto de asientos es más grave que el cambio de precio y obliga a volver al
  mapa; el cambio de precio solo pide reconfirmar el resumen.

## R3. Idempotencia (FR-014)

- **Decisión**: el resumen genera un `TokenCompra` (`Guid`) en un campo oculto. `Compra`
  guarda `TokenIdempotencia` con índice único (`CompradorId`, `TokenIdempotencia`). Al
  confirmar, si ya existe una compra con ese token para ese comprador, se devuelve la misma
  compra (200). El controlador usa PRG: tras confirmar redirige a `GET /compras/{codigo}`, así
  que recargar el comprobante no reenvía nada. El botón "Confirmar compra" se deshabilita al
  enviar (Alpine).
- **Razón**: cubre el doble clic, la recarga y las carreras entre dos pestañas con el mismo
  resumen.

## R4. Código de compra (FR-009, aclaración)

- **Decisión**: `IGeneradorCodigoCompra` (Application) con implementación en Infrastructure:
  `"ECR-" + RandomNumberGenerator.GetString("23456789ABCDEFGHJKMNPQRSTUVWXYZ", 8)` (31
  símbolos sin 0/O/1/I/L; 31⁸ ≈ 8,5 × 10¹¹ combinaciones). Índice único en `Compras.Codigo`;
  ante una colisión se reintenta hasta 3 veces y después se responde 500.
- **Razón**: aleatorio criptográfico, no predecible ni secuencial; una abstracción para poder
  probar con un código fijo.

## R5. Actualización del mapa cada 15 s (FR-016, aclaración)

- **Decisión**: endpoint `GET /compras/eventos/{id}/disponibilidad` (JSON, `[Authorize]`,
  `Cache-Control: no-store`) que devuelve `{ admiteVentas, mensaje, vendidos: ["A-1", …] }`.
  Un componente Alpine (`mapaAsientos`) hace `fetch` cada 15 s mientras la pestaña está visible
  (`document.visibilityState`). Si un asiento seleccionado aparece vendido, lo quita, recalcula
  el total y muestra un toast "El asiento B-4 acaba de venderse". Si `admiteVentas = false`,
  muestra el mensaje y deshabilita "Continuar". Si el `fetch` falla, conserva el último estado
  y reintenta en el siguiente ciclo.
- **Razón**: polling simple sin infraestructura extra (SignalR descartado en la
  clarificación); con 100 asientos la respuesta pesa menos de 1 KB.

## R6. Mapa accesible y móvil (FR-002, FR-015, SC-005)

- **Decisión**: rejilla CSS de `Filas × AsientosPorFila` con botones de 28 px (10 × 28 + 9 × 4
  = 316 px, cabe en 360 px). Color de fondo por zona (paleta de 4 colores de daisyUI) y estado
  indicado también por forma o ícono (vendido = tachado, seleccionado = check), no solo por
  color. Cada asiento es un `<button>` con `aria-pressed` y
  `aria-label="Fila A, asiento 5, zona VIP, ₡25.000, disponible"`; los vendidos tienen
  `disabled`. Navegación con Tab, Enter y Espacio. Franja "ESCENARIO" al frente y leyenda de
  zonas con precios. Sin JavaScript, el mapa es un formulario de casillas que envía al resumen.
- **Razón**: cumple accesibilidad y el tamaño mínimo para celular.

## R7. Preservar la selección (FR-004, FR-007)

- **Decisión**: la selección viaja como lista `asientos=A-1&asientos=A-2` en los POST de
  resumen y confirmación. "Volver a elegir asientos" y el retorno por conflicto redirigen a
  `GET /compras/eventos/{id}?seleccion=A-1,A-2`. El mapa preselecciona solo los que siguen
  disponibles.
- **Razón**: sin estado de sesión en el servidor; funciona con varias pestañas.

## R8. Estado del boleto (Key Entities)

- **Decisión**: el estado del boleto se **deriva** del evento: "Evento cancelado" si el evento
  está cancelado y "Activo" en cualquier otro caso. No se guarda una columna de estado (ver 003
  R6).
- **Razón**: cancelar un evento no requiere actualizar boletos y no hay estados
  desincronizados.

## R9. Semilla de demostración (001 R13)

- **Decisión**: con `DatosDemo.Habilitado`, se crean compras de los 2 clientes demo y del
  admin: ventas parciales en 2 eventos futuros, el evento agotado completo (todas sus filas),
  compras en el evento finalizado y en el cancelado (creadas con un `ahora` anterior). Se usa
  `Compra.Crear` con el generador de códigos real.
