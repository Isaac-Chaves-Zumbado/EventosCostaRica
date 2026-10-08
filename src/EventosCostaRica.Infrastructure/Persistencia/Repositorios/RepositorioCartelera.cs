using AutoMapper;
using AutoMapper.QueryableExtensions;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Cartelera;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.Infrastructure.Persistencia.Repositorios;

/// <summary>Consultas de la cartelera pública (spec 004, research R1, R2 y R7).</summary>
internal sealed class RepositorioCartelera : IRepositorioCartelera
{
    private readonly AppDbContext _contexto;
    private readonly IConsultaVentas _ventas;
    private readonly IMapper _mapper;

    /// <summary>Crea el repositorio.</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="ventas">Consultas de ventas.</param>
    /// <param name="mapper">AutoMapper.</param>
    public RepositorioCartelera(AppDbContext contexto, IConsultaVentas ventas, IMapper mapper)
    {
        _contexto = contexto;
        _ventas = ventas;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ResultadoPaginado<EventoTarjetaDto>> ListarProximosAsync(FiltroCarteleraDto filtro, DateTime ahora, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        var consulta = Proximos(ahora);

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = NormalizadorTexto.PatronContiene(filtro.Texto);
            consulta = consulta.Where(e => EF.Functions.Like(e.BusquedaNormalizada, patron, "\\"));
        }

        if (filtro.CategoriaId is { } categoriaId)
        {
            consulta = consulta.Where(e => e.CategoriaId == categoriaId);
        }

        var total = await consulta.CountAsync(ct);
        var pagina = ResultadoPaginado<EventoTarjetaDto>.AjustarPagina(filtro.Pagina, total, FiltroCarteleraDto.TamanoPagina);
        var tarjetas = await consulta
            .OrderBy(e => e.FechaInicio)
            .ThenBy(e => e.Id)
            .Skip((pagina - 1) * FiltroCarteleraDto.TamanoPagina)
            .Take(FiltroCarteleraDto.TamanoPagina)
            .ProjectTo<EventoTarjetaDto>(_mapper.ConfigurationProvider)
            .ToListAsync(ct);

        var vendidos = await _ventas.ContarPorEventosAsync(tarjetas.Select(t => t.Id).ToList(), ct);
        foreach (var tarjeta in tarjetas)
        {
            tarjeta.Agotado = vendidos.GetValueOrDefault(tarjeta.Id) >= tarjeta.Capacidad;
        }

        return new ResultadoPaginado<EventoTarjetaDto>(tarjetas, pagina, FiltroCarteleraDto.TamanoPagina, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoriaOpcionDto>> ListarCategoriasConEventosProximosAsync(DateTime ahora, CancellationToken ct)
    {
        var ids = Proximos(ahora).Select(e => e.CategoriaId).Distinct();
        return await _contexto.Categorias
            .AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .OrderBy(c => c.Nombre)
            .ProjectTo<CategoriaOpcionDto>(_mapper.ConfigurationProvider)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<EventoDetallePublicoDto?> ObtenerDetalleAsync(int id, DateTime ahora, CancellationToken ct)
    {
        var detalle = await _contexto.Eventos
            .AsNoTracking()
            .Where(e => e.Id == id)
            .ProjectTo<EventoDetallePublicoDto>(_mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(ct);
        if (detalle is null)
        {
            return null;
        }

        var vendidosPorZona = await _ventas.ContarPorZonaAsync(id, ct);
        foreach (var zona in detalle.Zonas)
        {
            zona.Capacidad = (zona.FilaFinal - zona.FilaInicial + 1) * detalle.AsientosPorFila;
            zona.Disponibles = Math.Max(0, zona.Capacidad - vendidosPorZona.GetValueOrDefault(zona.Id));
        }

        detalle.Disponibles = detalle.Zonas.Sum(z => z.Disponibles);
        var vendidos = detalle.Capacidad - detalle.Disponibles;
        detalle.Estado = CalculadoraEstadoEvento.Calcular(detalle.EstadoAdministrado, false, detalle.FechaInicio, detalle.Capacidad, vendidos, ahora);
        return detalle;
    }

    /// <summary>Publicados no eliminados (filtro global) con inicio posterior a <paramref name="ahora"/>.</summary>
    private IQueryable<Evento> Proximos(DateTime ahora) =>
        _contexto.Eventos
            .AsNoTracking()
            .Where(e => e.EstadoAdministrado == EstadoAdministradoEvento.Publicado && e.FechaInicio > ahora);
}
