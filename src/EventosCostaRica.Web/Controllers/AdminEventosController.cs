using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Web.Infraestructura;
using EventosCostaRica.Web.Models.Eventos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Administración de eventos (spec 003).</summary>
[Route("admin/eventos")]
[Authorize(Policy = Politicas.SoloAdministrador)]
public sealed class AdminEventosController : ControladorBase
{
    private const long LimiteSolicitud = 3_145_728;

    private readonly IServicioAdministracionEventos _servicio;
    private readonly IServicioCategorias _categorias;
    private readonly RelojCostaRica _reloj;

    /// <summary>Crea el controlador.</summary>
    /// <param name="servicio">Servicio de eventos.</param>
    /// <param name="categorias">Servicio de categorías.</param>
    /// <param name="reloj">Hora de Costa Rica.</param>
    public AdminEventosController(IServicioAdministracionEventos servicio, IServicioCategorias categorias, RelojCostaRica reloj)
    {
        _servicio = servicio;
        _categorias = categorias;
        _reloj = reloj;
    }

    /// <summary>Listado con filtros.</summary>
    /// <param name="filtro">Filtro de la URL.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] FiltroEventosAdminDto filtro, CancellationToken ct)
    {
        var respuesta = await _servicio.ListarAsync(filtro, ct);
        if (!respuesta.EsCorrecto)
        {
            TempData.MostrarError(respuesta.Mensaje);
            filtro = new FiltroEventosAdminDto();
            respuesta = await _servicio.ListarAsync(filtro, ct);
        }

        var categorias = await _categorias.ListarAsync(ct);
        return View(new ListadoEventosAdminViewModel
        {
            Filtro = filtro,
            Categorias = categorias.Dato ?? [],
            Resultado = respuesta.Dato!,
        });
    }

