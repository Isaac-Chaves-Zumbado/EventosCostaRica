using EventosCostaRica.Application.Cuentas;

namespace EventosCostaRica.Web.Models;

/// <summary>Pantalla compuesta de Mi perfil: datos del perfil y formulario de cambio de contraseña.</summary>
public sealed class PerfilViewModel
{
    /// <summary>Datos del perfil.</summary>
    public PerfilDto Perfil { get; set; } = new();

    /// <summary>Formulario de cambio de contraseña.</summary>
    public CambiarContrasenaDto Contrasena { get; set; } = new();
}
