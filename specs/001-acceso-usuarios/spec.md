# Feature Specification: Acceso de Usuarios

**Feature Branch**: `001-acceso-usuarios`

**Created**: 2026-09-29

**Status**: Draft

**Input**: User description: "Registro público de clientes, inicio y cierre de sesión, bloqueo por intentos fallidos, menú de navegación según rol (con submenú de reportes para administradores), Mi perfil (editar nombre/apellidos y cambiar contraseña) y administrador inicial del sistema."

## Clarifications

### Session 2026-10-07

- Q: ¿Tras cuánto tiempo de inactividad expira la sesión? → A: 30 minutos de inactividad,
  con expiración deslizante (cada acción renueva el plazo).
- Q: ¿El login tiene opción "Recordarme" para mantener la sesión al cerrar el navegador? →
  A: No; la sesión termina al cerrar el navegador o tras 30 minutos de inactividad.
- Q: Al cambiar la contraseña, ¿qué pasa con las otras sesiones abiertas del usuario? → A: Se
  invalidan en su siguiente acción; la sesión actual permanece abierta.
- Q: ¿En qué entornos se cargan los datos de demostración? → A: Según configuración: roles y
  administrador inicial siempre; datos de demostración solo si un ajuste los activa (activado
  por defecto en el entorno de desarrollo).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Iniciar y cerrar sesión (Priority: P1)

Una persona con cuenta ingresa su correo y contraseña para acceder al sistema y, al terminar,
cierra su sesión. Según su rol ve las opciones que le corresponden.

**Why this priority**: Es la puerta de entrada al sistema; sin identificación no hay compras,
"Mis boletos" ni administración. Es el módulo "Log In" del enunciado.

**Independent Test**: Con el administrador inicial, iniciar sesión, verificar que el menú
muestra las opciones de administración y cerrar sesión volviendo al estado de visitante.

**Acceptance Scenarios**:

1. **Given** un usuario activo con credenciales válidas, **When** inicia sesión, **Then** accede
   al sistema y es dirigido a la página de inicio (o a la página protegida que intentaba abrir).
2. **Given** un correo inexistente o una contraseña incorrecta, **When** intenta iniciar sesión,
   **Then** ve el mensaje genérico "Correo o contraseña incorrectos" sin revelar cuál dato falló.
3. **Given** un usuario con sesión iniciada, **When** cierra sesión, **Then** vuelve a ser
   visitante y las páginas protegidas le solicitan iniciar sesión.
4. **Given** un usuario desactivado por un administrador, **When** intenta iniciar sesión con
   credenciales correctas, **Then** se le niega el acceso con el mensaje "Tu cuenta está
   desactivada. Contacta a un administrador".
5. **Given** un usuario marcado "debe cambiar contraseña" (contraseña asignada por un
   administrador, spec 002), **When** inicia sesión correctamente, **Then** es llevado a la
   pantalla obligatoria de cambio de contraseña y no puede usar otra función hasta completarla.

---

### User Story 2 - Registrarse como cliente (Priority: P1)

Un visitante crea su propia cuenta indicando nombre, apellidos, correo y contraseña, y queda
automáticamente con el rol Cliente y con la sesión iniciada.

**Why this priority**: Permite que el público compre entradas sin depender de un administrador.

**Independent Test**: Registrar una cuenta nueva, verificar que queda con sesión iniciada, con
rol Cliente y sin acceso a opciones de administración.

**Acceptance Scenarios**:

1. **Given** un visitante, **When** completa el registro con datos válidos, **Then** se crea su
   cuenta con rol Cliente, se inicia su sesión y es dirigido al inicio.
2. **Given** un correo ya registrado (sin importar mayúsculas/minúsculas), **When** intenta
   registrarse, **Then** ve "Ya existe una cuenta con este correo" y no se crea la cuenta.
3. **Given** una contraseña que no cumple la política, **When** intenta registrarse, **Then** ve
   qué reglas no cumple y conserva los demás datos escritos.
4. **Given** la confirmación de contraseña no coincide, **When** envía el registro, **Then** ve
   "Las contraseñas no coinciden".

---

### User Story 3 - Navegación según rol (Priority: P1)

Cada tipo de usuario ve un menú con únicamente las opciones que puede usar. El administrador
tiene además un submenú "Reportes".

**Why this priority**: El enunciado exige un menú de selección de opciones con submenú para
reportes; además es la base de la autorización visible.

**Independent Test**: Iniciar sesión con cada rol y comparar el menú con la tabla de opciones.

**Acceptance Scenarios**:

1. **Given** un visitante, **When** abre cualquier página, **Then** el menú muestra: Inicio,
   Iniciar sesión y Registrarse.
