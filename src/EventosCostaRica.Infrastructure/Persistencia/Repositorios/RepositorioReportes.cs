using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Reportes;
using EventosCostaRica.Domain.Eventos;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.Infrastructure.Persistencia.Repositorios;

/// <summary>Agregaciones SQL de los reportes (spec 007, research R1): COUNT y SUM en la base, composición en memoria.</summary>
internal sealed class RepositorioReportes : IRepositorioReportes
{
    private readonly AppDbContext _contexto;

    /// <summary>Crea el repositorio.</summary>
    /// <param name="contexto">Contexto.</param>
    public RepositorioReportes(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OcupacionFilaDto>> ConsultarOcupacionAsync(FiltroOcupacionDto filtro, DateTime ahora, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filtro);

        // El filtro global ya excluye los eliminados; los borradores no entran en ningún estado.
        var eventos = _contexto.Eventos.AsNoTracking();
        eventos = filtro.Estado switch
        {
            EstadoOcupacion.Finalizados => eventos.Where(e => e.EstadoAdministrado == EstadoAdministradoEvento.Publicado && e.FechaInicio <= ahora),
            EstadoOcupacion.Cancelados => eventos.Where(e => e.EstadoAdministrado == EstadoAdministradoEvento.Cancelado),
            EstadoOcupacion.Todos => eventos.Where(e => e.EstadoAdministrado != EstadoAdministradoEvento.Borrador),
            _ => eventos.Where(e => e.EstadoAdministrado == EstadoAdministradoEvento.Publicado && e.FechaInicio > ahora),
        };
        if (filtro.CategoriaId is { } categoriaId)
        {
            eventos = eventos.Where(e => e.CategoriaId == categoriaId);
        }

        return await (
            from e in eventos
            from z in e.Zonas
            orderby e.FechaInicio, e.Id, z.FilaInicial
            select new OcupacionFilaDto
            {
                EventoId = e.Id,
                Evento = e.Nombre,
                FechaInicio = e.FechaInicio,
                EstadoAdministrado = e.EstadoAdministrado,
                Zona = z.Nombre,
                Capacidad = (z.FilaFinal - z.FilaInicial + 1) * e.AsientosPorFila,
                Boletos = _contexto.Boletos.Count(b => b.ZonaId == z.Id),
            }).ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VentasEventoZonaFilaDto>> ConsultarVentasPorEventoZonaAsync(DateTime desde, DateTime hastaExclusivo, CancellationToken ct)
    {
        var agregadas = await (
            from b in _contexto.Boletos
            join c in _contexto.Compras on b.CompraId equals c.Id
            where c.FechaCompra >= desde && c.FechaCompra < hastaExclusivo
            group b by new { b.EventoId, b.ZonaId } into g
            select new { g.Key.EventoId, g.Key.ZonaId, Boletos = g.Count(), Ingresos = g.Sum(b => (long)b.PrecioPagado) })
            .ToListAsync(ct);
        if (agregadas.Count == 0)
        {
            return [];
        }

        var zonaIds = agregadas.Select(a => a.ZonaId).Distinct().ToList();
        var zonas = await (
            from z in _contexto.Zonas.AsNoTracking()
            join e in _contexto.Eventos.IgnoreQueryFilters() on z.EventoId equals e.Id
            where zonaIds.Contains(z.Id)
            select new { z.Id, z.Nombre, z.FilaInicial, Evento = e.Nombre, e.FechaInicio, e.EstadoAdministrado })
            .ToDictionaryAsync(z => z.Id, ct);

        return agregadas
            .Select(a =>
            {
                var zona = zonas[a.ZonaId];
                return new VentasEventoZonaFilaDto
                {
                    EventoId = a.EventoId,
                    Evento = zona.Evento,
                    FechaInicio = zona.FechaInicio,
                    Cancelado = zona.EstadoAdministrado == EstadoAdministradoEvento.Cancelado,
                    Zona = zona.Nombre,
                    FilaInicial = zona.FilaInicial,
                    Boletos = a.Boletos,
                    Ingresos = a.Ingresos,
                };
            })
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VentasCategoriaFilaDto>> ConsultarVentasPorCategoriaAsync(DateTime desde, DateTime hastaExclusivo, CancellationToken ct)
    {
        var agregadas = await (
            from b in _contexto.Boletos
            join c in _contexto.Compras on b.CompraId equals c.Id
            join e in _contexto.Eventos.IgnoreQueryFilters() on b.EventoId equals e.Id
            where c.FechaCompra >= desde && c.FechaCompra < hastaExclusivo
            group new { b.EventoId, b.PrecioPagado } by new { e.CategoriaId, Cancelado = e.EstadoAdministrado == EstadoAdministradoEvento.Cancelado } into g
            select new
            {
                g.Key.CategoriaId,
                g.Key.Cancelado,
                Eventos = g.Select(x => x.EventoId).Distinct().Count(),
                Boletos = g.Count(),
                Ingresos = g.Sum(x => (long)x.PrecioPagado),
            })
            .ToListAsync(ct);
        if (agregadas.Count == 0)
        {
            return [];
        }

        var categoriaIds = agregadas.Select(a => a.CategoriaId).Distinct().ToList();
        var categorias = await _contexto.Categorias
            .AsNoTracking()
            .Where(c => categoriaIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => new { c.Nombre, c.Activa }, ct);

        return agregadas
            .Select(a => new VentasCategoriaFilaDto
            {
                CategoriaId = a.CategoriaId,
                Categoria = categorias[a.CategoriaId].Nombre,
                Activa = categorias[a.CategoriaId].Activa,
                Cancelado = a.Cancelado,
                EventosConVentas = a.Eventos,
                Boletos = a.Boletos,
                Ingresos = a.Ingresos,
            })
            .ToList();
    }
}
