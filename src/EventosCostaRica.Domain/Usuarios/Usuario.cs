using EventosCostaRica.Domain.Comun;

namespace EventosCostaRica.Domain.Usuarios;

/// <summary>
/// Persona con acceso al sistema. La persistencia la realiza Identity en Infrastructure;
/// aquí viven las reglas de negocio del usuario (constitución, principio II).
/// </summary>
public sealed class Usuario : Entidad<Guid>
{
    /// <summary>Longitud máxima de nombre y apellidos.</summary>
    public const int LongitudMaximaNombre = 100;

    /// <summary>Longitud máxima del correo.</summary>
    public const int LongitudMaximaCorreo = 150;

    private Usuario()
    {
    }

    /// <summary>Nombre (1–100 caracteres).</summary>
    public string Nombre { get; private set; } = string.Empty;

    /// <summary>Apellidos (1–100 caracteres).</summary>
    public string Apellidos { get; private set; } = string.Empty;

    /// <summary>Correo electrónico; identificador de acceso, único sin distinguir mayúsculas.</summary>
    public string Correo { get; private set; } = string.Empty;

    /// <summary>Rol del usuario.</summary>
    public RolUsuario Rol { get; private set; }

    /// <summary>Indica si la cuenta está activa.</summary>
    public bool Activo { get; private set; }

    /// <summary>Indica si debe cambiar la contraseña en su siguiente inicio de sesión.</summary>
    public bool DebeCambiarContrasena { get; private set; }

    /// <summary>Fecha de registro en hora de Costa Rica.</summary>
    public DateTime FechaRegistro { get; private set; }

    /// <summary>Nombre y apellidos.</summary>
    public string NombreCompleto => $"{Nombre} {Apellidos}";

    /// <summary>Crea un cliente desde el registro público.</summary>
    /// <param name="nombre">Nombre.</param>
    /// <param name="apellidos">Apellidos.</param>
    /// <param name="correo">Correo.</param>
    /// <param name="ahora">Fecha y hora actual de Costa Rica.</param>
    /// <returns>El nuevo usuario o el error de validación.</returns>
    public static Resultado<Usuario> RegistrarCliente(string nombre, string apellidos, string correo, DateTime ahora) =>
        Crear(nombre, apellidos, correo, RolUsuario.Cliente, debeCambiarContrasena: false, ahora);

    /// <summary>
    /// Reconstruye un usuario existente a partir de los datos persistidos (uso exclusivo de Infrastructure).
    /// </summary>
    /// <param name="id">Identificador.</param>
    /// <param name="nombre">Nombre.</param>
    /// <param name="apellidos">Apellidos.</param>
    /// <param name="correo">Correo.</param>
    /// <param name="rol">Rol.</param>
    /// <param name="activo">Estado.</param>
    /// <param name="debeCambiarContrasena">Marca de cambio obligatorio.</param>
    /// <param name="fechaRegistro">Fecha de registro.</param>
    /// <returns>El usuario reconstruido.</returns>
    public static Usuario Reconstituir(
        Guid id,
        string nombre,
        string apellidos,
        string correo,
        RolUsuario rol,
        bool activo,
        bool debeCambiarContrasena,
        DateTime fechaRegistro) => new()
        {
            Id = id,
            Nombre = nombre,
            Apellidos = apellidos,
            Correo = correo,
            Rol = rol,
            Activo = activo,
            DebeCambiarContrasena = debeCambiarContrasena,
            FechaRegistro = fechaRegistro,
        };

    /// <summary>Actualiza nombre y apellidos desde Mi perfil.</summary>
    /// <param name="nombre">Nuevo nombre.</param>
    /// <param name="apellidos">Nuevos apellidos.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado ActualizarPerfil(string nombre, string apellidos)
    {
        var validacion = ValidarNombres(nombre, apellidos);
        if (!validacion.EsCorrecto)
        {
            return validacion;
        }

        Nombre = nombre.Trim();
        Apellidos = apellidos.Trim();
        return Resultado.Exito();
    }

