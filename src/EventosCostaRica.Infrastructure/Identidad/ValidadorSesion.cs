using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.Infrastructure.Identidad;

/// <summary>
/// Valida la sesión en cada petición: security stamp (cambio de contraseña, restablecimiento,
/// desactivación) y estado activo del usuario. Si la sesión cae, el login muestra el motivo.
/// </summary>
internal static class ValidadorSesion
{
    /// <summary>Clave de <see cref="Microsoft.AspNetCore.Http.HttpContext.Items"/> con el motivo del cierre.</summary>
    internal const string ClaveMotivo = "MotivoCierreSesion";

    /// <summary>Motivo: la cuenta fue desactivada.</summary>
    internal const string MotivoDesactivada = "desactivada";

    /// <summary>Motivo: la sesión se cerró (contraseña cambiada o restablecida).</summary>
    internal const string MotivoSesionCerrada = "sesion-cerrada";

    /// <summary>Evento <c>OnValidatePrincipal</c> de la cookie.</summary>
    /// <param name="contexto">Contexto de validación.</param>
    /// <returns>Tarea asíncrona.</returns>
    public static async Task ValidarAsync(CookieValidatePrincipalContext contexto)
    {
        var idTexto = contexto.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        await SecurityStampValidator.ValidatePrincipalAsync(contexto);

        var userManager = contexto.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var cuenta = idTexto is null ? null : await userManager.FindByIdAsync(idTexto);
        var inactiva = cuenta is not null && !cuenta.Activo;

        // Comparación explícita del stamp: no depende del intervalo ni de la resolución del reloj.
        var tipoStamp = userManager.Options.ClaimsIdentity.SecurityStampClaimType;
        var stampDesactualizado = contexto.Principal is not null
            && userManager.SupportsUserSecurityStamp
            && (cuenta is null || !string.Equals(contexto.Principal.FindFirstValue(tipoStamp), cuenta.SecurityStamp, StringComparison.Ordinal));

        if (contexto.Principal is null || inactiva || stampDesactualizado)
        {
            if (contexto.Principal is not null)
            {
                contexto.RejectPrincipal();
                await contexto.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            }

            contexto.HttpContext.Items[ClaveMotivo] = inactiva ? MotivoDesactivada : MotivoSesionCerrada;
        }
    }

    /// <summary>Evento <c>OnRedirectToLogin</c>: agrega el motivo del cierre a la URL del login.</summary>
    /// <param name="contexto">Contexto de redirección.</param>
    /// <returns>Tarea completada.</returns>
    public static Task RedirigirAlLoginAsync(RedirectContext<CookieAuthenticationOptions> contexto)
    {
        var destino = contexto.RedirectUri;
        if (contexto.HttpContext.Items.TryGetValue(ClaveMotivo, out var motivo) && motivo is string texto)
        {
            destino = QueryHelpers.AddQueryString(destino, "motivo", texto);
        }

        contexto.Response.Redirect(destino);
        return Task.CompletedTask;
    }
}
