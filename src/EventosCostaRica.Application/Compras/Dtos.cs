using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.Compras;

/// <summary>Zona en el mapa de asientos.</summary>
public sealed class ZonaMapaDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Primera fila.</summary>
    public int FilaInicial { get; set; }

    /// <summary>Última fila.</summary>
    public int FilaFinal { get; set; }

    /// <summary>Precio vigente.</summary>
    public int Precio { get; set; }

    /// <summary>Color de daisyUI asignado en orden (primary, secondary, accent, info).</summary>
    public string Color { get; set; } = string.Empty;

    /// <summary>Filas en texto ("A–B").</summary>
    public string FilasTexto => FilaInicial == FilaFinal
        ? FilaHelper.ALetra(FilaInicial).ToString()
        : $"{FilaHelper.ALetra(FilaInicial)}–{FilaHelper.ALetra(FilaFinal)}";
}

/// <summary>Mapa de asientos de un evento.</summary>
public sealed class MapaAsientosDto
{
    /// <summary>Evento.</summary>
    public int EventoId { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Fecha de inicio.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Lugar.</summary>
    public string Lugar { get; set; } = string.Empty;

    /// <summary>Filas.</summary>
    public int Filas { get; set; }

    /// <summary>Asientos por fila.</summary>
    public int AsientosPorFila { get; set; }

    /// <summary>Zonas ordenadas por fila.</summary>
    public List<ZonaMapaDto> Zonas { get; set; } = [];

    /// <summary>Asientos vendidos ("A-1").</summary>
    public IReadOnlyList<string> Vendidos { get; set; } = [];

    /// <summary>Se pueden comprar boletos.</summary>
    public bool AdmiteVentas { get; set; }

    /// <summary>Motivo por el que no se vende.</summary>
    public string? Mensaje { get; set; }

    /// <summary>Zona de una fila.</summary>
    /// <param name="fila">Fila.</param>
    /// <returns>La zona o null.</returns>
    public ZonaMapaDto? ZonaDeFila(int fila) => Zonas.FirstOrDefault(z => fila >= z.FilaInicial && fila <= z.FilaFinal);
}

/// <summary>Disponibilidad para el refresco periódico del mapa.</summary>
/// <param name="AdmiteVentas">Se pueden comprar boletos.</param>
/// <param name="Mensaje">Motivo por el que no se vende.</param>
/// <param name="Vendidos">Asientos vendidos.</param>
public sealed record DisponibilidadDto(bool AdmiteVentas, string? Mensaje, IReadOnlyList<string> Vendidos);

/// <summary>Asientos elegidos en el mapa.</summary>
public sealed class SeleccionAsientosDto
{
    /// <summary>Evento.</summary>
    public int EventoId { get; set; }

    /// <summary>Asientos ("A-1").</summary>
    public List<string> Asientos { get; set; } = [];
}

/// <summary>Línea del resumen.</summary>
/// <param name="Asiento">Asiento ("A-1").</param>
/// <param name="ZonaId">Zona.</param>
/// <param name="Zona">Nombre de la zona.</param>
/// <param name="Precio">Precio vigente.</param>
public sealed record LineaResumenDto(string Asiento, int ZonaId, string Zona, int Precio);

/// <summary>Resumen previo a confirmar.</summary>
public sealed class ResumenCompraDto
{
    /// <summary>Evento.</summary>
    public int EventoId { get; set; }

    /// <summary>Nombre del evento.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Fecha del evento.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Lugar.</summary>
    public string Lugar { get; set; } = string.Empty;

    /// <summary>Líneas ordenadas por fila y número.</summary>
    public IReadOnlyList<LineaResumenDto> Lineas { get; set; } = [];

    /// <summary>Cantidad de boletos.</summary>
    public int Cantidad => Lineas.Count;

    /// <summary>Total.</summary>
    public int Total => Lineas.Sum(l => l.Precio);