    /// <summary>Indica que el usuario ya cambió la contraseña asignada por un administrador.</summary>
    public void MarcarContrasenaCambiada() => DebeCambiarContrasena = false;

    /// <summary>Mensaje cuando un administrador intenta quitarse su propio rol.</summary>
    public const string MensajeQuitarsePropioRol = "No puedes quitarte tu propio rol de administrador";

    /// <summary>Mensaje cuando un administrador intenta desactivarse.</summary>
    public const string MensajeDesactivarsePropiaCuenta = "No puedes desactivar tu propia cuenta";

    /// <summary>Mensaje cuando la operación dejaría al sistema sin administradores activos.</summary>
    public const string MensajeUltimoAdministrador = "El sistema debe tener al menos un administrador activo";

    /// <summary>Mensaje cuando un administrador intenta restablecer su propia contraseña.</summary>
    public const string MensajeRestablecerPropia = "Para cambiar tu contraseña usa Mi perfil";

    /// <summary>
    /// Crea un usuario desde la administración: activo, con el rol indicado y obligado a cambiar
    /// la contraseña asignada (spec 002, FR-014).
    /// </summary>
    /// <param name="nombre">Nombre.</param>
    /// <param name="apellidos">Apellidos.</param>
    /// <param name="correo">Correo.</param>
    /// <param name="rol">Rol.</param>
    /// <param name="ahora">Fecha y hora actual de Costa Rica.</param>
    /// <returns>El usuario o el error de validación.</returns>
    public static Resultado<Usuario> CrearPorAdministrador(string nombre, string apellidos, string correo, RolUsuario rol, DateTime ahora) =>
        Crear(nombre, apellidos, correo, rol, debeCambiarContrasena: true, ahora);

    /// <summary>Actualiza nombre, apellidos y correo (administración).</summary>
    /// <param name="nombre">Nombre.</param>
    /// <param name="apellidos">Apellidos.</param>
    /// <param name="correo">Correo.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado ActualizarDatos(string nombre, string apellidos, string correo)
    {
        var validacion = ValidarDatos(nombre, apellidos, correo);
        if (!validacion.EsCorrecto)
        {
            return validacion;
        }

        Nombre = nombre.Trim();
        Apellidos = apellidos.Trim();
        Correo = NormalizarCorreo(correo);
        return Resultado.Exito();
    }

    /// <summary>
    /// Cambia el rol. Primero aplica la regla de propia cuenta y luego la de último administrador.
    /// </summary>
    /// <param name="nuevoRol">Nuevo rol.</param>
    /// <param name="actorId">Administrador que hace el cambio.</param>
    /// <param name="administradoresActivos">Administradores activos contados dentro de la transacción.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado CambiarRol(RolUsuario nuevoRol, Guid actorId, int administradoresActivos)
    {
        if (nuevoRol == Rol)
        {
            return Resultado.Exito();
        }

        if (Rol == RolUsuario.Administrador)
        {
            if (actorId == Id)
            {
                return Resultado.Error(MensajeQuitarsePropioRol);
            }

            if (Activo && administradoresActivos <= 1)
            {
                return Resultado.Error(MensajeUltimoAdministrador);
            }
        }

        Rol = nuevoRol;
        return Resultado.Exito();
    }

    /// <summary>Desactiva la cuenta (reemplaza el borrado; el historial se conserva).</summary>
    /// <param name="actorId">Administrador que desactiva.</param>
    /// <param name="administradoresActivos">Administradores activos contados dentro de la transacción.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado Desactivar(Guid actorId, int administradoresActivos)
    {
        if (actorId == Id)
        {
            return Resultado.Error(MensajeDesactivarsePropiaCuenta);
        }

        if (!Activo)
        {
            return Resultado.Error("El usuario ya está desactivado");
        }

        if (Rol == RolUsuario.Administrador && administradoresActivos <= 1)
        {
            return Resultado.Error(MensajeUltimoAdministrador);
        }

        Activo = false;
        return Resultado.Exito();
    }

