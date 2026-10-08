using EventosCostaRica.Application.Reportes;

namespace EventosCostaRica.Application.Abstracciones;

/// <summary>Agregaciones de lectura para los reportes administrativos (spec 007, research R1).</summary>
public interface IRepositorioReportes
{
    /// <summary>Capacidad y boletos por zona de los eventos que cumplen el filtro (nunca borradores ni eliminados).</summary>
    /// <param name="filtro">Estado y categoría.</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Una fila por zona, por fecha del evento ascendente.</returns>
    Task<IReadOnlyList<OcupacionFilaDto>> ConsultarOcupacionAsync(FiltroOcupacionDto filtro, DateTime ahora, CancellationToken ct);

    /// <summary>Boletos e ingresos por evento y zona de las compras hechas en el rango.</summary>
    /// <param name="desde">Inicio incluido.</param>
    /// <param name="hastaExclusivo">Fin excluido.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Una fila por evento y zona con ventas.</returns>
    Task<IReadOnlyList<VentasEventoZonaFilaDto>> ConsultarVentasPorEventoZonaAsync(DateTime desde, DateTime hastaExclusivo, CancellationToken ct);

    /// <summary>Eventos con ventas, boletos e ingresos por categoría y por cancelación, en el rango.</summary>
    /// <param name="desde">Inicio incluido.</param>
    /// <param name="hastaExclusivo">Fin excluido.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Una fila por categoría y estado (vigente o cancelado).</returns>
    Task<IReadOnlyList<VentasCategoriaFilaDto>> ConsultarVentasPorCategoriaAsync(DateTime desde, DateTime hastaExclusivo, CancellationToken ct);
}
