using AutoMapper;
using EventosCostaRica.Domain.Usuarios;

namespace EventosCostaRica.Application.Usuarios;

/// <summary>Perfil de AutoMapper del módulo de administración de usuarios.</summary>
public sealed class PerfilMapeoUsuarios : Profile
{
    /// <summary>Configura los mapeos.</summary>
    public PerfilMapeoUsuarios()
    {
        CreateMap<Usuario, UsuarioDetalleDto>();
        CreateMap<UsuarioDetalleDto, EditarUsuarioDto>();
    }
}
