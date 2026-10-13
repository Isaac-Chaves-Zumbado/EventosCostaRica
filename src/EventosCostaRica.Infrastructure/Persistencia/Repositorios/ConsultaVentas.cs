using EventosCostaRica.Application.Abstracciones;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.Infrastructure.Persistencia.Repositorios;

/// <summary>Conteo de boletos vendidos sobre la tabla <c>Boletos</c> (spec 005 T008).</summary>
internal sealed class ConsultaVentas : IConsultaVentas
{
    private readonly AppDbContext _contexto;

    /// <summary>Crea la consulta.</summary>
    /// <param name="contexto">Contexto.</param>
    public ConsultaVentas(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <inheritdoc />
    public Task<int> ContarBoletosAsync(int eventoId, CancellationToken ct) =>
        _contexto.Boletos.CountAsync(b => b.EventoId == eventoId, ct);

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, int>> ContarPorEventosAsync(IReadOnlyCollection<int> eventoIds, CancellationToken ct)
    {
        if (eventoIds.Count == 0)
        {
            return new Dictionary<int, int>();
        }

        return await _contexto.Boletos
            .Where(b => eventoIds.Contains(b.EventoId))
            .GroupBy(b => b.EventoId)
            .Select(g => new { EventoId = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(g => g.EventoId, g => g.Cantidad, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, int>> ContarPorZonaAsync(int eventoId, CancellationToken ct) =>
        await _contexto.Boletos
            .Where(b => b.EventoId == eventoId)
            .GroupBy(b => b.ZonaId)
            .Select(g => new { ZonaId = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(g => g.ZonaId, g => g.Cantidad, ct);
}