2. **Given** un Cliente con sesión, **When** abre cualquier página, **Then** el menú muestra:
   Inicio, Mis boletos, Mi perfil y Cerrar sesión.
3. **Given** un Administrador con sesión, **When** abre cualquier página, **Then** el menú
   muestra: Inicio, Mis boletos, Administración (Usuarios, Eventos, Categorías), Reportes
   (Ocupación, Ingresos, Ventas por categoría), Mi perfil y Cerrar sesión.
4. **Given** un Cliente, **When** escribe directamente la dirección de una página de
   administración, **Then** ve una página de "Acceso denegado" y no la información.

---

### User Story 4 - Protección contra intentos fallidos (Priority: P2)

Tras varios intentos fallidos seguidos, la cuenta se bloquea temporalmente para impedir
adivinar contraseñas.

**Why this priority**: Seguridad básica esperada; se evalúa en la exposición (apartado de
seguridad).

**Independent Test**: Fallar 5 veces la contraseña de una cuenta y verificar que el 6.º intento,
aun con la contraseña correcta, es rechazado durante 15 minutos.

**Acceptance Scenarios**:

1. **Given** una cuenta con 4 intentos fallidos consecutivos, **When** falla el 5.º, **Then** la
   cuenta queda bloqueada 15 minutos y se informa "Cuenta bloqueada temporalmente por
   intentos fallidos. Intenta de nuevo más tarde".
2. **Given** una cuenta bloqueada, **When** pasan 15 minutos, **Then** puede iniciar sesión
   normalmente.
3. **Given** una cuenta con intentos fallidos previos, **When** inicia sesión correctamente
   antes del bloqueo, **Then** el contador de intentos se reinicia.

---

### User Story 5 - Mi perfil (Priority: P2)

Cada usuario con sesión consulta sus datos, edita su nombre y apellidos y cambia su contraseña
indicando la actual.

**Why this priority**: Autonomía del usuario sobre sus datos; complementa el registro.

**Independent Test**: Cambiar nombre y contraseña, cerrar sesión e iniciar con la nueva
contraseña verificando el nombre actualizado en el menú.

**Acceptance Scenarios**:

1. **Given** un usuario con sesión, **When** abre Mi perfil, **Then** ve nombre, apellidos,
   correo y rol; el correo y el rol no son editables.
2. **Given** datos válidos, **When** guarda cambios de nombre/apellidos, **Then** se actualizan
   y ve "Perfil actualizado".
3. **Given** la contraseña actual correcta y una nueva válida, **When** cambia la contraseña,
   **Then** la nueva queda vigente, la anterior deja de funcionar, su sesión actual sigue
   abierta y cualquier otra sesión suya (otro navegador o dispositivo) se cierra en su
   siguiente acción.
4. **Given** una contraseña actual incorrecta, **When** intenta cambiarla, **Then** ve
   "La contraseña actual no es correcta" y no hay cambios.

---

### User Story 6 - Administrador inicial (Priority: P1)

Al instalar el sistema por primera vez existe un administrador activo con el que se puede
comenzar a operar, junto con datos de demostración.

**Why this priority**: Sin él nadie podría administrar (el registro público solo crea
clientes).

**Independent Test**: Instalar desde cero e iniciar sesión con el administrador configurado.

**Acceptance Scenarios**:

1. **Given** un sistema recién instalado, **When** se inicia por primera vez, **Then** existe un
   administrador activo con las credenciales definidas en la configuración privada del equipo.
2. **Given** un sistema ya inicializado, **When** se reinicia, **Then** no se duplican el
   administrador ni los datos de demostración.
3. **Given** el ajuste de datos de demostración desactivado, **When** se inicia por primera
   vez, **Then** solo existen los roles y el administrador inicial (sin clientes, eventos ni
   compras de ejemplo).

---

### Edge Cases

- Correo con espacios o mayúsculas: se normaliza (sin espacios al inicio/fin, comparación sin
  distinguir mayúsculas) para login, registro y unicidad.
- Un usuario con sesión abierta es desactivado por un administrador: en su siguiente acción es
  expulsado de la sesión y ve el mensaje de cuenta desactivada.
- Un usuario con sesión cambia de rol (por un administrador): el nuevo rol aplica a más tardar
  en su siguiente acción.
- Un usuario con sesión iniciada abre Iniciar sesión o Registrarse: es redirigido al inicio.
- La dirección de retorno tras iniciar sesión apunta a un sitio externo: se ignora y se dirige
  al inicio.
- Envío del formulario de login/registro sin datos: se muestran los campos obligatorios
  faltantes.
