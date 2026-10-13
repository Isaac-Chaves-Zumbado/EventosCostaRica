using EventosCostaRica.Domain.Usuarios;

namespace EventosCostaRica.Application.Usuarios;

/// <summary>Estado por el que se filtra el listado de usuarios.</summary>
public enum EstadoFiltroUsuario
{
    /// <summary>Solo activos.</summary>
    Activos = 1,

    /// <summary>Solo desactivados.</summary>
    Desactivados = 2,
}

/// <summary>Filtro del listado de usuarios.</summary>
public sealed class FiltroUsuariosDto
{
    /// <summary>Tamaño de página del listado.</summary>
    public const int TamanoPagina = 10;

    /// <summary>Texto a buscar en nombre, apellidos o correo (≤100).</summary>
    public string? Busqueda { get; set; }

    /// <summary>Rol.</summary>
    public RolUsuario? Rol { get; set; }

    /// <summary>Estado.</summary>
    public EstadoFiltroUsuario? Estado { get; set; }

    /// <summary>Página (≥1).</summary>
    public int Pagina { get; set; } = 1;
}

/// <summary>Fila del listado de usuarios.</summary>
public sealed class UsuarioListadoDto
{
    /// <summary>Identificador.</summary>
    public Guid Id { get; set; }

    /// <summary>Nombre y apellidos.</summary>
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>Correo.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol.</summary>
    public RolUsuario Rol { get; set; }

    /// <summary>Estado.</summary>
    public bool Activo { get; set; }

    /// <summary>Fecha de registro.</summary>
    public DateTime FechaRegistro { get; set; }
}

/// <summary>Detalle de un usuario.</summary>
public sealed class UsuarioDetalleDto
{
    /// <summary>Identificador.</summary>
    public Guid Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Apellidos.</summary>
    public string Apellidos { get; set; } = string.Empty;

    /// <summary>Nombre y apellidos.</summary>
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>Correo.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol.</summary>
    public RolUsuario Rol { get; set; }

    /// <summary>Estado.</summary>
    public bool Activo { get; set; }

    /// <summary>Marca de cambio obligatorio de contraseña.</summary>
    public bool DebeCambiarContrasena { get; set; }

    /// <summary>Fecha de registro.</summary>
    public DateTime FechaRegistro { get; set; }
}

/// <summary>Datos para crear un usuario desde la administración.</summary>
public sealed class CrearUsuarioDto
{
    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Apellidos.</summary>
    public string Apellidos { get; set; } = string.Empty;

    /// <summary>Correo.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol.</summary>
    public RolUsuario Rol { get; set; } = RolUsuario.Cliente;

    /// <summary>Contraseña inicial (temporal).</summary>
    public string Contrasena { get; set; } = string.Empty;

    /// <summary>Confirmación.</summary>
    public string ConfirmacionContrasena { get; set; } = string.Empty;
}

/// <summary>Datos editables de un usuario.</summary>
public sealed class EditarUsuarioDto
{
    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Apellidos.</summary>
    public string Apellidos { get; set; } = string.Empty;

    /// <summary>Correo.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol.</summary>
    public RolUsuario Rol { get; set; }
}

/// <summary>Nueva contraseña asignada por un administrador.</summary>
public sealed class RestablecerContrasenaDto
{
    /// <summary>Nueva contraseña (temporal).</summary>
    public string NuevaContrasena { get; set; } = string.Empty;

    /// <summary>Confirmación.</summary>
    public string ConfirmacionContrasena { get; set; } = string.Empty;
}