    /// <summary>Detalle administrativo.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista o 404.</returns>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var respuesta = await _servicio.ObtenerDetalleAsync(id, ct);
        return respuesta.EsCorrecto && respuesta.Dato is not null
            ? View(respuesta.Dato)
            : ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
    }

    /// <summary>Formulario de creación (10×10, zona General A–J).</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista.</returns>
    [HttpGet("crear")]
    public async Task<IActionResult> Crear(CancellationToken ct)
    {
        var manana = _reloj.AhoraCostaRica().Date.AddDays(1).AddHours(20);
        var formulario = new EventoFormularioDto
        {
            FechaInicio = manana,
            Filas = 10,
            AsientosPorFila = 10,
            Zonas = [new ZonaFormularioDto { Nombre = "General", FilaInicial = 1, FilaFinal = 10, Precio = 10_000 }],
        };
        return View("Formulario", await ModeloAsync(null, formulario, ct));
    }

    /// <summary>Crea el evento en borrador.</summary>
    /// <param name="formulario">Datos.</param>
    /// <param name="banner">Banner opcional.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección al detalle o la vista con errores.</returns>
    [HttpPost("crear")]
    [RequestSizeLimit(LimiteSolicitud)]
    public async Task<IActionResult> Crear([Bind(Prefix = "Formulario")] EventoFormularioDto formulario, IFormFile? banner, CancellationToken ct)
    {
        var respuesta = await _servicio.CrearAsync(formulario, AArchivo(banner), ct);
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Detalle), new { id = respuesta.Dato });
        }

        AgregarErrores(respuesta, "Formulario");
        return View("Formulario", await ModeloAsync(null, formulario, ct));
    }

    /// <summary>Formulario de edición.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista o 404.</returns>
    [HttpGet("{id:int}/editar")]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var respuesta = await _servicio.ObtenerParaEdicionAsync(id, ct);
        if (!respuesta.EsCorrecto || respuesta.Dato is null)
        {
            return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
        }

        var edicion = respuesta.Dato;
        return View("Formulario", new EventoFormularioViewModel
        {
            Id = id,
            Formulario = edicion.Formulario,
            RutaBanner = edicion.RutaBanner,
            TieneVentas = edicion.TieneVentas,
            SoloLectura = edicion.SoloLectura,
            Categorias = edicion.CategoriasDisponibles,
        });
    }

    /// <summary>Guarda la edición.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="formulario">Datos.</param>
    /// <param name="banner">Banner nuevo opcional.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección o la vista con errores.</returns>
    [HttpPost("{id:int}/editar")]
    [RequestSizeLimit(LimiteSolicitud)]
    public async Task<IActionResult> Editar(int id, [Bind(Prefix = "Formulario")] EventoFormularioDto formulario, IFormFile? banner, CancellationToken ct)
    {
        var respuesta = await _servicio.EditarAsync(id, formulario, AArchivo(banner), ct);
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Detalle), new { id });
        }

        if (respuesta.Codigo == CodigosRespuesta.NoEncontrado)
        {
            return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
        }

        AgregarErrores(respuesta, "Formulario");
        var edicion = await _servicio.ObtenerParaEdicionAsync(id, ct);
        var modelo = await ModeloAsync(id, formulario, ct);
        modelo.RutaBanner = edicion.Dato?.RutaBanner;
        modelo.TieneVentas = edicion.Dato?.TieneVentas ?? false;
        modelo.SoloLectura = edicion.Dato?.SoloLectura ?? false;
        return View("Formulario", modelo);
    }

    /// <summary>Publica un borrador.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección al detalle.</returns>
    [HttpPost("{id:int}/publicar")]
    public async Task<IActionResult> Publicar(int id, CancellationToken ct) =>
        ResultadoAccion(await _servicio.PublicarAsync(id, ct), id);

    /// <summary>Regresa a borrador.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección al detalle.</returns>
    [HttpPost("{id:int}/despublicar")]
    public async Task<IActionResult> Despublicar(int id, CancellationToken ct) =>
        ResultadoAccion(await _servicio.DespublicarAsync(id, ct), id);

    /// <summary>Confirmación de eliminación con el impacto.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista o 404.</returns>
    [HttpGet("{id:int}/eliminar")]
    public async Task<IActionResult> ConfirmarEliminacion(int id, CancellationToken ct)
    {
        var respuesta = await _servicio.ObtenerImpactoEliminacionAsync(id, ct);
        return respuesta.EsCorrecto && respuesta.Dato is not null
            ? View(respuesta.Dato)
            : ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
    }

    /// <summary>Elimina un borrador o cancela un evento publicado.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección.</returns>
    [HttpPost("{id:int}/eliminar")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var respuesta = await _servicio.EliminarAsync(id, ct);
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Index));
        }

        return ResultadoError(respuesta, () => RedirectToAction(nameof(Detalle), new { id }));
    }

    /// <summary>Restaura un borrador eliminado.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección.</returns>
    [HttpPost("{id:int}/restaurar")]
    public async Task<IActionResult> Restaurar(int id, CancellationToken ct)
    {
        var respuesta = await _servicio.RestaurarAsync(id, ct);
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Detalle), new { id });
        }

        return ResultadoError(respuesta, () => RedirectToAction(nameof(Index), new { estado = "Eliminado" }));
    }

    private IActionResult ResultadoAccion(Respuesta<bool> respuesta, int id)
    {
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Detalle), new { id });
        }

        return ResultadoError(respuesta, () => RedirectToAction(nameof(Detalle), new { id }));
    }

    private async Task<EventoFormularioViewModel> ModeloAsync(int? id, EventoFormularioDto formulario, CancellationToken ct)
    {
        var categorias = await _categorias.ListarParaEventoAsync(formulario.CategoriaId == 0 ? null : formulario.CategoriaId, ct);
        return new EventoFormularioViewModel { Id = id, Formulario = formulario, Categorias = categorias.Dato ?? [] };
    }

    private static ArchivoDto? AArchivo(IFormFile? archivo) =>
        archivo is null || archivo.Length == 0
            ? null
            : new ArchivoDto(archivo.OpenReadStream(), archivo.FileName, archivo.ContentType, archivo.Length);
}
