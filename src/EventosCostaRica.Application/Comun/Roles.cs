namespace EventosCostaRica.Application.Comun;

/// <summary>Nombres de los roles del sistema.</summary>
public static class Roles
{
    /// <summary>Rol de administrador.</summary>
    public const string Administrador = "Administrador";

    /// <summary>Rol de cliente.</summary>
    public const string Cliente = "Cliente";
}

/// <summary>Nombres de las políticas de autorización.</summary>
public static class Politicas
{
    /// <summary>Solo usuarios con rol Administrador.</summary>
    public const string SoloAdministrador = "SoloAdministrador";

    /// <summary>Cualquier usuario autenticado.</summary>
    public const string UsuarioAutenticado = "UsuarioAutenticado";
}
