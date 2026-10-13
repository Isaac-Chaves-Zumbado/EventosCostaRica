using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.Abstracciones;

/// <summary>Repositorio del agregado <see cref="Evento"/>.</summary>
public interface IRepositorioEventos : IRepositorio<Evento>
{
    /// <summary>Obtiene un evento con sus zonas (con seguimiento de cambios).</summary>
    /// <param name="id">Evento.</param>
    /// <param name="incluirEliminados">Incluye borradores eliminados (ignora el filtro global).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>El evento o null.</returns>
    Task<Evento?> ObtenerConZonasAsync(int id, bool incluirEliminados, CancellationToken ct);

    /// <summary>Listado administrativo paginado con estado calculado y vendidos/capacidad.</summary>
    /// <param name="filtro">Filtro.</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Página ordenada por fecha descendente.</returns>
    Task<ResultadoPaginado<EventoAdminListadoDto>> ListarAdminAsync(FiltroEventosAdminDto filtro, DateTime ahora, CancellationToken ct);

    /// <summary>Detalle administrativo con zonas y vendidos por zona.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ahora">Hora actual.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>El detalle o null.</returns>
    Task<EventoAdminDetalleDto?> ObtenerDetalleAdminAsync(int id, DateTime ahora, CancellationToken ct);

    /// <summary>Indica si otro evento no cancelado ni eliminado usa el nombre en esa fecha.</summary>
    /// <param name="nombreNormalizado">Nombre normalizado.</param>
    /// <param name="fecha">Fecha del evento.</param>
    /// <param name="excluirId">Evento a excluir.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Verdadero si hay choque.</returns>
    Task<bool> ExisteNombreEnFechaAsync(string nombreNormalizado, DateOnly fecha, int? excluirId, CancellationToken ct);
}

/// <summary>Repositorio del agregado <see cref="Categoria"/>.</summary>
public interface IRepositorioCategorias : IRepositorio<Categoria>
{
    /// <summary>Lista todas las categorías con la cantidad de eventos.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Categorías ordenadas por nombre.</returns>
    Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken ct);

    /// <summary>Indica si otra categoría usa el nombre (normalizado).</summary>
    /// <param name="nombreNormalizado">Nombre normalizado.</param>
    /// <param name="excluirId">Categoría a excluir.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Verdadero si hay choque.</returns>
    Task<bool> ExisteNombreAsync(string nombreNormalizado, int? excluirId, CancellationToken ct);

    /// <summary>Cuenta los eventos de la categoría, incluidos los eliminados.</summary>
    /// <param name="categoriaId">Categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Cantidad de eventos.</returns>
    Task<int> ContarEventosAsync(int categoriaId, CancellationToken ct);
}

/// <summary>Consultas de boletos vendidos (la tabla de boletos llega con la spec 005).</summary>
public interface IConsultaVentas
{
    /// <summary>Boletos vendidos de un evento.</summary>
    /// <param name="eventoId">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Cantidad.</returns>
    Task<int> ContarBoletosAsync(int eventoId, CancellationToken ct);

    /// <summary>Boletos vendidos por evento para un conjunto de eventos.</summary>
    /// <param name="eventoIds">Eventos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Evento → vendidos (los ausentes tienen 0).</returns>
    Task<IReadOnlyDictionary<int, int>> ContarPorEventosAsync(IReadOnlyCollection<int> eventoIds, CancellationToken ct);

    /// <summary>Boletos vendidos por zona de un evento.</summary>
    /// <param name="eventoId">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Zona → vendidos (las ausentes tienen 0).</returns>
    Task<IReadOnlyDictionary<int, int>> ContarPorZonaAsync(int eventoId, CancellationToken ct);
}

/// <summary>Archivo subido por el usuario, independiente de MVC.</summary>
/// <param name="Contenido">Contenido.</param>
/// <param name="NombreOriginal">Nombre original.</param>
/// <param name="TipoContenido">Tipo MIME declarado.</param>
/// <param name="Longitud">Tamaño en bytes.</param>
public sealed record ArchivoDto(Stream Contenido, string NombreOriginal, string TipoContenido, long Longitud);

/// <summary>Almacenamiento de banners (constitución: archivos detrás de una abstracción).</summary>
public interface IAlmacenamientoArchivos
{
    /// <summary>Valida y guarda un banner con nombre GUID.</summary>
    /// <param name="archivo">Archivo.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Ruta relativa (por ejemplo <c>uploads/eventos/{guid}.webp</c>) o el error.</returns>
    Task<Resultado<string>> GuardarBannerAsync(ArchivoDto archivo, CancellationToken ct);

    /// <summary>Elimina un archivo guardado (ignora rutas fuera de la carpeta de banners).</summary>
    /// <param name="rutaRelativa">Ruta relativa.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Tarea asíncrona.</returns>
    Task EliminarAsync(string rutaRelativa, CancellationToken ct);
}
