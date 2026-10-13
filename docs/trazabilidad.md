# Trazabilidad: Enunciado → Especificaciones

Cada exigencia de `Enunciado_Proyecto.md` apunta a la especificación y los requisitos
funcionales (FR) que la cubren. Se actualiza si cambia alguna spec.

## Módulos del enunciado

| Exigencia del enunciado | Spec | Requisitos | Historias |
|---|---|---|---|
| **Log In** — "Permite ingresar a los usuarios" | 001 | FR-001 a FR-005, FR-015, FR-016, FR-018 | US1, US4 |
| Dos tipos de usuario: administradores y clientes | 001, 002 | 001 FR-006, FR-010, FR-011 · 002 FR-004, FR-005 | 001 US2, US3 |
| **Administración de usuarios** — crear | 002 | FR-004, FR-006, FR-014 | US2 |
| Administración de usuarios — actualizar | 002 | FR-005, FR-006, FR-013 | US3 |
| Administración de usuarios — borrar | 002 | FR-007 a FR-010, FR-012 (desactivación) | US4 |
| Administración de usuarios — mostrar | 002 | FR-002, FR-003 | US1 |
| Solo rol administrador en administración de usuarios | 002 | FR-001 | — |
| **Administración de eventos** — crear | 003 | FR-002 a FR-006 | US1, US2 |
| Administración de eventos — actualizar | 003 | FR-009 a FR-013 | US4 |
| Administración de eventos — borrar | 003 | FR-014, FR-019 (borrado lógico/cancelación) | US5 |
| Administración de eventos — mostrar | 003 | FR-016 | US3 |
| Solo rol administrador en administración de eventos | 003 | FR-001 | — |
| **Página de inicio** — lista de próximos eventos para admin y cliente | 004 | FR-001 a FR-004 | US1, US2 |
| **Detalle de evento** — fecha, lugar, banner, vendido o no | 004 | FR-005, FR-006, FR-008 | US3 |
| Avanzar a compra si no está vendido y ver asientos disponibles | 004, 005 | 004 FR-006, FR-007 · 005 FR-002 | 004 US3 · 005 US1 |
| ~100 personas, distribución de asientos (ej. 10×10) | 003, 005 | 003 FR-003, FR-004 · 005 FR-002 | 003 US1 · 005 US1 |
| **Compra de boletos** — escoger asientos y comprarlos | 005 | FR-001 a FR-011, FR-016 | US1, US2, US3 |
| "No se hará la parte del pago" | 005 | FR-013 | — |
| **Ver mis boletos** — admin y cliente: evento, fecha y asientos | 006 | FR-001 a FR-009 | US1 a US4 |

## Consideraciones generales del enunciado

| Consideración | Cobertura |
|---|---|
| Validaciones necesarias, como no repetir IDs | Correo único (001 FR-007, 002 FR-006); nombre de evento por fecha (003 FR-005); nombre de categoría (003 FR-017); un boleto activo por asiento (005 FR-006); compra no duplicada (005 FR-014) |
| Menú de selección de opciones | 001 FR-010, US3 |
| Submenú para reportes | 001 FR-010 · 007 FR-002 |
| Reportes | 007 FR-003 a FR-010 |
| Convenciones de naming, coding y style | Constitución, principio IV |
| readme con integrantes, repositorio, arquitectura, paquetes, SOLID/patrones | Constitución, "Flujo de Desarrollo y Quality Gates"; `README.md` |
| Apartado de seguridad (exposición) | 001 FR-002, FR-004, FR-005, FR-008, FR-011, FR-014 · 002 FR-009, FR-010, FR-011, FR-014 · 006 FR-006 |

## Diagramas de negocio

- Casos de uso por rol: [diagramas/casos-de-uso.md](diagramas/casos-de-uso.md)
- Flujos de usuario: [diagramas/flujos-usuario.md](diagramas/flujos-usuario.md)
- Estados (evento, asiento, boleto, usuario, categoría): [diagramas/estados.md](diagramas/estados.md)

Los diagramas técnicos (arquitectura C4, ER, clases, secuencias) se generan en cada
`/speckit-plan`, según la constitución (principio V).
