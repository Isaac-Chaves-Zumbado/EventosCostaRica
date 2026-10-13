# Research: Mis Boletos

**Feature**: `006-mis-boletos` | **Fecha**: 2026-10-07

Base técnica en [001/research.md](../001-acceso-usuarios/research.md); `Compra` y `Boleto`
en [005/data-model.md](../005-compra-asientos/data-model.md).

## R1. Consulta agrupada por evento con paginación (FR-002, FR-008)

- **Decisión**: dos consultas `AsNoTracking`.
  1. Página de eventos: `Compras WHERE CompradorId = @usuario` agrupadas por `EventoId`, con la
     condición de la pestaña (R2), ordenadas y paginadas de 10 en 10. Devuelve solo los ids y
     el total para la paginación.
  2. Detalle: para esos ≤ 10 eventos, `ProjectTo` (perfil `PerfilMapeoMisBoletos`) de los
     datos del evento y de las compras del usuario con sus boletos (asiento, zona vía
     `Boleto.Zona` y precio pagado).

  Se arma `EventoConBoletosDto` en memoria con a lo sumo 10 eventos.
- **Razón**: paginar sobre eventos (no sobre boletos) evita partir un evento entre páginas;
  dos consultas acotadas evitan el producto cartesiano de `Include` anidados.
- **Alternativas**: `GroupBy` con colecciones anidadas en una sola consulta (EF Core no lo
  traduce de forma eficiente en SQLite).

## R2. Pestañas Próximos y Pasados (FR-003, aclaración)

- **Decisión**: la pestaña depende solo de la hora de inicio vigente: Próximos =
  `FechaInicio > ahora` (incluidos los cancelados con su insignia, orden ascendente); Pasados =
  `FechaInicio <= ahora` (finalizados o cancelados, orden descendente). La pestaña viaja en la
  URL (`?pestana=proximos|pasados&pagina=`); por defecto, Próximos.
- **Razón**: aplica la aclaración (el cancelado sigue en Próximos hasta su fecha); funciona
  sin JavaScript y se puede compartir.

## R3. Estado mostrado (FR-004)

- **Decisión**: `EstadoEventoComprado` con precedencia Evento cancelado → Finalizado →
  Reprogramado → Vigente. Reprogramado muestra la fecha y el lugar nuevos destacados y los
  originales como referencia (`FechaOriginal`, `LugarOriginal` de 003).
- **Razón**: un evento reprogramado y luego cancelado debe verse como cancelado.

## R4. Privacidad (FR-001, FR-006, SC-003)

- **Decisión**: el `usuarioId` sale siempre del claim de la sesión (nunca de la URL ni del
  formulario) y todas las consultas filtran por `CompradorId`. El comprobante usa
  `GET /compras/{codigo}` de 005, que devuelve 404 "Compra no encontrada" si la compra no es
  del usuario (no 403, para no revelar que existe).
- **Razón**: impide enumerar compras ajenas.

## R5. Interfaz (US1, US4)

- **Decisión**: `tabs` de daisyUI como enlaces; una `card` por evento con banner actual
  (fallback genérico de 004 R6), nombre y banner enlazados a `/eventos/{id}` (FR-009),
  insignia de estado, lista de asientos "A-5 · VIP · ₡25.000" y un `collapse` "Ver compras"
  con código, fecha, asientos, total y enlace al comprobante. Formatos con `FormatoCostaRica`
  (004 R3).
- **Razón**: componentes existentes y sin JavaScript obligatorio.
