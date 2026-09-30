# Eventos Costa Rica Constitution

## Core Principles

### I. Clean Architecture y Mantenibilidad

- La solución DEBE separarse en `EventosCostaRica.Domain`, `.Application`, `.Infrastructure`,
  `.Web` (MVC), `.UnitTests` e `.IntegrationTests`.
- Las dependencias DEBEN apuntar hacia adentro: Domain no referencia a ningún proyecto ni
  paquete de infraestructura; Application solo referencia a Domain y define las interfaces
  (repositorios, `IUnidadDeTrabajo`, `IServicioIdentidad`, `IAlmacenamientoArchivos`);
  Infrastructure las implementa (EF Core, Identity, archivos); Web compone todo en `Program.cs`.
- Los controladores DEBEN ser delgados: reciben la petición, invocan un servicio de Application
  y traducen la `Respuesta<T>` a vista/ModelState. NO DEBEN contener lógica de negocio ni usar
  el `DbContext`.
- Acceso a datos: repositorio base genérico `IRepositorio<T>` + repositorios específicos por
  agregado + `IUnidadDeTrabajo` para confirmar cambios y transacciones.
- Las vistas consumen DTOs de Application; los ViewModels existen solo en Web para pantallas
  compuestas. El mapeo entidad↔DTO se hace con perfiles de AutoMapper.
- Toda dependencia externa (hora, archivos, identidad) DEBE estar detrás de una abstracción
  inyectada (`TimeProvider`, interfaces de Application).

**Razón**: aislar el negocio de la tecnología permite cambiar UI, base de datos o almacenamiento
sin tocar reglas, facilita pruebas y cumple SOLID (en especial SRP y DIP).

### II. Patrón Respuesta<T> y Manejo de Errores

- Todo método público de un servicio de Application DEBE devolver
  `Respuesta<T>` con `EsCorrecto`, `Mensaje`, `Codigo` y `Dato`, incluidas las consultas.
- Códigos estándar: 200 éxito, 400 validación o regla de negocio, 401/403 acceso,
  404 no encontrado, 409 conflicto, 500 error inesperado. Un recurso inexistente DEBE
  devolver 404; NUNCA un objeto vacío ni `null`.
- Las reglas de negocio y validaciones NO DEBEN lanzar excepciones. Las excepciones se
  reservan para fallos inesperados, capturados por un `IExceptionHandler` global que registra
  el error con `ILogger` y muestra una respuesta 500 sin detalles internos.
- La validación de formato de DTOs DEBE hacerse con FluentValidation en Application; las
  reglas de negocio DEBEN vivir como métodos de las entidades de Domain.

**Razón**: un contrato de respuesta uniforme hace el flujo de errores predecible, testeable y
evita usar excepciones como control de flujo.

### III. Integridad de Datos

- Un asiento NUNCA puede venderse dos veces: índice único (`EventoId`, `Fila`, `Numero`) en
  base de datos + compra dentro de una transacción. La disponibilidad se valida al confirmar;
  un choque DEBE devolver 409 indicando los asientos en conflicto.
- Eventos: borrado lógico (`Eliminado`, `FechaEliminacion`) con Global Query Filter de
  EF Core. Usuarios: se desactivan (`Activo = false` + lockout), no se borran. El historial de
  boletos DEBE conservarse.
- El esquema DEBE gestionarse Code-First con migraciones versionadas y datos semilla
  (roles y administrador inicial).
- Las fechas se manejan en hora de Costa Rica; la hora actual DEBE obtenerse de
  `TimeProvider` inyectado, nunca de `DateTime.Now`.
- Se DEBEN validar duplicados (ids, correos, asientos) antes de persistir.

**Razón**: la venta de asientos es la operación crítica del sistema; la garantía debe estar en
la base de datos, no solo en el código.

### IV. Calidad de Código y Pruebas

- Convenciones C#: PascalCase para tipos y miembros, `_camelCase` para campos privados,
  prefijo `I` en interfaces, sufijo `Async` en métodos asíncronos. Identificadores de dominio en
  español sin "ñ" (`Evento`, `ObtenerEventosAsync`); términos técnicos en inglés
  (`Repository`, `Dto`, `Controller`).
- Todo acceso a E/S DEBE ser asíncrono y propagar `CancellationToken`; las lecturas DEBEN usar
  `AsNoTracking`.
- Todos los proyectos DEBEN compilar con `Nullable` habilitado, `TreatWarningsAsErrors`,
  analizadores .NET y `.editorconfig`.
