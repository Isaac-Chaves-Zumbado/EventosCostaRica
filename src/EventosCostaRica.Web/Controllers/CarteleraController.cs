using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Página de inicio (temporal hasta la spec 004).</summary>
[AllowAnonymous]
public sealed class CarteleraController : ControladorBase
{
    /// <summary>Inicio.</summary>
    /// <returns>Vista "Próximamente".</returns>
    [HttpGet("/")]
    public IActionResult Index() => View();
}
