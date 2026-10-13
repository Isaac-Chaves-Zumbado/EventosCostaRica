using AutoMapper;
using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.Compras;

/// <summary>Perfil de AutoMapper del módulo de compras (mapa, resumen y proyección del comprobante).</summary>
public sealed class PerfilMapeoCompras : Profile
{
    /// <summary>Configura los mapeos.</summary>
    public PerfilMapeoCompras()
    {
        CreateMap<Zona, ZonaMapaDto>()
            .ForMember(d => d.Color, o => o.Ignore());

        CreateMap<Evento, MapaAsientosDto>()
            .ForMember(d => d.EventoId, o => o.MapFrom(e => e.Id))
            .ForMember(d => d.Zonas, o => o.MapFrom(e => e.Zonas.OrderBy(z => z.FilaInicial)))
            .ForMember(d => d.Vendidos, o => o.Ignore())
            .ForMember(d => d.AdmiteVentas, o => o.Ignore())
            .ForMember(d => d.Mensaje, o => o.Ignore());

        CreateMap<Evento, ResumenCompraDto>()
            .ForMember(d => d.EventoId, o => o.MapFrom(e => e.Id))
            .ForMember(d => d.Lineas, o => o.Ignore())
            .ForMember(d => d.PreciosZona, o => o.Ignore())
            .ForMember(d => d.TokenCompra, o => o.Ignore())
            .ForMember(d => d.Conflicto, o => o.Ignore());

        CreateMap<Boleto, BoletoComprobanteDto>()
            .ForMember(d => d.Zona, o => o.MapFrom(b => b.Zona != null ? b.Zona.Nombre : string.Empty));

        CreateMap<Compra, ComprobanteDto>()
            .ForMember(d => d.Evento, o => o.MapFrom(c => c.Evento != null ? c.Evento.Nombre : string.Empty))
            .ForMember(d => d.FechaEvento, o => o.MapFrom(c => c.Evento != null ? c.Evento.FechaInicio : default))
            .ForMember(d => d.Lugar, o => o.MapFrom(c => c.Evento != null ? c.Evento.Lugar : string.Empty))
            .ForMember(d => d.EventoCancelado, o => o.MapFrom(c => c.Evento != null && c.Evento.EstadoAdministrado == EstadoAdministradoEvento.Cancelado))
            .ForMember(d => d.Boletos, o => o.MapFrom(c => c.Boletos.OrderBy(b => b.Fila).ThenBy(b => b.Numero)));
    }
}
