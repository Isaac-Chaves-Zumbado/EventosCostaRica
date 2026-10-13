using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.MisBoletos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Boletos comprados por el usuario de la sesión (spec 006).</summary>
[Authorize(Policy = Politicas.UsuarioAutenticado)]
[Route("mis-boletos")]
public sealed class MisBoletosController : ControladorBase
{
    private readonly IServicioMisBoletos _misBoletos;

    /// <summary>Crea el controlador.</summary>
    /// <param name="misBoletos">Servicio de Mis boletos.</param>
    public MisBoletosController(IServicioMisBoletos misBoletos)
    {
        _misBoletos = misBoletos;
    }

    /// <summary>Pestañas Próximos y Pasados con una tarjeta por evento.</summary>
    /// <param name="filtro">Pestaña y página de la URL.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista de Mis boletos.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] FiltroMisBoletosDto filtro, CancellationToken ct)
    {
        // El usuario sale siempre de la sesión (research R4): nunca de la URL.
        var respuesta = await _misBoletos.ObtenerAsync(UsuarioActualId, filtro, ct);
        if (respuesta.Dato is null)
        {
            return ResultadoError(respuesta, () => RedirectToAction("Index", "Cartelera"));
        }

        if (!respuesta.EsCorrecto)
        {
            ViewData["Aviso"] = respuesta.Mensaje;
        }

        return View(respuesta.Dato);
    }
}
