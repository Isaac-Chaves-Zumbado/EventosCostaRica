using EventosCostaRica.Application.Cartelera;
using EventosCostaRica.Application.Comun;

namespace EventosCostaRica.Application.Abstracciones;

/// <summary>Consultas de lectura de la cartelera pública (spec 004).</summary>
public interface IRepositorioCartelera
{
    /// <summary>Eventos publicados con inicio posterior a <paramref name="ahora"/>, por fecha ascendente.</summary>
    /// <param name="filtro">Filtro con el texto ya recortado.</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Página de 12 tarjetas (la página fuera de rango se ajusta).</returns>
    Task<ResultadoPaginado<EventoTarjetaDto>> ListarProximosAsync(FiltroCarteleraDto filtro, DateTime ahora, CancellationToken ct);

    /// <summary>Categorías que tienen al menos un evento próximo publicado.</summary>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Categorías ordenadas por nombre.</returns>
    Task<IReadOnlyList<CategoriaOpcionDto>> ListarCategoriasConEventosProximosAsync(DateTime ahora, CancellationToken ct);

    /// <summary>Detalle de un evento no eliminado con disponibilidad por zona y estado efectivo.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>El detalle o null si no existe o está eliminado.</returns>
    Task<EventoDetallePublicoDto?> ObtenerDetalleAsync(int id, DateTime ahora, CancellationToken ct);
}
