namespace EventosCostaRica.Application.Comun;

/// <summary>Tipos de claims propios del sistema.</summary>
public static class ClaimsSistema
{
    /// <summary>Nombre y apellidos del usuario.</summary>
    public const string NombreCompleto = "nombre_completo";

    /// <summary>"true" si el usuario debe cambiar la contraseña asignada por un administrador.</summary>
    public const string DebeCambiarContrasena = "debe_cambiar_contrasena";
}
