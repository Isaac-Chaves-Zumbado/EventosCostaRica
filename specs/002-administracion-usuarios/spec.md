# Feature Specification: Administración de Usuarios

**Feature Branch**: `002-administracion-usuarios`

**Created**: 2026-09-29

**Status**: Draft

**Input**: User description: "Pantalla exclusiva de administradores para crear, actualizar, desactivar/reactivar y mostrar usuarios: búsqueda, filtros por rol y estado, paginación, cambio de rol, restablecer contraseña y protección del último administrador."

## Clarifications

### Session 2026-10-07

- Q: Tras restablecer la contraseña, ¿el usuario debe cambiarla obligatoriamente en su
  siguiente inicio de sesión? → A: Sí; aplica tanto a contraseñas restablecidas como a la
  contraseña inicial de usuarios creados por un administrador.
- Q: Al restablecer la contraseña de un usuario, ¿se cierran sus sesiones abiertas? → A: Sí,
  todas sus sesiones se invalidan en su siguiente acción.
- Q: ¿Puede un administrador restablecer su propia contraseña desde la administración de
  usuarios? → A: No; para su propia contraseña usa Mi perfil, que exige la contraseña actual.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Consultar usuarios (Priority: P1)

El administrador ve la lista de usuarios del sistema, busca por nombre o correo y filtra por rol
y estado para encontrar rápidamente a una persona.

**Why this priority**: "Mostrar" es la base del CRUD de usuarios exigido por el enunciado; las
demás acciones parten de la lista.

**Independent Test**: Con los datos de demostración, abrir Administración > Usuarios, buscar un
cliente por parte de su correo y filtrar por "Desactivados".

**Acceptance Scenarios**:

1. **Given** un administrador, **When** abre la administración de usuarios, **Then** ve una
   tabla con nombre completo, correo, rol, estado y fecha de registro, 10 por página, ordenada
   por nombre.
2. **Given** un texto de búsqueda, **When** busca, **Then** ve solo usuarios cuyo nombre,
   apellidos o correo contienen el texto (sin distinguir mayúsculas ni tildes).
3. **Given** filtros de rol y/o estado, **When** los aplica, **Then** la lista y la paginación
   respetan ambos filtros junto con la búsqueda.
4. **Given** una búsqueda sin coincidencias, **When** se muestra la lista, **Then** ve "No se
   encontraron usuarios" y la opción de limpiar filtros.

---

### User Story 2 - Crear usuario (Priority: P1)

El administrador crea cuentas de cualquier rol (Cliente o Administrador) asignando una
contraseña inicial.

**Why this priority**: Es la única forma de crear nuevos administradores; parte del CRUD del
enunciado.

**Independent Test**: Crear un Administrador nuevo, cerrar sesión e iniciar sesión con él
verificando el menú de administración.

**Acceptance Scenarios**:

1. **Given** datos válidos (nombre, apellidos, correo, rol, contraseña inicial y
   confirmación), **When** el administrador guarda, **Then** se crea el usuario activo y ve
   "Usuario creado".
2. **Given** un correo ya existente (incluidos usuarios desactivados), **When** intenta crear,
   **Then** ve "Ya existe una cuenta con este correo".
3. **Given** una contraseña que no cumple la política, **When** intenta crear, **Then** ve las
   reglas incumplidas.
4. **Given** un usuario creado por un administrador, **When** inicia sesión por primera vez,
   **Then** debe cambiar su contraseña antes de usar cualquier otra función.

---

### User Story 3 - Editar usuario y cambiar rol (Priority: P1)

El administrador corrige nombre, apellidos y correo de un usuario y puede cambiar su rol entre
Cliente y Administrador.

**Why this priority**: "Actualizar" del CRUD exigido.

**Independent Test**: Cambiar un Cliente a Administrador y verificar que en su siguiente acción
ve el menú de administración.

**Acceptance Scenarios**:

1. **Given** un usuario existente, **When** el administrador guarda datos válidos, **Then** se
   actualizan y ve "Usuario actualizado".
2. **Given** un cambio de correo a uno ya usado por otra cuenta, **When** guarda, **Then** ve
   "Ya existe una cuenta con este correo".
3. **Given** un Cliente, **When** el administrador lo cambia a Administrador, **Then** el nuevo
   rol aplica a más tardar en la siguiente acción de ese usuario.
4. **Given** el administrador editándose a sí mismo, **When** intenta quitarse el rol
   Administrador, **Then** ve "No puedes quitarte tu propio rol de administrador".

---

### User Story 4 - Desactivar y reactivar usuarios (Priority: P1)

En lugar de borrar, el administrador desactiva cuentas (no pueden iniciar sesión, pero su
historial de compras se conserva) y puede reactivarlas.

**Why this priority**: Es el "borrar" del CRUD exigido, preservando los boletos comprados.

**Independent Test**: Desactivar un cliente con compras, verificar que no puede iniciar sesión y
que sus compras siguen en los reportes; reactivarlo y verificar que vuelve a entrar.

**Acceptance Scenarios**:

1. **Given** un usuario activo, **When** el administrador lo desactiva confirmando la acción,
   **Then** queda desactivado, su sesión abierta se cierra y ve "Usuario desactivado".
2. **Given** un usuario desactivado, **When** el administrador lo reactiva, **Then** puede
   volver a iniciar sesión.
