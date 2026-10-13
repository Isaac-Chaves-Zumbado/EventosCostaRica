using EventosCostaRica.Application.Comun;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EventosCostaRica.Web.Filtros;

/// <summary>
/// Si el usuario debe cambiar la contraseña asignada por un administrador, solo puede usar
/// el cambio obligatorio, cerrar sesión o ver errores (spec 001 FR-018, spec 002 FR-014).
/// </summary>
internal sealed class FiltroCambioContrasenaObligatorio : IActionFilter
{
    private static readonly HashSet<string> AccionesPermitidas = new(StringComparer.OrdinalIgnoreCase)
    {
        "Cuenta.CambiarContrasenaObligatoria",
        "Cuenta.CerrarSesion",
        "Error.Index",
    };

    /// <inheritdoc />
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var usuario = context.HttpContext.User;
        if (usuario.Identity?.IsAuthenticated != true
            || !string.Equals(usuario.FindFirst(ClaimsSistema.DebeCambiarContrasena)?.Value, "true", StringComparison.Ordinal))
        {
            return;
        }

        if (context.ActionDescriptor is ControllerActionDescriptor accion
            && AccionesPermitidas.Contains($"{accion.ControllerName}.{accion.ActionName}"))
        {
            return;
        }

        context.Result = new RedirectToActionResult("CambiarContrasenaObligatoria", "Cuenta", null);
    }

    /// <inheritdoc />
    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
