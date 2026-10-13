using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Web.Infraestructura;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Inicio y cierre de sesión, registro y cambio obligatorio de contraseña (spec 001).</summary>
[Route("cuenta")]
public sealed class CuentaController : ControladorBase
{
    private readonly IServicioCuenta _servicio;

    /// <summary>Crea el controlador.</summary>
    /// <param name="servicio">Servicio de cuentas.</param>
    public CuentaController(IServicioCuenta servicio)
    {
        _servicio = servicio;
    }

    /// <summary>Formulario de inicio de sesión.</summary>
    /// <param name="returnUrl">Página protegida que se intentaba abrir.</param>
    /// <param name="motivo">Motivo de un cierre de sesión forzado.</param>
    /// <returns>Vista o redirección si ya hay sesión.</returns>
    [HttpGet("iniciar-sesion")]
    [AllowAnonymous]
    public IActionResult IniciarSesion(string? returnUrl, string? motivo)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Cartelera");
        }

        PrepararVistaLogin(returnUrl, motivo);
        return View(new IniciarSesionDto());
    }

    /// <summary>Procesa el inicio de sesión.</summary>
    /// <param name="dto">Credenciales.</param>
    /// <param name="returnUrl">Página a la que volver (solo si es local).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección o la vista con el error.</returns>
    [HttpPost("iniciar-sesion")]
    [AllowAnonymous]
    public async Task<IActionResult> IniciarSesion(IniciarSesionDto dto, string? returnUrl, CancellationToken ct)
    {
        var respuesta = await _servicio.IniciarSesionAsync(dto, ct);
        if (!respuesta.EsCorrecto || respuesta.Dato is null)
        {
            AgregarErrores(respuesta);
            PrepararVistaLogin(returnUrl, null);
            dto.Contrasena = string.Empty;
            return View(dto);
        }

        if (respuesta.Dato.DebeCambiarContrasena)
        {
            return RedirectToAction(nameof(CambiarContrasenaObligatoria));
        }

        return RedirigirSeguro(returnUrl);
    }

    /// <summary>Formulario de registro de clientes.</summary>
    /// <param name="returnUrl">Página a la que volver tras registrarse.</param>
    /// <returns>Vista o redirección si ya hay sesión.</returns>
    [HttpGet("registrarse")]
    [AllowAnonymous]
    public IActionResult Registrarse(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Cartelera");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new RegistroClienteDto());
    }

    /// <summary>Procesa el registro.</summary>
    /// <param name="dto">Datos del registro.</param>
    /// <param name="returnUrl">Página a la que volver.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección o la vista con errores (conserva los datos).</returns>
    [HttpPost("registrarse")]
    [AllowAnonymous]
    public async Task<IActionResult> Registrarse(RegistroClienteDto dto, string? returnUrl, CancellationToken ct)
    {
        var respuesta = await _servicio.RegistrarClienteAsync(dto, ct);
        if (!respuesta.EsCorrecto)
        {
            AgregarErrores(respuesta);
            ViewData["ReturnUrl"] = returnUrl;
            dto.Contrasena = string.Empty;
            dto.ConfirmacionContrasena = string.Empty;
            return View(dto);
        }

        TempData.MostrarExito(respuesta.Mensaje);
        return RedirigirSeguro(returnUrl);
    }

    /// <summary>Cierra la sesión.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección al inicio.</returns>
    [HttpPost("cerrar-sesion")]
    [Authorize]
    public async Task<IActionResult> CerrarSesion(CancellationToken ct)
    {
        await _servicio.CerrarSesionAsync(ct);
        return RedirectToAction("Index", "Cartelera");
    }

    /// <summary>Página de acceso denegado.</summary>
    /// <returns>Vista 403.</returns>
    [HttpGet("acceso-denegado")]
    [AllowAnonymous]
    public IActionResult AccesoDenegado()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    /// <summary>Formulario de cambio obligatorio de contraseña.</summary>
    /// <returns>Vista.</returns>
    [HttpGet("cambiar-contrasena-obligatoria")]
    [Authorize(Policy = Politicas.UsuarioAutenticado)]
    public IActionResult CambiarContrasenaObligatoria() => View(new CambiarContrasenaDto());

    /// <summary>Procesa el cambio obligatorio de contraseña.</summary>
    /// <param name="dto">Contraseñas.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección al inicio o la vista con errores.</returns>
    [HttpPost("cambiar-contrasena-obligatoria")]
    [Authorize(Policy = Politicas.UsuarioAutenticado)]
    public async Task<IActionResult> CambiarContrasenaObligatoria(CambiarContrasenaDto dto, CancellationToken ct)
    {
        var respuesta = await _servicio.CambiarContrasenaObligatoriaAsync(UsuarioActualId, dto, ct);
        if (!respuesta.EsCorrecto)
        {
            AgregarErrores(respuesta);
            return View(new CambiarContrasenaDto());
        }

        TempData.MostrarExito(respuesta.Mensaje);
        return RedirectToAction("Index", "Cartelera");
    }

    private void PrepararVistaLogin(string? returnUrl, string? motivo)
    {
        ViewData["ReturnUrl"] = returnUrl;
        ViewData["Motivo"] = motivo switch
        {
            "desactivada" => ServicioCuenta.MensajeDesactivada,
            "sesion-cerrada" => "Tu sesión se cerró. Inicia sesión de nuevo.",
            _ => null,
        };
    }

    private IActionResult RedirigirSeguro(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Cartelera");
}