    /// <summary>Precio mostrado por zona (se compara al confirmar).</summary>
    public IReadOnlyDictionary<int, int> PreciosZona { get; set; } = new Dictionary<int, int>();

    /// <summary>Token de idempotencia de esta confirmación.</summary>
    public Guid TokenCompra { get; set; }

    /// <summary>Asientos ya vendidos al preparar el resumen (respuesta 409).</summary>
    public ConflictoCompraDto? Conflicto { get; set; }
}

/// <summary>Datos enviados al confirmar.</summary>
public sealed class ConfirmarCompraDto
{
    /// <summary>Evento.</summary>
    public int EventoId { get; set; }

    /// <summary>Asientos ("A-1").</summary>
    public List<string> Asientos { get; set; } = [];

    /// <summary>Precio por zona que vio el usuario en el resumen.</summary>
    public Dictionary<int, int> PreciosZonaMostrados { get; set; } = [];

    /// <summary>Token del resumen.</summary>
    public Guid TokenCompra { get; set; }
}

/// <summary>Tipo de conflicto al confirmar.</summary>
public enum TipoConflictoCompra
{
    /// <summary>Alguien compró antes alguno de los asientos.</summary>
    AsientosNoDisponibles = 1,

    /// <summary>Cambió el precio de alguna zona desde el resumen.</summary>
    PreciosCambiados = 2,
}

/// <summary>Detalle de un conflicto (respuesta 409).</summary>
public sealed class ConflictoCompraDto
{
    /// <summary>Tipo.</summary>
    public TipoConflictoCompra Tipo { get; set; }

    /// <summary>Asientos que ya se vendieron.</summary>
    public IReadOnlyList<string> AsientosNoDisponibles { get; set; } = [];

    /// <summary>Asientos de la selección que siguen disponibles.</summary>
    public IReadOnlyList<string> SeleccionRestante { get; set; } = [];

    /// <summary>Resumen recalculado (cuando cambió un precio).</summary>
    public ResumenCompraDto? ResumenActualizado { get; set; }
}

/// <summary>Resultado de confirmar: el código si se compró, o el conflicto (respuesta 409).</summary>
/// <param name="Codigo">Código "ECR-…" (vacío si hubo conflicto).</param>
/// <param name="Conflicto">Detalle del conflicto, si lo hubo.</param>
public sealed record CompraConfirmadaDto(string Codigo, ConflictoCompraDto? Conflicto = null);

/// <summary>Boleto en el comprobante.</summary>
public sealed class BoletoComprobanteDto
{
    /// <summary>Fila.</summary>
    public int Fila { get; set; }

    /// <summary>Número.</summary>
    public int Numero { get; set; }

    /// <summary>Zona.</summary>
    public string Zona { get; set; } = string.Empty;

    /// <summary>Precio pagado.</summary>
    public int PrecioPagado { get; set; }

    /// <summary>Asiento ("B-4").</summary>
    public string Asiento => new Domain.Compras.PosicionAsiento(Fila, Numero).ToString();
}

/// <summary>Comprobante de una compra.</summary>
public sealed class ComprobanteDto
{
    /// <summary>Código.</summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Fecha de compra.</summary>
    public DateTime FechaCompra { get; set; }

    /// <summary>Evento.</summary>
    public int EventoId { get; set; }

    /// <summary>Nombre del evento.</summary>
    public string Evento { get; set; } = string.Empty;

    /// <summary>Fecha del evento.</summary>
    public DateTime FechaEvento { get; set; }

    /// <summary>Lugar.</summary>
    public string Lugar { get; set; } = string.Empty;

    /// <summary>El evento fue cancelado (estado derivado de los boletos).</summary>
    public bool EventoCancelado { get; set; }

    /// <summary>Boletos ordenados por asiento.</summary>
    public List<BoletoComprobanteDto> Boletos { get; set; } = [];

    /// <summary>Total.</summary>
    public int Total { get; set; }
}
