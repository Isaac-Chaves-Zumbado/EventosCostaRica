using AutoMapper;
using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.MisBoletos;

/// <summary>Proyecciones de Mis boletos para <c>ProjectTo</c>.</summary>
public sealed class PerfilMapeoMisBoletos : Profile
{
    /// <summary>Configura los mapeos.</summary>
    public PerfilMapeoMisBoletos()
    {
        CreateMap<Evento, EventoConBoletosDto>()
            .ForMember(d => d.EventoId, o => o.MapFrom(e => e.Id))
            .ForMember(d => d.Estado, o => o.Ignore())
            .ForMember(d => d.Boletos, o => o.Ignore())
            .ForMember(d => d.Compras, o => o.Ignore());

        CreateMap<Boleto, BoletoDto>()
            .ForMember(d => d.Zona, o => o.MapFrom(b => b.Zona != null ? b.Zona.Nombre : string.Empty));

        CreateMap<Compra, CompraResumenDto>()
            .ForMember(d => d.Boletos, o => o.MapFrom(c => c.Boletos.OrderBy(b => b.Fila).ThenBy(b => b.Numero)));
    }
}
