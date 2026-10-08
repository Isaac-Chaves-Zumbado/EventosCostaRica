using Microsoft.AspNetCore.Identity;

namespace EventosCostaRica.Infrastructure.Identidad;

/// <summary>
/// Cuenta persistida por ASP.NET Core Identity con los datos extra del sistema.
/// La representación de dominio es <see cref="Domain.Usuarios.Usuario"/>.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>Nombre (≤100).</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Apellidos (≤100).</summary>
    public string Apellidos { get; set; } = string.Empty;

    /// <summary>Indica si la cuenta está activa.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Indica si debe cambiar la contraseña al iniciar sesión.</summary>
    public bool DebeCambiarContrasena { get; set; }

    /// <summary>Fecha de registro en hora de Costa Rica.</summary>
    public DateTime FechaRegistro { get; set; }

    /// <summary>Nombre, apellidos y correo en minúsculas y sin tildes (búsqueda, spec 002).</summary>
    public string BusquedaNormalizada { get; set; } = string.Empty;
}
