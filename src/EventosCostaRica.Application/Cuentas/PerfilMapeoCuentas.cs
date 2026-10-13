using AutoMapper;
using EventosCostaRica.Domain.Usuarios;

namespace EventosCostaRica.Application.Cuentas;

/// <summary>Perfil de AutoMapper del módulo de cuentas.</summary>
public sealed class PerfilMapeoCuentas : Profile
{
    /// <summary>Configura los mapeos.</summary>
    public PerfilMapeoCuentas()
    {
        CreateMap<Usuario, PerfilDto>();
        CreateMap<Usuario, SesionDto>()
            .ForCtorParam(nameof(SesionDto.UsuarioId), o => o.MapFrom(u => u.Id))
            .ForCtorParam(nameof(SesionDto.NombreCompleto), o => o.MapFrom(u => u.NombreCompleto));
    }
}
