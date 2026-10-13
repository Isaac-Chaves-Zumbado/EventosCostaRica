using EventosCostaRica.Application.Abstracciones;

namespace EventosCostaRica.IntegrationTests.Infraestructura;

/// <summary>Boletos vendidos simulados para probar agotados y disponibilidad sin compras reales.</summary>
public sealed class VentasSimuladas : IConsultaVentas
{
    /// <summary>Vendidos por evento.</summary>
    public Dictionary<int, int> PorEvento { get; } = [];

    /// <summary>Vendidos por zona.</summary>
    public Dictionary<int, int> PorZona { get; } = [];

    /// <inheritdoc />
    public Task<int> ContarBoletosAsync(int eventoId, CancellationToken ct) =>
        Task.FromResult(PorEvento.GetValueOrDefault(eventoId));

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<int, int>> ContarPorEventosAsync(IReadOnlyCollection<int> eventoIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<int, int>>(PorEvento.Where(p => eventoIds.Contains(p.Key)).ToDictionary());

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<int, int>> ContarPorZonaAsync(int eventoId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<int, int>>(PorZona);
}
