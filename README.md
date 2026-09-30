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
| `EventosCostaRica.UnitTests` / `.IntegrationTests` | Pruebas xUnit |

_Se completa al crear la solución._

### 3.2 Paquetes NuGet

_Se completa conforme se agreguen._

### 3.3 Principios SOLID y patrones de diseño

_Se completa conforme se implementen._

## Flujo de trabajo

- Ramas: `main` ← `dev` ← `feature/###-nombre`, integración por Pull Request.
- Desarrollo guiado por Spec Kit: `/speckit-specify` → `/speckit-plan` → `/speckit-tasks` →
  `/speckit-implement`.
