using AutoMapper;
using AutoMapper.QueryableExtensions;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Compras;
using EventosCostaRica.Domain.Compras;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.Infrastructure.Persistencia.Repositorios;

/// <summary>Repositorio de compras y boletos (spec 005).</summary>
internal sealed class RepositorioCompras : Repositorio<Compra>, IRepositorioCompras
{
    private readonly IMapper _mapper;

    /// <summary>Crea el repositorio.</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="mapper">AutoMapper.</param>
    public RepositorioCompras(AppDbContext contexto, IMapper mapper)
        : base(contexto)
    {
        _mapper = mapper;
    }

    /// <inheritdoc />
    public Task<Compra?> ObtenerPorTokenAsync(Guid compradorId, Guid token, CancellationToken ct) =>
        Contexto.Compras.AsNoTracking().FirstOrDefaultAsync(c => c.CompradorId == compradorId && c.TokenIdempotencia == token, ct);

    /// <inheritdoc />
    public async Task<IReadOnlySet<PosicionAsiento>> ObtenerAsientosVendidosAsync(int eventoId, CancellationToken ct)
    {
        var asientos = await Contexto.Boletos
            .AsNoTracking()
            .Where(b => b.EventoId == eventoId)
            .Select(b => new { b.Fila, b.Numero })
            .ToListAsync(ct);
        return asientos.Select(a => new PosicionAsiento(a.Fila, a.Numero)).ToHashSet();
    }

    /// <inheritdoc />
    public Task<ComprobanteDto?> ObtenerComprobanteAsync(string codigo, Guid compradorId, CancellationToken ct) =>
        Contexto.Compras
            .AsNoTracking()
            .Where(c => c.Codigo == codigo && c.CompradorId == compradorId)
            .ProjectTo<ComprobanteDto>(_mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(ct);
}
