using EventosCostaRica.Application.Cartelera;
using EventosCostaRica.Application.Comun;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Cartelera pública y detalle de eventos (spec 004), accesible sin sesión.</summary>
[AllowAnonymous]
public sealed class CarteleraController : ControladorBase
{
    private readonly IServicioCartelera _cartelera;

    /// <summary>Crea el controlador.</summary>
    /// <param name="cartelera">Servicio de cartelera.</param>
    public CarteleraController(IServicioCartelera cartelera)
    {
        _cartelera = cartelera;
    }

    /// <summary>Página de inicio con los eventos próximos.</summary>
    /// <param name="filtro">Texto, categoría y página de la URL.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista de tarjetas.</returns>
    [HttpGet("/")]
    public async Task<IActionResult> Index([FromQuery] FiltroCarteleraDto filtro, CancellationToken ct)
    {
        var respuesta = await _cartelera.ObtenerCarteleraAsync(filtro, ct);
        if (respuesta.Dato is null)
        {
            return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
        }

        if (!respuesta.EsCorrecto)
        {
            ViewData["Aviso"] = respuesta.Mensaje;
        }

        return View(respuesta.Dato);
    }

    /// <summary>Detalle público de un evento.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Detalle o "Evento no disponible" (404).</returns>
    [HttpGet("/eventos/{id:int}")]
    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var respuesta = await _cartelera.ObtenerDetalleAsync(id, User.IsInRole(Roles.Administrador), ct);
        if (!respuesta.EsCorrecto)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NoDisponible");
        }

        return View(respuesta.Dato);
    }
}