- Pruebas unitarias (xUnit + NSubstitute) obligatorias para reglas de Domain y servicios de
  Application, cubriendo caminos de éxito y de error de `Respuesta<T>`.
- Pruebas de integración (xUnit + SQLite en memoria) obligatorias para: unicidad de asientos,
  compra concurrente, filtro de borrado lógico y aplicación de migraciones.

**Razón**: la unitaria valida la lógica rápido y aislada; la integración valida garantías que
solo existen en la base de datos y que un mock no puede probar.

### V. Documentación y Diagramas

- Toda API pública (clases, interfaces, métodos) DEBE tener comentarios XML `///` con
  propósito, parámetros y retorno.
- Cada funcionalidad DEBE documentarse en su spec/plan de Spec Kit e incluir diagramas Mermaid
  de secuencia (Controller → Servicio → Repositorio → BD, con caminos de error) y de flujo de
  usuario.
- `docs/` DEBE mantener en Mermaid: arquitectura (C4), ER de base de datos, casos de uso por
  rol, flujos de usuario, clases de Domain e interfaces, y estados de Evento y Asiento.
- El ER DEBE actualizarse con cada migración; ninguna funcionalidad se integra con
  documentación o diagramas desactualizados.

**Razón**: el equipo debe dominar y defender cada parte del sistema; los diagramas como texto
versionado evolucionan junto al código.

## Stack y Restricciones Técnicas

- **Plataforma**: .NET 10, ASP.NET Core MVC con Razor, EF Core 10 + SQLite (cadena de conexión
  relativa, sin rutas absolutas).
- **Seguridad**: ASP.NET Core Identity con cookie; `ApplicationUser` vive en Infrastructure.
  Roles `Administrador` y `Cliente`. Registro público crea solo Clientes; el administrador puede
  crear usuarios de cualquier rol. Autorización por rol en cada acción y antiforgery en todo
  formulario.
- **Librerías**: AutoMapper (licencia configurada), FluentValidation, xUnit, NSubstitute.
- **UI**: Tailwind CSS v4 (CLI standalone, sin Node) + daisyUI + Alpine.js.
- **Archivos**: banners en `wwwroot/uploads/eventos` con nombre GUID, validando tipo
  (jpg/png/webp) y tamaño máximo, detrás de `IAlmacenamientoArchivos`.
- **Configuración**: Options pattern; secretos (credenciales del admin semilla) en user-secrets
  o variables de entorno, nunca en Git. Logging con `ILogger`.
- **Alcance obligatorio del enunciado**: login y registro; administración de usuarios y de
  eventos (solo Administrador); inicio con próximos eventos; detalle de evento (fecha, lugar,
  banner, vendido o no); compra de asientos sobre ~100 asientos (10×10) sin pago; "Mis
  boletos" (evento, fecha, asientos); menú de navegación con submenú de reportes para
  Administrador.

## Flujo de Desarrollo y Quality Gates

- **Ramas**: `main` ← `dev` ← `feature/###-nombre`. Toda integración a `dev` y `main` DEBE
  hacerse por Pull Request revisado por al menos otro integrante. Commits en español con
  Conventional Commits (`feat:`, `fix:`, `docs:`, `test:`, `refactor:`).
- **Gates de PR**: compila sin warnings, todas las pruebas pasan, documentación y diagramas
  actualizados, y cumplimiento de esta constitución verificado.
- **Entrega**: `readme.md` con integrantes, enlace al repositorio, arquitectura, paquetes NuGet
  y principios SOLID/patrones usados, actualizado en cada PR que agregue un paquete o patrón;
  profesor agregado al repositorio de GitHub; primer avance en semana 9 y entrega del `.zip`
  en semana 14.

## Governance

- Esta constitución prevalece sobre cualquier otra práctica del proyecto. Toda enmienda DEBE
  hacerse por PR aprobado por el equipo, indicando motivo e impacto.
- Versionado semántico: MAJOR al eliminar o redefinir un principio; MINOR al agregar un
  principio o sección; PATCH para aclaraciones de redacción.
- `/speckit-plan` DEBE pasar el Constitution Check y `/speckit-analyze` DEBE ejecutarse antes de
  implementar; toda desviación DEBE justificarse en la sección Complexity Tracking del plan.
- Guía de apoyo en tiempo de desarrollo: skills en `.claude/skills` (`dotnet-best-practices`,
  `dotnet-backend-patterns`, `optimizing-ef-core-queries`, `csharp-xunit`, `daisyui`,
  `design-doc-mermaid`).

**Version**: 1.0.0 | **Ratified**: 2026-09-29 | **Last Amended**: 2026-09-29
