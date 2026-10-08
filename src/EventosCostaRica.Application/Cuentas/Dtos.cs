using EventosCostaRica.Domain.Usuarios;

namespace EventosCostaRica.Application.Cuentas;

/// <summary>Datos del formulario de inicio de sesión.</summary>
public sealed class IniciarSesionDto
{
    /// <summary>Correo.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Contraseña.</summary>
    public string Contrasena { get; set; } = string.Empty;
}

/// <summary>Datos del formulario de registro público de clientes.</summary>
public sealed class RegistroClienteDto
{
    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Apellidos.</summary>
    public string Apellidos { get; set; } = string.Empty;

    /// <summary>Correo.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Contraseña.</summary>
    public string Contrasena { get; set; } = string.Empty;

    /// <summary>Confirmación de la contraseña.</summary>
    public string ConfirmacionContrasena { get; set; } = string.Empty;
}

/// <summary>Datos de la sesión iniciada.</summary>
/// <param name="UsuarioId">Identificador del usuario.</param>
/// <param name="NombreCompleto">Nombre y apellidos.</param>
/// <param name="Rol">Rol.</param>
/// <param name="DebeCambiarContrasena">Marca de cambio obligatorio de contraseña.</param>
public sealed record SesionDto(Guid UsuarioId, string NombreCompleto, RolUsuario Rol, bool DebeCambiarContrasena);

/// <summary>Datos del perfil del usuario.</summary>
public sealed class PerfilDto
{
    /// <summary>Identificador.</summary>
    public Guid Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Apellidos.</summary>
    public string Apellidos { get; set; } = string.Empty;

    /// <summary>Correo (no editable).</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol (no editable).</summary>
    public RolUsuario Rol { get; set; }
}

/// <summary>Datos para actualizar el perfil.</summary>
public sealed class ActualizarPerfilDto
{
    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Apellidos.</summary>
    public string Apellidos { get; set; } = string.Empty;
}

/// <summary>Datos para cambiar la contraseña indicando la actual.</summary>
public sealed class CambiarContrasenaDto
{
    /// <summary>Contraseña actual.</summary>
    public string ContrasenaActual { get; set; } = string.Empty;

    /// <summary>Nueva contraseña.</summary>
    public string NuevaContrasena { get; set; } = string.Empty;

    /// <summary>Confirmación de la nueva contraseña.</summary>
    public string ConfirmacionContrasena { get; set; } = string.Empty;
}
