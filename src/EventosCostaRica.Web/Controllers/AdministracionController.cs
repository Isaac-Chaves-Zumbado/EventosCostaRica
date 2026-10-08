using EventosCostaRica.Application.Comun;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Panel de administración (solo Administrador).</summary>
[Route("admin")]
[Authorize(Policy = Politicas.SoloAdministrador)]
public sealed class AdministracionController : ControladorBase
{
    /// <summary>Panel con accesos a los módulos de administración y reportes.</summary>
    /// <returns>Vista del panel.</returns>
    [HttpGet("")]
    public IActionResult Index() => View();
}
