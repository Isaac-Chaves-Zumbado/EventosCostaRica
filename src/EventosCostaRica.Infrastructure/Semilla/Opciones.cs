using Microsoft.Extensions.Options;

namespace EventosCostaRica.Infrastructure.Semilla;

/// <summary>
/// Credenciales del administrador inicial. Se leen de user-secrets o variables de entorno,
/// nunca de archivos versionados (constitución, "Configuración").
/// </summary>
public sealed class OpcionesAdministradorInicial
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "AdministradorInicial";

    /// <summary>Correo del administrador.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Contraseña del administrador (debe cumplir la política).</summary>
    public string Contrasena { get; set; } = string.Empty;

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = "Administrador";

    /// <summary>Apellidos.</summary>
    public string Apellidos { get; set; } = "Inicial";

    /// <summary>Indica si las credenciales están completas.</summary>
    public bool EstaCompleta => !string.IsNullOrWhiteSpace(Correo) && !string.IsNullOrWhiteSpace(Contrasena);
}

/// <summary>Configuración de los datos de demostración.</summary>
public sealed class OpcionesDatosDemo
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "DatosDemo";

    /// <summary>Carga los datos de demostración (activado por defecto solo en desarrollo).</summary>
    public bool Habilitado { get; set; }

    /// <summary>Contraseña común de los clientes demo (user-secrets).</summary>
    public string ContrasenaClientes { get; set; } = string.Empty;
}

/// <summary>Valida que la demo habilitada tenga contraseña para los clientes.</summary>
internal sealed class ValidadorOpcionesDatosDemo : IValidateOptions<OpcionesDatosDemo>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, OpcionesDatosDemo options) =>
        options.Habilitado && string.IsNullOrWhiteSpace(options.ContrasenaClientes)
            ? ValidateOptionsResult.Fail(
                "DatosDemo:Habilitado es true pero falta DatosDemo:ContrasenaClientes. Configúrala con dotnet user-secrets.")
            : ValidateOptionsResult.Success;
}
