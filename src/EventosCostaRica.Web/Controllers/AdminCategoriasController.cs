using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Web.Infraestructura;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Administración de categorías (spec 003, US6).</summary>
[Route("admin/categorias")]
[Authorize(Policy = Politicas.SoloAdministrador)]
public sealed class AdminCategoriasController : ControladorBase
{
    private readonly IServicioCategorias _servicio;

    /// <summary>Crea el controlador.</summary>
    /// <param name="servicio">Servicio de categorías.</param>
    public AdminCategoriasController(IServicioCategorias servicio)
    {
        _servicio = servicio;
    }

    /// <summary>Listado.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var respuesta = await _servicio.ListarAsync(ct);
        return View(respuesta.Dato ?? []);
    }

    /// <summary>Crea una categoría.</summary>
    /// <param name="dto">Datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección al listado con el resultado.</returns>
    [HttpPost("")]
    public async Task<IActionResult> Crear(CategoriaFormularioDto dto, CancellationToken ct) =>
        Resultado(await _servicio.CrearAsync(dto, ct));

    /// <summary>Renombra una categoría.</summary>
    /// <param name="id">Categoría.</param>
    /// <param name="dto">Datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección.</returns>
    [HttpPost("{id:int}/renombrar")]
    public async Task<IActionResult> Renombrar(int id, CategoriaFormularioDto dto, CancellationToken ct) =>
        Resultado(await _servicio.RenombrarAsync(id, dto, ct));

    /// <summary>Desactiva una categoría.</summary>
    /// <param name="id">Categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección.</returns>
    [HttpPost("{id:int}/desactivar")]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct) =>
        Resultado(await _servicio.DesactivarAsync(id, ct));

    /// <summary>Reactiva una categoría.</summary>
    /// <param name="id">Categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección.</returns>
    [HttpPost("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int id, CancellationToken ct) =>
        Resultado(await _servicio.ReactivarAsync(id, ct));

    /// <summary>Elimina una categoría sin eventos; si tiene, ofrece desactivarla.</summary>
    /// <param name="id">Categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección.</returns>
    [HttpPost("{id:int}/eliminar")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await _servicio.EliminarAsync(id, ct);
        if (!respuesta.EsCorrecto && respuesta.Codigo == CodigosRespuesta.Validacion)
        {
            TempData["OfrecerDesactivar"] = id;
        }

        return Resultado(respuesta);
    }

    private IActionResult Resultado<T>(Respuesta<T> respuesta)
    {
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Index));
        }

        if (respuesta.Codigo == CodigosRespuesta.NoEncontrado)
        {
            return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
        }

        TempData.MostrarError(respuesta.Errores.Count > 0
            ? string.Join(" ", respuesta.Errores.SelectMany(e => e.Value))
            : respuesta.Mensaje);
        return RedirectToAction(nameof(Index));
    }
}