- Nombre o apellidos con solo espacios o más de 100 caracteres: se rechazan.
- La sesión permanece inactiva 30 minutos: expira y se solicita iniciar sesión de nuevo; al
  hacerlo, el usuario vuelve a la página que intentaba abrir.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El sistema MUST permitir iniciar sesión con correo y contraseña.
- **FR-002**: El sistema MUST mostrar un único mensaje genérico ante credenciales inválidas.
- **FR-003**: El sistema MUST permitir cerrar sesión desde cualquier página.
- **FR-004**: El sistema MUST impedir el acceso a usuarios desactivados, incluso con sesión ya
  abierta.
- **FR-005**: El sistema MUST bloquear la cuenta 15 minutos tras 5 intentos fallidos
  consecutivos y reiniciar el contador tras un inicio exitoso.
- **FR-006**: Los visitantes MUST poder registrarse indicando nombre, apellidos, correo,
  contraseña y confirmación; la cuenta creada MUST tener siempre el rol Cliente.
- **FR-007**: El sistema MUST rechazar correos duplicados, comparando sin distinguir
  mayúsculas/minúsculas.
- **FR-008**: Las contraseñas MUST tener al menos 8 caracteres e incluir una mayúscula, una
  minúscula y un número.
- **FR-009**: Nombre y apellidos MUST ser obligatorios, de 1 a 100 caracteres no vacíos; el
  correo MUST tener formato válido y máximo 150 caracteres.
- **FR-010**: El sistema MUST mostrar un menú de navegación según el rol (visitante, Cliente,
  Administrador) con un submenú "Reportes" exclusivo para Administrador.
- **FR-011**: El sistema MUST negar con una página de "Acceso denegado" cualquier acceso a
  funciones no permitidas para el rol, aunque se ingrese la dirección directamente.
- **FR-012**: Todo usuario con sesión MUST poder ver su perfil y editar nombre y apellidos; el
  correo y el rol no son editables por el propio usuario.
- **FR-013**: Todo usuario con sesión MUST poder cambiar su contraseña indicando la actual;
  al hacerlo, el sistema MUST invalidar sus demás sesiones abiertas y conservar la actual.
- **FR-014**: El sistema MUST crear, solo la primera vez, los roles y un administrador inicial
  cuyas credenciales provienen de configuración privada (no del código fuente). Los datos de
  demostración (2 clientes, categorías y ~8 eventos que cubren todos los estados, con compras
  de ejemplo) MUST cargarse solo cuando un ajuste de configuración lo active; el ajuste está
  activado por defecto en el entorno de desarrollo y desactivado en los demás.
- **FR-015**: Tras iniciar sesión, el sistema MUST devolver al usuario a la página protegida que
  intentaba abrir, solo si pertenece al propio sistema.
- **FR-016**: Las sesiones MUST expirar tras 30 minutos de inactividad; cada acción del
  usuario renueva el plazo (expiración deslizante). La sesión MUST terminar al cerrar el
  navegador; no existe la opción "Recordarme".
- **FR-018**: Tras iniciar sesión, un usuario marcado "debe cambiar contraseña" (spec 002
  FR-014) MUST cambiarla antes de acceder a cualquier otra función, salvo cerrar sesión.
- **FR-017**: Todo el contenido MUST estar en español y la interfaz MUST ser utilizable en
  celular y computadora, con modo claro/oscuro.

### Key Entities

- **Usuario**: persona con acceso al sistema. Atributos: nombre, apellidos, correo (único,
  identificador de acceso), contraseña (nunca almacenada en texto plano), rol, estado
  (activo/desactivado), intentos fallidos, fin de bloqueo e indicador "debe cambiar
  contraseña" (spec 002).
- **Rol**: Cliente o Administrador. Un usuario tiene exactamente un rol.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Un visitante completa el registro en menos de 1 minuto.
- **SC-002**: Un usuario inicia sesión en menos de 15 segundos.
- **SC-003**: El 100 % de las páginas de administración niegan el acceso a Clientes y
  visitantes.
- **SC-004**: El 6.º intento tras 5 fallos consecutivos es rechazado en el 100 % de los casos
  durante los 15 minutos de bloqueo.
- **SC-005**: Ninguna contraseña es legible en el almacenamiento del sistema.
- **SC-006**: Tras una instalación limpia, el administrador inicial puede iniciar sesión sin
  pasos manuales adicionales.

## Assumptions

- No hay envío de correos: no existe verificación de correo ni "olvidé mi contraseña"; un
  administrador restablece contraseñas (ver spec 002).
- La configuración privada del administrador inicial la maneja cada integrante en su equipo.
- Los datos de demostración se usan para la exposición y pueden eliminarse sin afectar la
  lógica.
- El visitante anónimo puede ver inicio y detalle de eventos (spec 004); solo requiere sesión
  para comprar.