3. **Given** el administrador intenta desactivarse a sí mismo, **When** confirma, **Then** ve
   "No puedes desactivar tu propia cuenta".
4. **Given** dos Administradores activos que se desactivan (o se cambian a Cliente) mutuamente
   al mismo tiempo, **When** se procesan ambas operaciones, **Then** solo una se aplica, la otra
   ve "El sistema debe tener al menos un administrador activo" y nunca quedan cero
   administradores activos.
5. **Given** un usuario desactivado con compras, **When** se consultan reportes o eventos,
   **Then** sus boletos siguen contando como vendidos.

---

### User Story 5 - Restablecer contraseña (Priority: P2)

Como no hay envío de correos, el administrador asigna una nueva contraseña a un usuario que la
olvidó.

**Why this priority**: Única vía de recuperación de acceso.

**Independent Test**: Restablecer la contraseña de un cliente e iniciar sesión con la nueva.

**Acceptance Scenarios**:

1. **Given** un usuario, **When** el administrador asigna una nueva contraseña válida con
   confirmación, **Then** la anterior deja de funcionar, se elimina cualquier bloqueo por
   intentos fallidos, todas las sesiones abiertas de ese usuario se cierran en su siguiente
   acción y ve "Contraseña restablecida".
2. **Given** una contraseña inválida, **When** intenta restablecer, **Then** ve las reglas
   incumplidas.
3. **Given** un usuario con contraseña restablecida, **When** inicia sesión con ella, **Then** es
   llevado a la pantalla obligatoria de cambio de contraseña y no puede usar otra función hasta
   completarla.
4. **Given** el administrador sobre su propia cuenta, **When** intenta restablecer su
   contraseña, **Then** ve "Para cambiar tu contraseña usa Mi perfil" y no hay cambios.

---

### Edge Cases

- Dos administradores intentan simultáneamente desactivarse mutuamente siendo los únicos dos:
  el sistema MUST garantizar que siempre quede al menos uno activo.
- Se edita un usuario que otro administrador acaba de modificar: se guardan los últimos datos
  enviados; si el usuario ya no existe, se informa "Usuario no encontrado".
- Se abre la edición de un identificador de usuario inexistente: "Usuario no encontrado".
- Página solicitada fuera de rango en la paginación: se muestra la última página válida.
- Un Cliente intenta cualquier acción de esta pantalla: "Acceso denegado".
- Correos editados con mayúsculas o espacios: se normalizan igual que en el registro.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Solo usuarios con rol Administrador MUST acceder a la administración de usuarios.
- **FR-002**: El sistema MUST listar usuarios paginados (10 por página) con nombre completo,
  correo, rol, estado y fecha de registro.
- **FR-003**: El sistema MUST permitir buscar por nombre, apellidos o correo y filtrar por rol y
  estado, combinables.
- **FR-004**: El administrador MUST poder crear usuarios de cualquier rol con contraseña inicial
  que cumpla la política de contraseñas de la spec 001.
- **FR-005**: El administrador MUST poder editar nombre, apellidos, correo y rol de un usuario.
- **FR-006**: El sistema MUST mantener la unicidad del correo en creación y edición, incluidos
  usuarios desactivados.
- **FR-007**: El sistema MUST reemplazar el borrado por desactivación; un usuario desactivado no
  puede iniciar sesión y su historial se conserva.
- **FR-008**: El administrador MUST poder reactivar usuarios desactivados.
- **FR-009**: Un administrador MUST NOT poder desactivarse, quitarse el rol ni restablecer su
  propia contraseña desde la administración de usuarios (para esto último usa Mi perfil).
- **FR-010**: El sistema MUST garantizar que exista siempre al menos un Administrador activo.
- **FR-011**: El administrador MUST poder restablecer la contraseña de cualquier otro usuario,
  lo que además elimina bloqueos por intentos fallidos e invalida todas las sesiones abiertas
  de ese usuario.
- **FR-012**: Toda acción de desactivar o reactivar MUST pedir confirmación.
- **FR-013**: Los cambios de rol y estado MUST aplicarse a la sesión del usuario afectado a más
  tardar en su siguiente acción.
- **FR-014**: Toda contraseña asignada por un administrador (inicial al crear o restablecida)
  MUST marcar al usuario como "debe cambiar contraseña"; en su siguiente inicio de sesión el
  sistema MUST exigir el cambio (contraseña actual, nueva y confirmación, con la política de la
  spec 001) antes de permitir cualquier otra función, y la nueva MUST ser distinta de la
  asignada.

### Key Entities

- **Usuario**: definido en spec 001. Esta funcionalidad gestiona sus datos, rol y estado;
  añade fecha de registro visible y el indicador "debe cambiar contraseña".

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Un administrador encuentra a un usuario específico en menos de 10 segundos usando
  búsqueda o filtros.
- **SC-002**: Crear un usuario toma menos de 1 minuto.
- **SC-003**: En ningún escenario el sistema queda sin administradores activos (0 casos).
- **SC-004**: El 100 % de las compras de usuarios desactivados se conservan en reportes y
  ocupación.

## Assumptions

- No hay auditoría detallada de quién modificó a quién; basta con el registro de eventos
  técnicos del sistema.
- El administrador comunica personalmente la contraseña inicial o restablecida al usuario; es
  temporal porque el usuario debe cambiarla al entrar.
- La eliminación física de usuarios queda fuera de alcance.