    /// <summary>Reactiva una cuenta desactivada.</summary>
    /// <returns>Resultado de la regla.</returns>
    public Resultado Reactivar()
    {
        if (Activo)
        {
            return Resultado.Error("El usuario ya está activo");
        }

        Activo = true;
        return Resultado.Exito();
    }

    /// <summary>Verifica que el administrador no restablezca su propia contraseña.</summary>
    /// <param name="actorId">Administrador que restablece.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado ValidarRestablecimiento(Guid actorId) =>
        actorId == Id ? Resultado.Error(MensajeRestablecerPropia) : Resultado.Exito();

    /// <summary>Obliga a cambiar la contraseña en el siguiente inicio de sesión.</summary>
    public void MarcarCambioObligatorio() => DebeCambiarContrasena = true;

    /// <summary>Normaliza un correo: recorta espacios.</summary>
    /// <param name="correo">Correo escrito por el usuario.</param>
    /// <returns>Correo sin espacios al inicio ni al final.</returns>
    public static string NormalizarCorreo(string? correo) => (correo ?? string.Empty).Trim();

    /// <summary>Crea un usuario validando sus datos.</summary>
    /// <param name="nombre">Nombre.</param>
    /// <param name="apellidos">Apellidos.</param>
    /// <param name="correo">Correo.</param>
    /// <param name="rol">Rol.</param>
    /// <param name="debeCambiarContrasena">Marca de cambio obligatorio.</param>
    /// <param name="ahora">Fecha y hora actual.</param>
    /// <returns>El usuario o el error.</returns>
    internal static Resultado<Usuario> Crear(
        string nombre,
        string apellidos,
        string correo,
        RolUsuario rol,
        bool debeCambiarContrasena,
        DateTime ahora)
    {
        var validacion = ValidarDatos(nombre, apellidos, correo);
        if (!validacion.EsCorrecto)
        {
            return Resultado<Usuario>.Error(validacion.Mensaje);
        }

        return Resultado<Usuario>.Exito(new Usuario
        {
            Id = Guid.NewGuid(),
            Nombre = nombre.Trim(),
            Apellidos = apellidos.Trim(),
            Correo = NormalizarCorreo(correo),
            Rol = rol,
            Activo = true,
            DebeCambiarContrasena = debeCambiarContrasena,
            FechaRegistro = ahora,
        });
    }

    /// <summary>Valida nombre, apellidos y correo.</summary>
    /// <param name="nombre">Nombre.</param>
    /// <param name="apellidos">Apellidos.</param>
    /// <param name="correo">Correo.</param>
    /// <returns>Resultado de la validación.</returns>
    internal static Resultado ValidarDatos(string nombre, string apellidos, string correo)
    {
        var nombres = ValidarNombres(nombre, apellidos);
        if (!nombres.EsCorrecto)
        {
            return nombres;
        }

        var correoNormalizado = NormalizarCorreo(correo);
        if (correoNormalizado.Length == 0 || correoNormalizado.Length > LongitudMaximaCorreo || !EsCorreoValido(correoNormalizado))
        {
            return Resultado.Error("El correo no tiene un formato válido o supera los 150 caracteres.");
        }

        return Resultado.Exito();
    }

    private static Resultado ValidarNombres(string nombre, string apellidos)
    {
        if (!EsTextoValido(nombre))
        {
            return Resultado.Error("El nombre es obligatorio y debe tener entre 1 y 100 caracteres.");
        }

        if (!EsTextoValido(apellidos))
        {
            return Resultado.Error("Los apellidos son obligatorios y deben tener entre 1 y 100 caracteres.");
        }

        return Resultado.Exito();
    }

    private static bool EsTextoValido(string? texto)
    {
        var recortado = (texto ?? string.Empty).Trim();
        return recortado.Length is > 0 and <= LongitudMaximaNombre;
    }

    private static bool EsCorreoValido(string correo)
    {
        var arroba = correo.IndexOf('@', StringComparison.Ordinal);
        return arroba > 0
            && arroba == correo.LastIndexOf('@')
            && correo.IndexOf('.', arroba) > arroba + 1
            && !correo.EndsWith('.')
            && !correo.Contains(' ', StringComparison.Ordinal);
    }
}
