using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Páginas de error (404, 403, 500).</summary>
[AllowAnonymous]
[Route("error")]
public sealed class ErrorController : Controller
{
    /// <summary>Muestra la página de error según el código.</summary>
    /// <param name="codigo">Código HTTP.</param>
    /// <returns>Vista de error.</returns>
    [HttpGet("{codigo:int?}")]
    [IgnoreAntiforgeryToken]
    public IActionResult Index(int? codigo)
    {
        var estado = codigo ?? StatusCodes.Status500InternalServerError;
        Response.StatusCode = estado;
        ViewData["Title"] = "Error";
        var mensaje = estado switch
        {
            StatusCodes.Status404NotFound => "Página no encontrada",
            StatusCodes.Status403Forbidden => "Acceso denegado",
            _ => "Ocurrió un error inesperado. Intenta de nuevo más tarde.",
        };
        return View("Index", mensaje);
    }
}
