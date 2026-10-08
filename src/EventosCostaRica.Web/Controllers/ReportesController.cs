using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Application.Reportes;
using EventosCostaRica.Web.Infraestructura;
using EventosCostaRica.Web.Models.Reportes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Reportes administrativos y descargas CSV (spec 007).</summary>
[Authorize(Policy = Politicas.SoloAdministrador)]
[Route("reportes")]
public sealed class ReportesController : ControladorBase
{
    private readonly IServicioReportes _reportes;
    private readonly IServicioCategorias _categorias;

    /// <summary>Crea el controlador.</summary>
    /// <param name="reportes">Servicio de reportes.</param>
    /// <param name="categorias">Servicio de categorías (selector del filtro).</param>
    public ReportesController(IServicioReportes reportes, IServicioCategorias categorias)
    {
        _reportes = reportes;
        _categorias = categorias;
    }

    /// <summary>Ocupación por evento y zona.</summary>
    /// <param name="filtro">Estado y categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista del reporte.</returns>
    [HttpGet("ocupacion")]
    public async Task<IActionResult> Ocupacion([FromQuery] FiltroOcupacionDto filtro, CancellationToken ct)
    {
        var respuesta = await _reportes.ObtenerOcupacionAsync(filtro, ct);
        var categorias = await _categorias.ListarAsync(ct);
        MostrarError(respuesta);
        return View(new OcupacionViewModel(respuesta.Dato!, categorias.Dato ?? []));
    }

    /// <summary>CSV de ocupación.</summary>
    /// <param name="filtro">Estado y categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Archivo CSV.</returns>
    [HttpGet("ocupacion/csv")]
    public async Task<IActionResult> OcupacionCsv([FromQuery] FiltroOcupacionDto filtro, CancellationToken ct) =>
        Descargar(await _reportes.ExportarOcupacionCsvAsync(filtro, ct), nameof(Ocupacion));

    /// <summary>Ingresos por evento y zona en un rango de fechas de compra.</summary>
    /// <param name="filtro">Rango inclusivo.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista del reporte.</returns>
    [HttpGet("ingresos")]
    public async Task<IActionResult> Ingresos([FromQuery] FiltroRangoFechasDto filtro, CancellationToken ct)
    {
        var respuesta = await _reportes.ObtenerIngresosAsync(filtro, ct);
        MostrarError(respuesta);
        return View(respuesta.Dato);
    }

    /// <summary>CSV de ingresos.</summary>
    /// <param name="filtro">Rango.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Archivo CSV.</returns>
    [HttpGet("ingresos/csv")]
    public async Task<IActionResult> IngresosCsv([FromQuery] FiltroRangoFechasDto filtro, CancellationToken ct) =>
        Descargar(await _reportes.ExportarIngresosCsvAsync(filtro, ct), nameof(Ingresos));

    /// <summary>Ventas por categoría en un rango de fechas de compra.</summary>
    /// <param name="filtro">Rango inclusivo.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista del reporte.</returns>
    [HttpGet("ventas-por-categoria")]
    public async Task<IActionResult> VentasPorCategoria([FromQuery] FiltroRangoFechasDto filtro, CancellationToken ct)
    {
        var respuesta = await _reportes.ObtenerVentasPorCategoriaAsync(filtro, ct);
        MostrarError(respuesta);
        return View(respuesta.Dato);
    }

    /// <summary>CSV de ventas por categoría.</summary>
    /// <param name="filtro">Rango.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Archivo CSV.</returns>
    [HttpGet("ventas-por-categoria/csv")]
    public async Task<IActionResult> VentasPorCategoriaCsv([FromQuery] FiltroRangoFechasDto filtro, CancellationToken ct) =>
        Descargar(await _reportes.ExportarVentasPorCategoriaCsvAsync(filtro, ct), nameof(VentasPorCategoria));

    private void MostrarError<T>(Respuesta<T> respuesta)
    {
        if (!respuesta.EsCorrecto)
        {
            ViewData["Error"] = respuesta.Mensaje;
        }
    }

    private IActionResult Descargar(Respuesta<ArchivoGeneradoDto> respuesta, string accionReporte)
    {
        if (respuesta.Dato is { } archivo)
        {
            return File(archivo.Contenido, archivo.TipoContenido, archivo.NombreArchivo);
        }

        TempData.MostrarError(respuesta.Mensaje);
        return RedirectToAction(accionReporte, Request.Query.ToDictionary(q => q.Key, q => (object?)q.Value.ToString()));
    }
}
