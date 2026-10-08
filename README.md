# Eventos Costa Rica

Sistema web para publicar eventos y vender entradas (selección de asientos, sin pago).
Proyecto final del curso SC-701 Programación Avanzada — Universidad Fidélitas.

> Este README es el documento de entrega exigido por el enunciado. Se actualiza en cada PR que
> agregue un paquete, proyecto o patrón (ver `.specify/memory/constitution.md`).

## 1. Integrantes

| Nombre | Correo |
|--------|--------|
| Isaac Chaves Zumbado | isaacchaves900@gmail.com |
| _Pendiente_ | |
| _Pendiente_ | |

## 2. Repositorio

_Pendiente: enlace de GitHub (agregar al profesor: Richard.arce.vargas@gmail.com)._

## 3. Especificación básica

### 3.1 Arquitectura

Clean Architecture sobre .NET 10:

| Proyecto | Responsabilidad |
|----------|-----------------|
| `EventosCostaRica.Domain` | Entidades y reglas de negocio |
| `EventosCostaRica.Application` | Servicios, DTOs, validaciones, interfaces, `Respuesta<T>` |
| `EventosCostaRica.Infrastructure` | EF Core + SQLite, Identity, repositorios, archivos |
| `EventosCostaRica.Web` | ASP.NET Core MVC (Razor) |
| `EventosCostaRica.UnitTests` | Pruebas unitarias xUnit v3 + NSubstitute (Domain y servicios) |
| `EventosCostaRica.IntegrationTests` | Pruebas de integración: SQLite en memoria + `WebApplicationFactory` |

Regla de dependencias: Web → Application → Domain; Infrastructure → Application y Domain.
Diagramas en [`docs/diagramas/`](docs/diagramas/) (C4, ER, clases, estados, flujos, casos de uso).

### 3.2 Paquetes NuGet

Versiones centralizadas en [`Directory.Packages.props`](Directory.Packages.props).

| Paquete | Versión | Proyecto | Uso |
|---|---|---|---|
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.12 | Infrastructure | Persistencia SQLite (Code-First) |
| Microsoft.EntityFrameworkCore.Design | 10.0.12 | Infrastructure, Web | Migraciones |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.12 | Infrastructure | Usuarios, roles, contraseñas, bloqueo |
| AutoMapper | 16.2.0 | Application | Mapeo entidad ↔ DTO (perfiles, `ProjectTo`) |
| FluentValidation (+ DependencyInjectionExtensions) | 12.1.1 | Application | Validación de DTOs |
| xunit.v3 | 4.0.1 | Pruebas | Framework de pruebas (Microsoft Testing Platform) |
| NSubstitute (+ Analyzers) | 6.2.0 | Pruebas | Dobles de prueba |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.12 | IntegrationTests | `WebApplicationFactory` |
| Microsoft.Extensions.TimeProvider.Testing | 10.10.0 | Pruebas | `FakeTimeProvider` |

Front-end sin Node: Tailwind CSS 4.3.3 (CLI standalone) + daisyUI 5.7.47 (`scripts/tailwind.ps1`)
y Alpine.js 3.17.4 (archivo local en `wwwroot/lib`).

### 3.3 Principios SOLID y patrones de diseño

| Principio / patrón | Dónde |
|---|---|
| **S**RP | Controladores delgados que solo traducen `Respuesta<T>`; reglas en entidades; validación en validadores |
| **O**CP | Nuevos módulos se agregan con su servicio, repositorio y perfil sin modificar los existentes |
| **L**SP | `Repositorio<T>` y repositorios específicos sustituibles por sus interfaces (pruebas con NSubstitute) |
| **I**SP | Interfaces pequeñas por responsabilidad (`IServicioCuenta`, `IServicioPerfil`, `IRepositorioUsuarios`, `IServicioIdentidad`) |
| **D**IP | Application define abstracciones (`IRepositorio<T>`, `IUnidadDeTrabajo`, `IServicioIdentidad`); Infrastructure las implementa |
| Repository + Unit of Work | `IRepositorio<T>`, `IUnidadDeTrabajo`, `ITransaccion` |
| Result | `Respuesta<T>` (Application) y `Resultado` (Domain): sin excepciones para reglas de negocio |
| Dependency Injection / Options | Registro en `DependencyInjection.cs`; `OpcionesAdministradorInicial`, `OpcionesDatosDemo` |
| Factory | `Usuario.RegistrarCliente`, `FabricaPrincipalUsuario` (claims de sesión) |
| Filter / Middleware | `FiltroCambioContrasenaObligatorio`, `ManejadorExcepcionesGlobal` (`IExceptionHandler`) |
| Transacción inmediata para invariantes | Último administrador activo protegido con `BEGIN IMMEDIATE` en SQLite (spec 002) |
| Normalización para búsqueda | `NormalizadorTexto` + columnas `BusquedaNormalizada` (búsqueda sin tildes traducida a SQL) |
| Projection (AutoMapper `ProjectTo`) | Listados mapeados entidad → DTO en la consulta SQL (`PerfilMapeoIdentidad`) |
| Global Query Filter (borrado lógico) | `Evento` eliminado oculto por defecto; filtro "Eliminados" con `IgnoreQueryFilters` (spec 003) |
| Strategy / validación de archivos | `AlmacenamientoArchivosLocal` + `FirmasArchivo` (extensión, MIME y firma de bytes) detrás de `IAlmacenamientoArchivos` |
| Aggregate (DDD) | `Evento` con sus `Zona`: reglas de distribución, edición con ventas y reprogramación en la raíz |
| Idempotency Key | `TokenCompra` del resumen guardado como `TokenIdempotencia` (único por comprador): reenviar la confirmación devuelve la misma compra (spec 005) |
| Transacción + índice único | Compra dentro de `BEGIN IMMEDIATE` y `UNIQUE (EventoId, Fila, Numero)` en `Boletos`: un asiento nunca se vende dos veces |
| Post/Redirect/Get | Confirmar redirige a `GET /compras/{codigo}`: recargar el comprobante no repite la compra |
| Builder | `EscritorCsv` (`Encabezados().Fila()...ObtenerBytes()`): CSV con `;`, BOM, comillas y protección contra inyección de fórmulas (spec 007) |
| Read model / agregación en SQL | `IRepositorioCartelera`, `IRepositorioMisBoletos` e `IRepositorioReportes`: consultas de solo lectura con `ProjectTo`, `COUNT` y `SUM` en la base |

## 4. Cómo ejecutar

Ver [`specs/001-acceso-usuarios/quickstart.md`](specs/001-acceso-usuarios/quickstart.md):
`./scripts/tailwind.ps1`, configurar user-secrets del administrador inicial, `dotnet test` y
`dotnet run --project src/EventosCostaRica.Web`.

## Flujo de trabajo

- Ramas: `main` ← `dev` ← `feature/###-nombre`, integración por Pull Request.
- Desarrollo guiado por Spec Kit: `/speckit-specify` → `/speckit-plan` → `/speckit-tasks` →
  `/speckit-implement`.
