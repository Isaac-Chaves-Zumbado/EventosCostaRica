using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.Reportes;

/// <summary>Estados que filtra el reporte de ocupación (research R4).</summary>
public enum EstadoOcupacion
{
    /// <summary>Publicados o agotados con fecha futura.</summary>
    Proximos = 1,

    /// <summary>Publicados cuya hora de inicio ya llegó.</summary>
    Finalizados = 2,

    /// <summary>Cancelados.</summary>
    Cancelados = 3,

    /// <summary>Los tres anteriores (nunca borradores ni eliminados).</summary>
    Todos = 4,
}

/// <summary>Filtro del reporte de ocupación.</summary>
public sealed class FiltroOcupacionDto
{
    /// <summary>Estado.</summary>
    public EstadoOcupacion Estado { get; set; } = EstadoOcupacion.Proximos;

    /// <summary>Categoría.</summary>
    public int? CategoriaId { get; set; }
}

/// <summary>Rango inclusivo de fechas de compra (hora de Costa Rica).</summary>
public sealed class FiltroRangoFechasDto
{
    /// <summary>Primer día incluido (por defecto hace 29 días).</summary>
    public DateOnly? Desde { get; set; }

    /// <summary>Último día incluido (por defecto hoy).</summary>
    public DateOnly? Hasta { get; set; }
}

/// <summary>Fila plana de la agregación de ocupación: una por zona.</summary>
public sealed class OcupacionFilaDto
{
    /// <summary>Evento.</summary>
    public int EventoId { get; set; }

    /// <summary>Nombre del evento.</summary>
    public string Evento { get; set; } = string.Empty;

    /// <summary>Fecha del evento.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Estado administrado.</summary>
    public EstadoAdministradoEvento EstadoAdministrado { get; set; }

    /// <summary>Zona.</summary>
    public string Zona { get; set; } = string.Empty;

    /// <summary>Asientos de la zona.</summary>
    public int Capacidad { get; set; }

    /// <summary>Boletos de la zona.</summary>
    public int Boletos { get; set; }
}

/// <summary>Fila plana de ventas agrupadas por evento y zona en un rango.</summary>
public sealed class VentasEventoZonaFilaDto
{
    /// <summary>Evento.</summary>
    public int EventoId { get; set; }

    /// <summary>Nombre del evento.</summary>
    public string Evento { get; set; } = string.Empty;

    /// <summary>Fecha del evento.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>El evento está cancelado.</summary>
    public bool Cancelado { get; set; }

    /// <summary>Zona.</summary>
    public string Zona { get; set; } = string.Empty;

    /// <summary>Primera fila de la zona (orden).</summary>
    public int FilaInicial { get; set; }

    /// <summary>Boletos vendidos.</summary>
    public int Boletos { get; set; }

    /// <summary>Σ precio pagado.</summary>
    public long Ingresos { get; set; }
}

/// <summary>Fila plana de ventas agrupadas por categoría y estado de cancelación.</summary>
public sealed class VentasCategoriaFilaDto
{
    /// <summary>Categoría.</summary>
    public int CategoriaId { get; set; }

    /// <summary>Nombre.</summary>
    public string Categoria { get; set; } = string.Empty;

    /// <summary>Categoría activa.</summary>
    public bool Activa { get; set; }

    /// <summary>Ventas de eventos cancelados.</summary>
    public bool Cancelado { get; set; }

    /// <summary>Eventos distintos con ventas.</summary>
    public int EventosConVentas { get; set; }

    /// <summary>Boletos.</summary>
    public int Boletos { get; set; }

    /// <summary>Σ precio pagado.</summary>
    public long Ingresos { get; set; }
}

/// <summary>Ocupación de una zona.</summary>
/// <param name="Zona">Zona.</param>
/// <param name="Capacidad">Asientos.</param>
/// <param name="Vendidos">Vendidos vigentes.</param>
/// <param name="Disponibles">Disponibles.</param>
/// <param name="PorcentajeOcupacion">Ocupación (0–100, 1 decimal).</param>
public sealed record OcupacionZonaDto(string Zona, int Capacidad, int Vendidos, int Disponibles, decimal PorcentajeOcupacion);

/// <summary>Ocupación de un evento.</summary>
/// <param name="EventoId">Evento.</param>
/// <param name="Nombre">Nombre.</param>
/// <param name="FechaInicio">Fecha.</param>
/// <param name="Estado">Estado efectivo.</param>
/// <param name="Capacidad">Asientos.</param>
/// <param name="Vendidos">Vendidos vigentes (0 si está cancelado).</param>
/// <param name="Disponibles">Disponibles.</param>
/// <param name="PorcentajeOcupacion">Ocupación.</param>
/// <param name="BoletosCancelados">Boletos de un evento cancelado.</param>
/// <param name="Zonas">Detalle por zona.</param>
public sealed record OcupacionEventoDto(
    int EventoId,
    string Nombre,
    DateTime FechaInicio,
    EstadoEvento Estado,
    int Capacidad,
    int Vendidos,
    int Disponibles,
    decimal PorcentajeOcupacion,
    int BoletosCancelados,
    IReadOnlyList<OcupacionZonaDto> Zonas);

