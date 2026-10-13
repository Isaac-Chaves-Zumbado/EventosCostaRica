using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Compras;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Web.Infraestructura;
using EventosCostaRica.Web.Models.Compras;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Compra de boletos con selección de asientos (spec 005).</summary>
[Authorize(Policy = Politicas.UsuarioAutenticado)]
[Route("compras")]
public sealed class ComprasController : ControladorBase
{
    /// <summary>Clave de TempData que marca un comprobante recién creado.</summary>
    public const string ClaveCompraNueva = "CompraNueva";

    private readonly IServicioCompras _compras;
    private readonly IServicioCuenta _cuenta;

    /// <summary>Crea el controlador.</summary>
    /// <param name="compras">Servicio de compras.</param>
    /// <param name="cuenta">Servicio de cuenta (cierre de sesión de usuarios desactivados).</param>
    public ComprasController(IServicioCompras compras, IServicioCuenta cuenta)
    {
        _compras = compras;
        _cuenta = cuenta;
    }

    /// <summary>Mapa de asientos.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="seleccion">Asientos a preseleccionar ("A-1,A-2").</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Mapa o aviso de venta no disponible.</returns>
    [HttpGet("eventos/{id:int}")]
    public async Task<IActionResult> Mapa(int id, string? seleccion, CancellationToken ct)
    {
        var respuesta = await _compras.ObtenerMapaAsync(id, ct);
        if (respuesta.Dato is not { } mapa)
        {
            return NoDisponible(respuesta.Mensaje, null);
        }

        if (!mapa.AdmiteVentas)
        {
            return NoDisponible(mapa.Mensaje!, id);
        }

        var vendidos = mapa.Vendidos.ToHashSet(StringComparer.Ordinal);
        var previa = (seleccion ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(PosicionAsiento.Parsear)
            .Where(p => p.EsCorrecto && p.Valor.Fila <= mapa.Filas && p.Valor.Numero <= mapa.AsientosPorFila)
            .Select(p => p.Valor.ToString())
            .Where(a => !vendidos.Contains(a))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return View(new MapaViewModel(mapa, previa));
    }

    /// <summary>Asientos vendidos y estado de venta (refresco cada 15 s).</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>JSON <see cref="DisponibilidadDto"/>; 404 si el evento no existe.</returns>
    [HttpGet("eventos/{id:int}/disponibilidad")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Disponibilidad(int id, CancellationToken ct)
    {
        var respuesta = await _compras.ObtenerDisponibilidadAsync(id, ct);
        return respuesta.EsCorrecto
            ? Json(respuesta.Dato)
            : NotFound(new { mensaje = respuesta.Mensaje });
    }

    /// <summary>Resumen de la selección.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="asientos">Asientos elegidos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista de resumen, o vuelta al mapa con el aviso.</returns>
    [HttpPost("eventos/{id:int}/resumen")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resumen(int id, List<string> asientos, CancellationToken ct)
    {
        var respuesta = await _compras.PrepararResumenAsync(new SeleccionAsientosDto { EventoId = id, Asientos = asientos }, ct);
        return respuesta.Codigo switch
        {
            CodigosRespuesta.Exito => View(respuesta.Dato),
            CodigosRespuesta.NoEncontrado => NoDisponible(respuesta.Mensaje, null),
            CodigosRespuesta.Conflicto => VolverAlMapa(id, respuesta.Mensaje, respuesta.Dato?.Conflicto?.SeleccionRestante ?? asientos),
            _ => VolverAlMapa(id, respuesta.Mensaje, asientos),
        };
    }

    /// <summary>Confirma la compra (PRG: redirige al comprobante).</summary>
    /// <param name="id">Evento.</param>
    /// <param name="asientos">Asientos.</param>
    /// <param name="preciosZona">Precio por zona mostrado en el resumen.</param>
    /// <param name="tokenCompra">Token del resumen.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Comprobante, resumen actualizado o vuelta al mapa.</returns>
    [HttpPost("eventos/{id:int}/confirmar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmar(int id, List<string> asientos, Dictionary<int, int> preciosZona, Guid tokenCompra, CancellationToken ct)
    {
        var dto = new ConfirmarCompraDto { EventoId = id, Asientos = asientos, PreciosZonaMostrados = preciosZona, TokenCompra = tokenCompra };
        var respuesta = await _compras.ConfirmarCompraAsync(UsuarioActualId, dto, ct);
        switch (respuesta.Codigo)
        {
            case CodigosRespuesta.Exito:
                TempData[ClaveCompraNueva] = true;
                return RedirectToAction(nameof(Comprobante), new { codigo = respuesta.Dato!.Codigo });
            case CodigosRespuesta.NoEncontrado:
                return NoDisponible(respuesta.Mensaje, null);
            case CodigosRespuesta.Prohibido:
                await _cuenta.CerrarSesionAsync(ct);
                return Redirect("/cuenta/iniciar-sesion?motivo=desactivada");
            case CodigosRespuesta.Conflicto when respuesta.Dato?.Conflicto is { Tipo: TipoConflictoCompra.PreciosCambiados, ResumenActualizado: { } resumen }:
                ViewData["Alerta"] = respuesta.Mensaje;
                return View(nameof(Resumen), resumen);
            case CodigosRespuesta.Conflicto when respuesta.Dato?.Conflicto is { } conflicto:
                return VolverAlMapa(id, respuesta.Mensaje, conflicto.SeleccionRestante);
            default:
                return VolverAlMapa(id, respuesta.Mensaje, asientos);
        }
    }

    /// <summary>Comprobante de una compra propia.</summary>
    /// <param name="codigo">Código "ECR-…".</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Comprobante o 404 "Compra no encontrada".</returns>
    [HttpGet("{codigo}")]
    public async Task<IActionResult> Comprobante(string codigo, CancellationToken ct)
    {
        var respuesta = await _compras.ObtenerComprobanteAsync(UsuarioActualId, codigo, ct);
        if (!respuesta.EsCorrecto)
        {
            return ResultadoError(respuesta, () => RedirectToAction("Index", "Cartelera"));
        }

        ViewData[ClaveCompraNueva] = TempData[ClaveCompraNueva] is true;
        return View(respuesta.Dato);
    }

    private ViewResult NoDisponible(string mensaje, int? eventoId)
    {
        if (eventoId is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
        }

        return View(nameof(NoDisponible), new AvisoCompraViewModel(mensaje, eventoId));
    }

    private RedirectToActionResult VolverAlMapa(int id, string mensaje, IEnumerable<string> seleccion)
    {
        TempData.MostrarError(mensaje);
        return RedirectToAction(nameof(Mapa), new { id, seleccion = string.Join(',', seleccion) });
    }
}
