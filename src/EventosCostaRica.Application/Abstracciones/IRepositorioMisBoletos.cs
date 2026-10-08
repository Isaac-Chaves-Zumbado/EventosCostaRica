using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.MisBoletos;

namespace EventosCostaRica.Application.Abstracciones;

/// <summary>Consultas de lectura de los boletos de un usuario (spec 006).</summary>
public interface IRepositorioMisBoletos
{
    /// <summary>Eventos con boletos del usuario en la pestaña indicada, 10 por página.</summary>
    /// <param name="usuarioId">Usuario de la sesión.</param>
    /// <param name="pestana">Próximos (inicio posterior a ahora, ascendente) o Pasados (descendente).</param>
    /// <param name="pagina">Página (la fuera de rango se ajusta).</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Página de eventos con sus boletos y compras (sin el estado calculado).</returns>
    Task<ResultadoPaginado<EventoConBoletosDto>> ListarAsync(Guid usuarioId, PestanaMisBoletos pestana, int pagina, DateTime ahora, CancellationToken ct);

    /// <summary>Indica si el usuario tiene alguna compra.</summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Verdadero si compró al menos una vez.</returns>
    Task<bool> TieneComprasAsync(Guid usuarioId, CancellationToken ct);
}