/// <summary>Reporte de ocupación.</summary>
/// <param name="Filtro">Filtro aplicado.</param>
/// <param name="Eventos">Eventos por fecha ascendente.</param>
public sealed record ReporteOcupacionDto(FiltroOcupacionDto Filtro, IReadOnlyList<OcupacionEventoDto> Eventos);

/// <summary>Ingresos de una zona.</summary>
/// <param name="Zona">Zona.</param>
/// <param name="Boletos">Boletos.</param>
/// <param name="Ingresos">Ingresos.</param>
public sealed record IngresosZonaDto(string Zona, int Boletos, long Ingresos);

/// <summary>Ingresos de un evento.</summary>
/// <param name="EventoId">Evento.</param>
/// <param name="Nombre">Nombre.</param>
/// <param name="FechaInicio">Fecha.</param>
/// <param name="Boletos">Boletos.</param>
/// <param name="Ingresos">Ingresos.</param>
/// <param name="Zonas">Detalle por zona.</param>
public sealed record IngresosEventoDto(int EventoId, string Nombre, DateTime FechaInicio, int Boletos, long Ingresos, IReadOnlyList<IngresosZonaDto> Zonas);

/// <summary>Reporte de ingresos por rango de fechas de compra.</summary>
/// <param name="Filtro">Rango aplicado.</param>
/// <param name="Eventos">Eventos vigentes.</param>
/// <param name="TotalBoletos">Boletos vigentes.</param>
/// <param name="TotalIngresos">Ingresos vigentes.</param>
/// <param name="Cancelados">Eventos cancelados (aparte).</param>
/// <param name="TotalBoletosCancelados">Boletos de cancelados.</param>
/// <param name="TotalCancelados">Ingresos de cancelados.</param>
/// <param name="Aviso">Aviso de rango largo.</param>
public sealed record ReporteIngresosDto(
    FiltroRangoFechasDto Filtro,
    IReadOnlyList<IngresosEventoDto> Eventos,
    int TotalBoletos,
    long TotalIngresos,
    IReadOnlyList<IngresosEventoDto> Cancelados,
    int TotalBoletosCancelados,
    long TotalCancelados,
    string? Aviso);

/// <summary>Ventas vigentes de una categoría.</summary>
/// <param name="CategoriaId">Categoría.</param>
/// <param name="Nombre">Nombre.</param>
/// <param name="Activa">Activa (las inactivas se marcan).</param>
/// <param name="EventosConVentas">Eventos con ventas.</param>
/// <param name="Boletos">Boletos.</param>
/// <param name="Ingresos">Ingresos.</param>
/// <param name="PorcentajeDelTotal">Porcentaje del total vigente.</param>
public sealed record VentasCategoriaDto(int CategoriaId, string Nombre, bool Activa, int EventosConVentas, int Boletos, long Ingresos, decimal PorcentajeDelTotal);

/// <summary>Fila "Eventos cancelados" del reporte por categoría.</summary>
/// <param name="EventosConVentas">Eventos cancelados con ventas.</param>
/// <param name="Boletos">Boletos.</param>
/// <param name="Ingresos">Ingresos.</param>
public sealed record VentasCanceladasDto(int EventosConVentas, int Boletos, long Ingresos);

/// <summary>Reporte de ventas por categoría.</summary>
/// <param name="Filtro">Rango aplicado.</param>
/// <param name="Categorias">Categorías por ingresos descendente.</param>
/// <param name="FilaCancelados">Ventas de eventos cancelados (fuera de los porcentajes).</param>
/// <param name="TotalBoletos">Boletos vigentes.</param>
/// <param name="TotalIngresos">Ingresos vigentes (= total del reporte de ingresos).</param>
/// <param name="Aviso">Aviso de rango largo.</param>
public sealed record ReporteCategoriasDto(
    FiltroRangoFechasDto Filtro,
    IReadOnlyList<VentasCategoriaDto> Categorias,
    VentasCanceladasDto FilaCancelados,
    int TotalBoletos,
    long TotalIngresos,
    string? Aviso);

/// <summary>Archivo generado para descargar.</summary>
/// <param name="NombreArchivo">Nombre.</param>
/// <param name="TipoContenido">Tipo MIME.</param>
/// <param name="Contenido">Bytes.</param>
public sealed record ArchivoGeneradoDto(string NombreArchivo, string TipoContenido, byte[] Contenido);
