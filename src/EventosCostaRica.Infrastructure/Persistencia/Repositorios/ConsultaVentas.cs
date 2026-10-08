using EventosCostaRica.Application.Abstracciones;

namespace EventosCostaRica.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Conteo de boletos vendidos. TODO 005 T008: la tabla de boletos llega con la spec 005;
/// hasta entonces todos los eventos se tratan como "sin ventas".
/// </summary>
internal sealed class ConsultaVentas : IConsultaVentas
{
    private static readonly IReadOnlyDictionary<int, int> Vacio = new Dictionary<int, int>();

    /// <inheritdoc />
    public Task<int> ContarBoletosAsync(int eventoId, CancellationToken ct) => Task.FromResult(0);

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<int, int>> ContarPorEventosAsync(IReadOnlyCollection<int> eventoIds, CancellationToken ct) =>
        Task.FromResult(Vacio);

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<int, int>> ContarPorZonaAsync(int eventoId, CancellationToken ct) =>
        Task.FromResult(Vacio);
}
