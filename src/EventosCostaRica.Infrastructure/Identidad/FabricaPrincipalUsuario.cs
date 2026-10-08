using System.Globalization;
using System.Security.Claims;
using EventosCostaRica.Application.Comun;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace EventosCostaRica.Infrastructure.Identidad;

/// <summary>
/// Agrega al principal el nombre completo y la marca de cambio obligatorio de contraseña.
/// Con el security stamp validado en cada petición, estos claims siempre están al día.
/// </summary>
internal sealed class FabricaPrincipalUsuario : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<Guid>>
{
    /// <summary>Crea la fábrica.</summary>
    /// <param name="userManager">Administrador de usuarios.</param>
    /// <param name="roleManager">Administrador de roles.</param>
    /// <param name="options">Opciones de Identity.</param>
    public FabricaPrincipalUsuario(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    /// <inheritdoc />
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identidad = await base.GenerateClaimsAsync(user);
        identidad.AddClaim(new Claim(ClaimsSistema.NombreCompleto, $"{user.Nombre} {user.Apellidos}"));
        identidad.AddClaim(new Claim(
            ClaimsSistema.DebeCambiarContrasena,
            user.DebeCambiarContrasena.ToString(CultureInfo.InvariantCulture).ToLowerInvariant()));
        return identidad;
    }
}
