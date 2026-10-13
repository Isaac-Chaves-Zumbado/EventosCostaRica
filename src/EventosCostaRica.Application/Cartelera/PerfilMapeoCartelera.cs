using AutoMapper;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.Cartelera;

/// <summary>Proyecciones de la cartelera pública para <c>ProjectTo</c>.</summary>
public sealed class PerfilMapeoCartelera : Profile
{
    /// <summary>Configura los mapeos.</summary>
    public PerfilMapeoCartelera()
    {
        CreateMap<Evento, EventoTarjetaDto>()
            .ForMember(d => d.Categoria, o => o.MapFrom(e => e.Categoria != null ? e.Categoria.Nombre : string.Empty))
            .ForMember(d => d.PrecioDesde, o => o.MapFrom(e => e.Zonas.Min(z => z.Precio)))
            .ForMember(d => d.Capacidad, o => o.MapFrom(e => e.Filas * e.AsientosPorFila))
            .ForMember(d => d.Agotado, o => o.Ignore());

        CreateMap<Categoria, CategoriaOpcionDto>();

        CreateMap<Zona, ZonaDisponibilidadDto>()
            .ForMember(d => d.Disponibles, o => o.Ignore())
            .ForMember(d => d.Capacidad, o => o.Ignore());

        CreateMap<Evento, EventoDetallePublicoDto>()
            .ForMember(d => d.Categoria, o => o.MapFrom(e => e.Categoria != null ? e.Categoria.Nombre : string.Empty))
            .ForMember(d => d.Zonas, o => o.MapFrom(e => e.Zonas.OrderBy(z => z.FilaInicial)))
            .ForMember(d => d.Capacidad, o => o.MapFrom(e => e.Filas * e.AsientosPorFila))
            .ForMember(d => d.Estado, o => o.Ignore())
            .ForMember(d => d.Disponibles, o => o.Ignore());
    }
}
