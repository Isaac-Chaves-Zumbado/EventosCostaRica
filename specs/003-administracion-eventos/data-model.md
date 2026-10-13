# Data Model: Administración de Eventos y Categorías

**Feature**: `003-administracion-eventos` | **Fecha**: 2026-10-07

## Entidad `Categoria` (Domain/Eventos)

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | `int` | Identidad |
| `Nombre` | `string` | 2–50, se recorta |
| `NombreNormalizado` | `string` | `NormalizadorTexto.Normalizar(Nombre)`; **índice único** |
| `Activa` | `bool` | `true` al crear |

**Métodos**: `static Crear(nombre)`, `Resultado Renombrar(nombre)`, `Desactivar()`,
`Reactivar()`, `Resultado ValidarEliminacion(cantidadEventos)` ("La categoría tiene eventos;
solo puede desactivarse").

## Entidad `Evento` (Domain/Eventos)

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | `int` | Identidad |
| `Nombre` | `string` | 3–150 |
| `NombreNormalizado` | `string` | Derivado |
| `Descripcion` | `string` | 0–2.000 |
| `FechaInicio` | `DateTime` | Hora de Costa Rica; futura al crear, publicar y reprogramar |
| `FechaDia` | `DateOnly` | Derivada de `FechaInicio` (para el índice de unicidad) |
| `Lugar` | `string` | 3–200 |
| `BusquedaNormalizada` | `string` | Nombre + lugar normalizados (búsqueda en 003 y 004) |
| `CategoriaId` | `int` | FK → `Categoria` (Restrict); activa al asignarla |
| `RutaBanner` | `string?` | Ruta relativa; obligatoria para publicar |
| `Filas` | `int` | 1–10 (A–J) |
| `AsientosPorFila` | `int` | 1–10 |
| `EstadoAdministrado` | `EstadoAdministradoEvento` | `Borrador`, `Publicado` o `Cancelado` (texto en BD) |
| `Reprogramado` | `bool` | `true` tras el primer cambio de fecha o lugar con ventas |
| `FechaOriginal` | `DateTime?` | Se fija solo en la primera reprogramación |
| `LugarOriginal` | `string?` | Igual |
| `Eliminado` | `bool` | Borrado lógico (solo borradores) |
| `FechaEliminacion` | `DateTime?` | |
| `FechaCancelacion` | `DateTime?` | |
| `FechaCreacion` | `DateTime` | |
| `Zonas` | `List<Zona>` | 1–4, cubren todas las filas |

**Propiedades calculadas**: `Capacidad = Filas * AsientosPorFila`;
`ObtenerEstado(ahora, vendidos)` → `EstadoEvento` (`Borrador`, `Publicado`, `Agotado`,
`Finalizado`, `Cancelado`, `Eliminado`; precedencia en research R1);
`AdmiteVentas(ahora, vendidos)` = estado `Publicado`.

**Métodos (reglas, devuelven `Resultado`)**:

| Método | Reglas principales |
|---|---|
| `static Crear(datos, categoria, distribucion, ahora)` | Validaciones de campos; categoría activa ("La categoría seleccionada no está activa"); fecha futura; `DefinirDistribucion`; estado Borrador |
| `DefinirDistribucion(filas, asientosPorFila, zonas)` | research R2 |
| `Editar(datos, categoria, boletosVendidos, ahora)` | research R3 (bloqueos con ventas; reprogramación); la categoría debe estar activa salvo que sea la que el evento ya tiene |
| `AsignarBanner(ruta)` | Devuelve la ruta anterior para eliminarla |
| `Publicar(ahora)` | Solo desde Borrador; requiere banner ("Agrega un banner antes de publicar") y fecha futura |
| `Despublicar(boletosVendidos)` | Solo Publicado sin ventas ("No se puede despublicar un evento con boletos vendidos") |
| `Eliminar(ahora, boletosVendidos)` | Borrador → `Eliminado`; Publicado/Agotado → `Cancelado`; Finalizado → "Un evento finalizado no puede cancelarse" |
| `Restaurar()` | Solo si `Eliminado`; vuelve a Borrador (la unicidad la valida el servicio) |

## Entidad `Zona` (Domain/Eventos)

| Campo | Tipo | Reglas |
|---|---|---|
| `Id` | `int` | Identidad |
| `EventoId` | `int` | FK → `Evento` (Cascade solo mientras no tenga boletos; con ventas, las zonas no se borran) |
| `Nombre` | `string` | 1–50; único en el evento (normalizado) |
| `FilaInicial` / `FilaFinal` | `int` | 1–10; inicial ≤ final |
| `Precio` | `int` | Colones, 1–5.000.000 (vigente) |

Método: `Resultado CambiarPrecio(nuevoPrecio)`. Una zona contiene la fila `f` si
`FilaInicial <= f <= FilaFinal`.

## `Asiento` (concepto, no tabla)

Posición `(Fila, Numero)` derivada de la distribución: `1 <= Fila <= Filas` y
`1 <= Numero <= AsientosPorFila`. Su zona es la que contiene su fila. Está disponible si no
tiene boleto (005).

## Índices y restricciones (migración `AgregarEventosYCategorias`)

| Tabla | Índice / restricción |
|---|---|
| `Categorias` | UNIQUE (`NombreNormalizado`) |
| `Eventos` | UNIQUE (`NombreNormalizado`, `FechaDia`) WHERE `EstadoAdministrado <> 'Cancelado' AND Eliminado = 0` |
| `Eventos` | INDEX (`EstadoAdministrado`, `Eliminado`, `FechaInicio`) para cartelera y listados |
| `Eventos` | FK `CategoriaId` → `Categorias` ON DELETE RESTRICT |
| `Zonas` | FK `EventoId` → `Eventos`; INDEX (`EventoId`) |

Global Query Filter: `Evento => !Eliminado`.

## DTOs de Application (Eventos)

| DTO | Campos |
|---|---|
| `FiltroEventosAdminDto` | `Texto?`, `Estado?` (`EstadoEvento`), `CategoriaId?`, `Pagina` |
| `EventoAdminListadoDto` | `Id`, `Nombre`, `FechaInicio`, `Lugar`, `Categoria`, `RutaBanner`, `Estado`, `Vendidos`, `Capacidad` |
| `EventoAdminDetalleDto` | Datos completos + `Zonas` (`ZonaDetalleDto`: nombre, filas, precio, vendidos, capacidad) + `Reprogramado`, `FechaOriginal`, `LugarOriginal` |
| `EventoFormularioDto` | `Nombre`, `Descripcion`, `FechaInicio`, `Lugar`, `CategoriaId`, `Filas`, `AsientosPorFila`, `Zonas` (`ZonaFormularioDto`: `Id?`, `Nombre`, `FilaInicial`, `FilaFinal`, `Precio`) |
| `EventoEdicionDto` | `EventoFormularioDto` + `TieneVentas`, `SoloLectura`, `CategoriasDisponibles` |
| `ArchivoDto` | `Contenido` (`Stream`), `NombreOriginal`, `TipoContenido`, `Longitud` |
| `ImpactoAccionDto` | `Accion` (`EliminarBorrador`, `Cancelar`, `Despublicar`), `BoletosAfectados` |
| `CategoriaDto` | `Id`, `Nombre`, `Activa`, `CantidadEventos` |
| `CategoriaFormularioDto` | `Nombre` |
