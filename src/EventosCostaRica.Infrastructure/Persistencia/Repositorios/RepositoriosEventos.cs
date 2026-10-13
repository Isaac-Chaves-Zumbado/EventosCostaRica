using AutoMapper;
using AutoMapper.QueryableExtensions;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.Infrastructure.Persistencia.Repositorios;

/// <summary>Repositorio de eventos (spec 003).</summary>
internal sealed class RepositorioEventos : Repositorio<Evento>, IRepositorioEventos
{
    private readonly IConsultaVentas _ventas;
    private readonly IMapper _mapper;

    /// <summary>Crea el repositorio.</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="ventas">Consultas de ventas.</param>
    /// <param name="mapper">AutoMapper.</param>
    public RepositorioEventos(AppDbContext contexto, IConsultaVentas ventas, IMapper mapper)
        : base(contexto)
    {
        _ventas = ventas;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public Task<Evento?> ObtenerConZonasAsync(int id, bool incluirEliminados, CancellationToken ct)
    {
        var consulta = incluirEliminados ? Contexto.Set<Evento>().IgnoreQueryFilters() : Contexto.Set<Evento>();
        return consulta.Include(e => e.Zonas).FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<ResultadoPaginado<EventoAdminListadoDto>> ListarAdminAsync(FiltroEventosAdminDto filtro, DateTime ahora, CancellationToken ct)
    {
        var consulta = filtro.Estado == EstadoEvento.Eliminado
            ? Contexto.Set<Evento>().IgnoreQueryFilters().Where(e => e.Eliminado)
            : Contexto.Set<Evento>().AsQueryable();
        consulta = consulta.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = NormalizadorTexto.PatronContiene(filtro.Texto);
            consulta = consulta.Where(e => EF.Functions.Like(e.BusquedaNormalizada, patron, "\\"));
        }

        if (filtro.CategoriaId is { } categoriaId)
        {
            consulta = consulta.Where(e => e.CategoriaId == categoriaId);
        }

        consulta = await FiltrarPorEstadoAsync(consulta, filtro.Estado, ahora, ct);

        var total = await consulta.CountAsync(ct);
        var pagina = ResultadoPaginado<EventoAdminListadoDto>.AjustarPagina(filtro.Pagina, total, FiltroEventosAdminDto.TamanoPagina);
        var elementos = await consulta
            .OrderByDescending(e => e.FechaInicio)
            .Skip((pagina - 1) * FiltroEventosAdminDto.TamanoPagina)
            .Take(FiltroEventosAdminDto.TamanoPagina)
            .ProjectTo<EventoAdminListadoDto>(_mapper.ConfigurationProvider)
            .ToListAsync(ct);

        var vendidos = await _ventas.ContarPorEventosAsync(elementos.Select(e => e.Id).ToList(), ct);
        foreach (var fila in elementos)
        {
            fila.Vendidos = vendidos.GetValueOrDefault(fila.Id);
            fila.Estado = CalculadoraEstadoEvento.Calcular(fila.EstadoAdministrado, fila.Eliminado, fila.FechaInicio, fila.Capacidad, fila.Vendidos, ahora);
        }

        return new ResultadoPaginado<EventoAdminListadoDto>(elementos, pagina, FiltroEventosAdminDto.TamanoPagina, total);
    }

    /// <inheritdoc />
    public async Task<EventoAdminDetalleDto?> ObtenerDetalleAdminAsync(int id, DateTime ahora, CancellationToken ct)
    {
        var detalle = await Contexto.Set<Evento>()
            .AsNoTracking()
            .Where(e => e.Id == id)
            .ProjectTo<EventoAdminDetalleDto>(_mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(ct);
        if (detalle is null)
        {
            return null;
        }

        var vendidosPorZona = await _ventas.ContarPorZonaAsync(id, ct);
        foreach (var zona in detalle.Zonas)
        {
            zona.Capacidad = (zona.FilaFinal - zona.FilaInicial + 1) * detalle.AsientosPorFila;
            zona.Vendidos = vendidosPorZona.GetValueOrDefault(zona.Id);
        }

        detalle.Vendidos = detalle.Zonas.Sum(z => z.Vendidos);
        detalle.Estado = CalculadoraEstadoEvento.Calcular(detalle.EstadoAdministrado, detalle.Eliminado, detalle.FechaInicio, detalle.Capacidad, detalle.Vendidos, ahora);
        return detalle;
    }

    /// <inheritdoc />
    public Task<bool> ExisteNombreEnFechaAsync(string nombreNormalizado, DateOnly fecha, int? excluirId, CancellationToken ct) =>
        Contexto.Set<Evento>().AsNoTracking().AnyAsync(
            e => e.NombreNormalizado == nombreNormalizado
                && e.FechaDia == fecha
                && e.EstadoAdministrado != EstadoAdministradoEvento.Cancelado
                && (excluirId == null || e.Id != excluirId),
            ct);

    /// <summary>
    /// Filtra por estado efectivo. Agotado y Publicado dependen de los vendidos: se calculan sobre los
    /// eventos publicados futuros (a lo sumo unas decenas) y se filtra por sus ids.
    /// </summary>
    private async Task<IQueryable<Evento>> FiltrarPorEstadoAsync(IQueryable<Evento> consulta, EstadoEvento? estado, DateTime ahora, CancellationToken ct)
    {
        switch (estado)
        {
            case EstadoEvento.Borrador:
                return consulta.Where(e => e.EstadoAdministrado == EstadoAdministradoEvento.Borrador);
            case EstadoEvento.Cancelado:
                return consulta.Where(e => e.EstadoAdministrado == EstadoAdministradoEvento.Cancelado);
            case EstadoEvento.Finalizado:
                return consulta.Where(e => e.EstadoAdministrado == EstadoAdministradoEvento.Publicado && e.FechaInicio <= ahora);
            case EstadoEvento.Publicado:
            case EstadoEvento.Agotado:
                var vigentes = consulta.Where(e => e.EstadoAdministrado == EstadoAdministradoEvento.Publicado && e.FechaInicio > ahora);
                var capacidades = await vigentes.Select(e => new { e.Id, Capacidad = e.Filas * e.AsientosPorFila }).ToListAsync(ct);
                var vendidos = await _ventas.ContarPorEventosAsync(capacidades.Select(c => c.Id).ToList(), ct);
                var buscaAgotados = estado == EstadoEvento.Agotado;
                var ids = capacidades
                    .Where(c => (vendidos.GetValueOrDefault(c.Id) >= c.Capacidad) == buscaAgotados)
                    .Select(c => c.Id)
                    .ToList();
                return vigentes.Where(e => ids.Contains(e.Id));
            default:
                return consulta;
        }
    }
}

/// <summary>Repositorio de categorías (spec 003).</summary>
internal sealed class RepositorioCategorias : Repositorio<Categoria>, IRepositorioCategorias
{
    private readonly IMapper _mapper;

    /// <summary>Crea el repositorio.</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="mapper">AutoMapper.</param>
    public RepositorioCategorias(AppDbContext contexto, IMapper mapper)
        : base(contexto)
    {
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken ct)
    {
        var categorias = await Contexto.Set<Categoria>()
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .ProjectTo<CategoriaDto>(_mapper.ConfigurationProvider)
            .ToListAsync(ct);
        var conteos = await Contexto.Set<Evento>()
            .IgnoreQueryFilters()
            .GroupBy(e => e.CategoriaId)
            .Select(g => new { CategoriaId = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(g => g.CategoriaId, g => g.Cantidad, ct);
        foreach (var categoria in categorias)
        {
            categoria.CantidadEventos = conteos.GetValueOrDefault(categoria.Id);
        }

        return categorias;
    }

    /// <inheritdoc />
    public Task<bool> ExisteNombreAsync(string nombreNormalizado, int? excluirId, CancellationToken ct) =>
        Contexto.Set<Categoria>().AsNoTracking()
            .AnyAsync(c => c.NombreNormalizado == nombreNormalizado && (excluirId == null || c.Id != excluirId), ct);

    /// <inheritdoc />
    public Task<int> ContarEventosAsync(int categoriaId, CancellationToken ct) =>
        Contexto.Set<Evento>().IgnoreQueryFilters().CountAsync(e => e.CategoriaId == categoriaId, ct);
}
