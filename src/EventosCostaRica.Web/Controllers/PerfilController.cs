using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Web.Infraestructura;
using EventosCostaRica.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Mi perfil: datos y cambio de contraseña (spec 001, US5).</summary>
[Route("perfil")]
[Authorize(Policy = Politicas.UsuarioAutenticado)]
public sealed class PerfilController : ControladorBase
{
    private readonly IServicioPerfil _servicio;

    /// <summary>Crea el controlador.</summary>
    /// <param name="servicio">Servicio de perfil.</param>
    public PerfilController(IServicioPerfil servicio)
    {
        _servicio = servicio;
    }

    /// <summary>Muestra el perfil.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista compuesta: datos y formulario de contraseña.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var respuesta = await _servicio.ObtenerPerfilAsync(UsuarioActualId, ct);
        if (!respuesta.EsCorrecto || respuesta.Dato is null)
        {
            return ResultadoError(respuesta, () => RedirectToAction("Index", "Cartelera"));
        }

        return View(new PerfilViewModel { Perfil = respuesta.Dato });
    }

    /// <summary>Actualiza nombre y apellidos.</summary>
    /// <param name="dto">Nuevos datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección o la vista con errores.</returns>
    [HttpPost("")]
    public async Task<IActionResult> ActualizarDatos([Bind(Prefix = "Perfil")] ActualizarPerfilDto dto, CancellationToken ct)
    {
        var respuesta = await _servicio.ActualizarPerfilAsync(UsuarioActualId, dto, ct);
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Index));
        }

        if (respuesta.Codigo != CodigosRespuesta.Validacion)
        {
            return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
        }

        AgregarErrores(respuesta, "Perfil");
        return await VistaConPerfilAsync(p =>
        {
            p.Nombre = dto.Nombre;
            p.Apellidos = dto.Apellidos;
        }, ct);
    }

    /// <summary>Cambia la contraseña; las demás sesiones se cierran.</summary>
    /// <param name="dto">Contraseñas.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección o la vista con errores.</returns>
    [HttpPost("contrasena")]
    public async Task<IActionResult> CambiarContrasena([Bind(Prefix = "Contrasena")] CambiarContrasenaDto dto, CancellationToken ct)
    {
        var respuesta = await _servicio.CambiarContrasenaAsync(UsuarioActualId, dto, ct);
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Index));
        }

        if (respuesta.Codigo != CodigosRespuesta.Validacion)
        {
            return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
        }

        AgregarErrores(respuesta, "Contrasena");
        return await VistaConPerfilAsync(_ => { }, ct);
    }

    private async Task<IActionResult> VistaConPerfilAsync(Action<PerfilDto> ajustar, CancellationToken ct)
    {
        var perfil = await _servicio.ObtenerPerfilAsync(UsuarioActualId, ct);
        if (perfil.Dato is null)
        {
            return ResultadoError(perfil, () => RedirectToAction("Index", "Cartelera"));
        }

        ajustar(perfil.Dato);
        return View(nameof(Index), new PerfilViewModel { Perfil = perfil.Dato });
    }
}
