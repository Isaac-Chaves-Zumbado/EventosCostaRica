# Contrato de servicios (Application): Administración de Eventos y Categorías

Tipos comunes en [001/contracts/servicios.md](../../001-acceso-usuarios/contracts/servicios.md).

## Servicios

```csharp
public interface IServicioAdministracionEventos
{
    Task<Respuesta<ResultadoPaginado<EventoAdminListadoDto>>> ListarAsync(FiltroEventosAdminDto filtro, CancellationToken ct);
    Task<Respuesta<EventoAdminDetalleDto>> ObtenerDetalleAsync(int id, CancellationToken ct);
    Task<Respuesta<EventoEdicionDto>> ObtenerParaEdicionAsync(int id, CancellationToken ct);
    Task<Respuesta<int>> CrearAsync(EventoFormularioDto dto, ArchivoDto? banner, CancellationToken ct);
    Task<Respuesta<bool>> EditarAsync(int id, EventoFormularioDto dto, ArchivoDto? banner, CancellationToken ct);
    Task<Respuesta<bool>> PublicarAsync(int id, CancellationToken ct);
    Task<Respuesta<bool>> DespublicarAsync(int id, CancellationToken ct);
    Task<Respuesta<ImpactoAccionDto>> ObtenerImpactoEliminacionAsync(int id, CancellationToken ct);
    Task<Respuesta<bool>> EliminarAsync(int id, CancellationToken ct);   // borrador → eliminado; publicado → cancelado
    Task<Respuesta<bool>> RestaurarAsync(int id, CancellationToken ct);
}

public interface IServicioCategorias
{
    Task<Respuesta<IReadOnlyList<CategoriaDto>>> ListarAsync(CancellationToken ct);
    Task<Respuesta<IReadOnlyList<CategoriaDto>>> ListarParaEventoAsync(int? categoriaActualId, CancellationToken ct);
    Task<Respuesta<int>> CrearAsync(CategoriaFormularioDto dto, CancellationToken ct);
    Task<Respuesta<bool>> RenombrarAsync(int id, CategoriaFormularioDto dto, CancellationToken ct);
    Task<Respuesta<bool>> DesactivarAsync(int id, CancellationToken ct);
    Task<Respuesta<bool>> ReactivarAsync(int id, CancellationToken ct);
    Task<Respuesta<bool>> EliminarAsync(int id, CancellationToken ct);
}
```

| Método | Códigos |
|---|---|
| `CrearAsync` (evento) | 200, 400 (validación, zonas, fecha, banner), 409 (nombre y fecha) |
| `EditarAsync` | 200, 400 (reglas de edición o solo lectura), 404, 409 |
| `PublicarAsync` / `DespublicarAsync` | 200, 400, 404 |
| `EliminarAsync` | 200, 400 (finalizado), 404 |
| `RestaurarAsync` | 200, 400, 404, 409 |
| Categorías | 200, 400, 404, 409 (nombre duplicado) |

## Abstracciones nuevas

```csharp
public interface IRepositorioEventos : IRepositorio<Evento>
{
    Task<Evento?> ObtenerConZonasAsync(int id, bool incluirEliminados, CancellationToken ct);
    Task<ResultadoPaginado<EventoAdminListadoDto>> ListarAdminAsync(FiltroEventosAdminDto filtro, DateTime ahora, CancellationToken ct);
    Task<EventoAdminDetalleDto?> ObtenerDetalleAdminAsync(int id, DateTime ahora, CancellationToken ct);
    Task<bool> ExisteNombreEnFechaAsync(string nombreNormalizado, DateOnly fecha, int? excluirId, CancellationToken ct);
}

public interface IRepositorioCategorias : IRepositorio<Categoria>
{
    Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken ct);
    Task<bool> ExisteNombreAsync(string nombreNormalizado, int? excluirId, CancellationToken ct);
    Task<int> ContarEventosAsync(int categoriaId, CancellationToken ct); // incluye eliminados
}

public interface IConsultaVentas  // implementada en Infrastructure; la tabla Boletos llega en 005
{
    Task<int> ContarBoletosAsync(int eventoId, CancellationToken ct);
    Task<IReadOnlyDictionary<int, int>> ContarPorEventosAsync(IReadOnlyCollection<int> eventoIds, CancellationToken ct);
    Task<IReadOnlyDictionary<int, int>> ContarPorZonaAsync(int eventoId, CancellationToken ct); // zonaId → vendidos
}

public interface IAlmacenamientoArchivos
{
    Task<Resultado<string>> GuardarBannerAsync(ArchivoDto archivo, CancellationToken ct); // ruta relativa
    Task EliminarAsync(string rutaRelativa, CancellationToken ct);
}
```

`Resultado<T>` (Domain/Comun) es la versión con valor de `Resultado`.
