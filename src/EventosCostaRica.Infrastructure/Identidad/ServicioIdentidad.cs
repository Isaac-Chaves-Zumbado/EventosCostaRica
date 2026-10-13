using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Usuarios;
using Microsoft.AspNetCore.Identity;

namespace EventosCostaRica.Infrastructure.Identidad;

/// <summary>Operaciones de identidad implementadas con ASP.NET Core Identity.</summary>
internal sealed class ServicioIdentidad : IServicioIdentidad
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    /// <summary>Crea el servicio.</summary>
    /// <param name="userManager">Administrador de usuarios de Identity.</param>
    /// <param name="signInManager">Administrador de sesiones de Identity.</param>
    public ServicioIdentidad(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    /// <inheritdoc />
    public async Task<ResultadoInicioSesion> IniciarSesionAsync(string correo, string contrasena, CancellationToken ct)
    {
        var cuenta = await _userManager.FindByEmailAsync(correo);
        if (cuenta is null)
        {
            return new ResultadoInicioSesion(EstadoInicioSesion.CredencialesInvalidas);
        }

        if (!cuenta.Activo)
        {
            // Sin sumar intentos: solo se revela "desactivada" a quien conoce la contraseña.
            var correcta = await _userManager.CheckPasswordAsync(cuenta, contrasena);
            return new ResultadoInicioSesion(correcta ? EstadoInicioSesion.Desactivado : EstadoInicioSesion.CredencialesInvalidas);
        }

        var resultado = await _signInManager.PasswordSignInAsync(cuenta, contrasena, isPersistent: false, lockoutOnFailure: true);
        if (resultado.IsLockedOut)
        {
            return new ResultadoInicioSesion(EstadoInicioSesion.Bloqueado);
        }

        if (!resultado.Succeeded)
        {
            return new ResultadoInicioSesion(EstadoInicioSesion.CredencialesInvalidas);
        }

        var rol = await ObtenerRolAsync(cuenta);
        var sesion = new SesionDto(cuenta.Id, $"{cuenta.Nombre} {cuenta.Apellidos}", rol, cuenta.DebeCambiarContrasena);
        return new ResultadoInicioSesion(EstadoInicioSesion.Exitoso, sesion);
    }

    /// <inheritdoc />
    public Task CerrarSesionAsync(CancellationToken ct) => _signInManager.SignOutAsync();

    /// <inheritdoc />
    public async Task<Resultado> CrearUsuarioAsync(Usuario usuario, string contrasena, CancellationToken ct)
    {
        var cuenta = new ApplicationUser
        {
            Id = usuario.Id,
            UserName = usuario.Correo,
            Email = usuario.Correo,
            Nombre = usuario.Nombre,
            Apellidos = usuario.Apellidos,
            Activo = usuario.Activo,
            DebeCambiarContrasena = usuario.DebeCambiarContrasena,
            FechaRegistro = usuario.FechaRegistro,
            LockoutEnabled = true,
        };
        AplicarDatosDerivados(cuenta);

        var creacion = await _userManager.CreateAsync(cuenta, contrasena);
        if (!creacion.Succeeded)
        {
            return AResultado(creacion);
        }

        var rol = await _userManager.AddToRoleAsync(cuenta, NombreRol(usuario.Rol));
        return AResultado(rol);
    }

    /// <inheritdoc />
    public async Task<Resultado> ActualizarDatosAsync(Usuario usuario, CancellationToken ct)
    {
        var cuenta = await _userManager.FindByIdAsync(usuario.Id.ToString());
        if (cuenta is null)
        {
            return Resultado.Error("Usuario no encontrado");
        }

        cuenta.Nombre = usuario.Nombre;
        cuenta.Apellidos = usuario.Apellidos;
        cuenta.Email = usuario.Correo;
        cuenta.UserName = usuario.Correo;
        cuenta.DebeCambiarContrasena = usuario.DebeCambiarContrasena;
        if (cuenta.Activo != usuario.Activo)
        {
            cuenta.Activo = usuario.Activo;
            cuenta.LockoutEnd = usuario.Activo ? null : DateTimeOffset.MaxValue;
            if (usuario.Activo)
            {
                cuenta.AccessFailedCount = 0;
            }
        }

        AplicarDatosDerivados(cuenta);
        var actualizacion = await _userManager.UpdateAsync(cuenta);
        if (!actualizacion.Succeeded)
        {
            return AResultado(actualizacion);
        }

        var rolActual = await ObtenerRolAsync(cuenta);
        if (rolActual != usuario.Rol)
        {
            var quitar = await _userManager.RemoveFromRoleAsync(cuenta, NombreRol(rolActual));
            if (!quitar.Succeeded)
            {
                return AResultado(quitar);
            }

            return AResultado(await _userManager.AddToRoleAsync(cuenta, NombreRol(usuario.Rol)));
        }

        return Resultado.Exito();
    }

    /// <inheritdoc />
    public async Task<Resultado> CambiarContrasenaAsync(Guid usuarioId, string actual, string nueva, CancellationToken ct)
    {
        var cuenta = await _userManager.FindByIdAsync(usuarioId.ToString());
        if (cuenta is null)
        {
            return Resultado.Error("Usuario no encontrado");
        }

        // ChangePasswordAsync rota el security stamp: las demás sesiones caen en su siguiente acción.
        var cambio = await _userManager.ChangePasswordAsync(cuenta, actual, nueva);
        if (!cambio.Succeeded)
        {
            return AResultado(cambio);
        }

        await _signInManager.RefreshSignInAsync(cuenta);
        return Resultado.Exito();
    }

    /// <inheritdoc />
    public async Task<Resultado> RestablecerContrasenaAsync(Guid usuarioId, string nueva, CancellationToken ct)
    {
        var cuenta = await _userManager.FindByIdAsync(usuarioId.ToString());
        if (cuenta is null)
        {
            return Resultado.Error("Usuario no encontrado");
        }

        // ResetPasswordAsync aplica la política y rota el security stamp.
        var token = await _userManager.GeneratePasswordResetTokenAsync(cuenta);
        var cambio = await _userManager.ResetPasswordAsync(cuenta, token, nueva);
        if (!cambio.Succeeded)
        {
            return AResultado(cambio);
        }

        if (cuenta.Activo)
        {
            await _userManager.SetLockoutEndDateAsync(cuenta, null);
        }

        await _userManager.ResetAccessFailedCountAsync(cuenta);
        return Resultado.Exito();
    }

    /// <inheritdoc />
    public async Task InvalidarSesionesAsync(Guid usuarioId, CancellationToken ct)
    {
        var cuenta = await _userManager.FindByIdAsync(usuarioId.ToString());
        if (cuenta is not null)
        {
            await _userManager.UpdateSecurityStampAsync(cuenta);
        }
    }

    /// <inheritdoc />
    public async Task IniciarSesionDirectaAsync(Guid usuarioId, CancellationToken ct)
    {
        var cuenta = await _userManager.FindByIdAsync(usuarioId.ToString());
        if (cuenta is not null)
        {
            await _signInManager.SignInAsync(cuenta, isPersistent: false);
        }
    }

    /// <inheritdoc />
    public async Task RefrescarSesionAsync(Guid usuarioId, CancellationToken ct)
    {
        var cuenta = await _userManager.FindByIdAsync(usuarioId.ToString());
        if (cuenta is not null)
        {
            await _signInManager.RefreshSignInAsync(cuenta);
        }
    }

    /// <summary>Convierte el rol de dominio al nombre del rol de Identity.</summary>
    /// <param name="rol">Rol de dominio.</param>
    /// <returns>Nombre del rol.</returns>
    internal static string NombreRol(RolUsuario rol) =>
        rol == RolUsuario.Administrador ? Roles.Administrador : Roles.Cliente;

    /// <summary>Recalcula columnas derivadas de los datos del usuario.</summary>
    /// <param name="cuenta">Cuenta a actualizar.</param>
    internal static void AplicarDatosDerivados(ApplicationUser cuenta) =>
        cuenta.BusquedaNormalizada = NormalizadorTexto.Normalizar($"{cuenta.Nombre} {cuenta.Apellidos} {cuenta.Email}");

    private async Task<RolUsuario> ObtenerRolAsync(ApplicationUser cuenta)
    {
        var roles = await _userManager.GetRolesAsync(cuenta);
        return roles.Contains(Roles.Administrador) ? RolUsuario.Administrador : RolUsuario.Cliente;
    }

    private static Resultado AResultado(IdentityResult resultado) =>
        resultado.Succeeded
            ? Resultado.Exito()
            : Resultado.Error(string.Join(" ", resultado.Errors.Select(e => e.Description).Distinct(StringComparer.Ordinal)));
}
