using AutoMapper;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.Eventos;

/// <summary>Perfil de AutoMapper del módulo de eventos (incluye proyecciones para <c>ProjectTo</c>).</summary>
public sealed class PerfilMapeoEventos : Profile
{
    /// <summary>Configura los mapeos.</summary>
    public PerfilMapeoEventos()
    {
        CreateMap<Evento, EventoAdminListadoDto>()
            .ForMember(d => d.Categoria, o => o.MapFrom(e => e.Categoria != null ? e.Categoria.Nombre : string.Empty))
            .ForMember(d => d.Capacidad, o => o.MapFrom(e => e.Filas * e.AsientosPorFila))
            .ForMember(d => d.Estado, o => o.Ignore())
            .ForMember(d => d.Vendidos, o => o.Ignore());

        CreateMap<Zona, ZonaDetalleDto>()
            .ForMember(d => d.Capacidad, o => o.Ignore())
            .ForMember(d => d.Vendidos, o => o.Ignore());

        CreateMap<Evento, EventoAdminDetalleDto>()
            .ForMember(d => d.Categoria, o => o.MapFrom(e => e.Categoria != null ? e.Categoria.Nombre : string.Empty))
            .ForMember(d => d.Zonas, o => o.MapFrom(e => e.Zonas.OrderBy(z => z.FilaInicial)))
            .ForMember(d => d.Estado, o => o.Ignore())
            .ForMember(d => d.Vendidos, o => o.Ignore());

        CreateMap<Zona, ZonaFormularioDto>();
        CreateMap<Evento, EventoFormularioDto>()
            .ForMember(d => d.Zonas, o => o.MapFrom(e => e.Zonas.OrderBy(z => z.FilaInicial)));

        CreateMap<Categoria, CategoriaDto>()
            .ForMember(d => d.CantidadEventos, o => o.Ignore());
    }
}
