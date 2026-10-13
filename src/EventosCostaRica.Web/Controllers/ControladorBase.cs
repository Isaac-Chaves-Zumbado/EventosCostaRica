using System.Security.Claims;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Web.Infraestructura;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>
/// Base de los controladores: traduce <see cref="Respuesta{T}"/> a ModelState, vistas y toasts
/// para mantener los controladores delgados (constitución, principio I).
/// </summary>
public abstract class ControladorBase : Controller
{
    /// <summary>Identificador del usuario de la sesión (o <see cref="Guid.Empty"/> si no hay sesión).</summary>
    protected Guid UsuarioActualId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    /// <summary>Copia los errores de validación de una respuesta 400 al ModelState.</summary>
    /// <typeparam name="T">Tipo de la respuesta.</typeparam>
    /// <param name="respuesta">Respuesta del servicio.</param>
    /// <param name="prefijo">Prefijo de los campos del formulario (si el modelo es compuesto).</param>
    protected void AgregarErrores<T>(Respuesta<T> respuesta, string prefijo = "")
    {
        if (respuesta.Errores.Count == 0)
        {
            ModelState.AddModelError(string.Empty, respuesta.Mensaje);
            return;
        }

        foreach (var (campo, mensajes) in respuesta.Errores)
        {
            var clave = string.IsNullOrEmpty(prefijo) ? campo : $"{prefijo}.{campo}";
            foreach (var mensaje in mensajes)
            {
                ModelState.AddModelError(clave, mensaje);
            }
        }
    }

    /// <summary>
    /// Resultado estándar para respuestas sin éxito que no se resuelven en el mismo formulario:
    /// 404 → vista NoEncontrado, 401/403 → acceso denegado, resto → mensaje y redirección.
    /// </summary>
    /// <typeparam name="T">Tipo de la respuesta.</typeparam>
    /// <param name="respuesta">Respuesta del servicio.</param>
    /// <param name="redireccion">Acción a la que se vuelve en 400/409/500.</param>
    /// <returns>Resultado de la acción.</returns>
    protected IActionResult ResultadoError<T>(Respuesta<T> respuesta, Func<IActionResult> redireccion)
    {
        switch (respuesta.Codigo)
        {
            case CodigosRespuesta.NoEncontrado:
                Response.StatusCode = StatusCodes.Status404NotFound;
                return View("NoEncontrado", respuesta.Mensaje);
            case CodigosRespuesta.NoAutorizado:
            case CodigosRespuesta.Prohibido:
                return RedirectToAction("AccesoDenegado", "Cuenta");
            default:
                TempData.MostrarError(respuesta.Mensaje);
                return redireccion();
        }
    }
}
