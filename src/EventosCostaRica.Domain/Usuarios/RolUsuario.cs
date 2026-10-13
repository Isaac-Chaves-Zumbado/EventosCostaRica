namespace EventosCostaRica.Domain.Usuarios;

/// <summary>Rol de un usuario. Cada usuario tiene exactamente uno.</summary>
public enum RolUsuario
{
    /// <summary>Cliente: ve eventos y compra boletos.</summary>
    Cliente = 1,

    /// <summary>Administrador: administra usuarios, eventos y reportes.</summary>
    Administrador = 2,
}
