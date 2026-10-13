using AutoMapper;
using AutoMapper.QueryableExtensions;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.MisBoletos;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.Infrastructure.Persistencia.Repositorios;

/// <summary>Boletos del usuario agrupados por evento y paginados por evento (spec 006, research R1 y R2).</summary>
internal sealed class RepositorioMisBoletos : IRepositorioMisBoletos
{
    private readonly AppDbContext _contexto;
    private readonly IMapper _mapper;

    /// <summary>Crea el repositorio.</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="mapper">AutoMapper.</param>
    public RepositorioMisBoletos(AppDbContext contexto, IMapper mapper)
    {
        _contexto = contexto;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ResultadoPaginado<EventoConBoletosDto>> ListarAsync(Guid usuarioId, PestanaMisBoletos pestana, int pagina, DateTime ahora, CancellationToken ct)
    {
        // 1. Página de eventos: ids de los eventos en los que el usuario compró, según la pestaña.
        var eventosDelUsuario = _contexto.Eventos
            .AsNoTracking()
            .Where(e => _contexto.Compras.Any(c => c.EventoId == e.Id && c.CompradorId == usuarioId));
        eventosDelUsuario = pestana == PestanaMisBoletos.Pasados
            ? eventosDelUsuario.Where(e => e.FechaInicio <= ahora)
            : eventosDelUsuario.Where(e => e.FechaInicio > ahora);

        var total = await eventosDelUsuario.CountAsync(ct);
        var paginaAjustada = ResultadoPaginado<EventoConBoletosDto>.AjustarPagina(pagina, total, FiltroMisBoletosDto.TamanoPagina);
        var ordenados = pestana == PestanaMisBoletos.Pasados
            ? eventosDelUsuario.OrderByDescending(e => e.FechaInicio).ThenBy(e => e.Id)
            : eventosDelUsuario.OrderBy(e => e.FechaInicio).ThenBy(e => e.Id);
        var eventos = await ordenados
            .Skip((paginaAjustada - 1) * FiltroMisBoletosDto.TamanoPagina)
            .Take(FiltroMisBoletosDto.TamanoPagina)
            .ProjectTo<EventoConBoletosDto>(_mapper.ConfigurationProvider)
            .ToListAsync(ct);

        // 2. Compras del usuario (con boletos) solo de esos eventos.
        var ids = eventos.Select(e => e.EventoId).ToList();
        var compras = await _contexto.Compras
            .AsNoTracking()
            .Where(c => c.CompradorId == usuarioId && ids.Contains(c.EventoId))
            .OrderBy(c => c.FechaCompra)
            .ProjectTo<CompraResumenDto>(_mapper.ConfigurationProvider)
            .ToListAsync(ct);

        foreach (var evento in eventos)
        {
            evento.Compras = compras.Where(c => c.EventoId == evento.EventoId).ToList();
            evento.Boletos = evento.Compras
                .SelectMany(c => c.Boletos)
                .OrderBy(b => b.Fila)
                .ThenBy(b => b.Numero)
                .ToList();
        }

        return new ResultadoPaginado<EventoConBoletosDto>(eventos, paginaAjustada, FiltroMisBoletosDto.TamanoPagina, total);
    }

    /// <inheritdoc />
    public Task<bool> TieneComprasAsync(Guid usuarioId, CancellationToken ct) =>
        _contexto.Compras.AsNoTracking().AnyAsync(c => c.CompradorId == usuarioId, ct);
}
