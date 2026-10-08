using AutoMapper;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Usuarios;
using EventosCostaRica.Domain.Usuarios;

namespace EventosCostaRica.Infrastructure.Identidad;

/// <summary>Proyecciones de las cuentas de Identity a DTOs de Application (spec 002, research R9).</summary>
internal sealed class PerfilMapeoIdentidad : Profile
{
    /// <summary>Configura los mapeos.</summary>
    public PerfilMapeoIdentidad()
    {
        CreateMap<UsuarioConRol, UsuarioListadoDto>()
            .ForMember(d => d.Id, o => o.MapFrom(f => f.Usuario.Id))
            .ForMember(d => d.NombreCompleto, o => o.MapFrom(f => f.Usuario.Nombre + " " + f.Usuario.Apellidos))
            .ForMember(d => d.Correo, o => o.MapFrom(f => f.Usuario.Email))
            .ForMember(d => d.Rol, o => o.MapFrom(f => f.Rol == Roles.Administrador ? RolUsuario.Administrador : RolUsuario.Cliente))
            .ForMember(d => d.Activo, o => o.MapFrom(f => f.Usuario.Activo))
            .ForMember(d => d.FechaRegistro, o => o.MapFrom(f => f.Usuario.FechaRegistro));
    }
}
