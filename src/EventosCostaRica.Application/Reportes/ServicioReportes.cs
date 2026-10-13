using System.Globalization;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Eventos;
using FluentValidation;

namespace EventosCostaRica.Application.Reportes;

/// <summary>Reportes administrativos y su exportación a CSV (spec 007).</summary>
public interface IServicioReportes
{
    /// <summary>Ocupación por evento y zona.</summary>
    /// <param name="filtro">Estado y categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 filtro inválido (con el reporte por defecto).</returns>
    Task<Respuesta<ReporteOcupacionDto>> ObtenerOcupacionAsync(FiltroOcupacionDto filtro, CancellationToken ct);

    /// <summary>Boletos e ingresos por evento y zona en un rango de fechas de compra.</summary>
    /// <param name="filtro">Rango inclusivo.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 si la fecha inicial es posterior a la final.</returns>
    Task<Respuesta<ReporteIngresosDto>> ObtenerIngresosAsync(FiltroRangoFechasDto filtro, CancellationToken ct);

    /// <summary>Ventas por categoría en un rango de fechas de compra.</summary>
    /// <param name="filtro">Rango inclusivo.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 si la fecha inicial es posterior a la final.</returns>
    Task<Respuesta<ReporteCategoriasDto>> ObtenerVentasPorCategoriaAsync(FiltroRangoFechasDto filtro, CancellationToken ct);

    /// <summary>CSV del reporte de ocupación con las mismas filas que la pantalla.</summary>
    /// <param name="filtro">Filtro.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con el archivo; 400.</returns>
    Task<Respuesta<ArchivoGeneradoDto>> ExportarOcupacionCsvAsync(FiltroOcupacionDto filtro, CancellationToken ct);

    /// <summary>CSV del reporte de ingresos.</summary>
    /// <param name="filtro">Rango.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con el archivo; 400.</returns>
    Task<Respuesta<ArchivoGeneradoDto>> ExportarIngresosCsvAsync(FiltroRangoFechasDto filtro, CancellationToken ct);

    /// <summary>CSV del reporte de ventas por categoría.</summary>
    /// <param name="filtro">Rango.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con el archivo; 400.</returns>
    Task<Respuesta<ArchivoGeneradoDto>> ExportarVentasPorCategoriaCsvAsync(FiltroRangoFechasDto filtro, CancellationToken ct);
}

/// <summary>Implementación de <see cref="IServicioReportes"/> (research R1–R6).</summary>
public sealed class ServicioReportes : IServicioReportes
{
    /// <summary>Texto de la fila de cancelados en ventas por categoría.</summary>
    public const string FilaEventosCancelados = "Eventos cancelados";

    private readonly IRepositorioReportes _repositorio;
    private readonly RelojCostaRica _reloj;
    private readonly IValidator<FiltroOcupacionDto> _validadorOcupacion;
    private readonly IValidator<FiltroRangoFechasDto> _validadorRango;

    /// <summary>Crea el servicio.</summary>
    /// <param name="repositorio">Repositorio de agregaciones.</param>
    /// <param name="reloj">Reloj de Costa Rica.</param>
    /// <param name="validadorOcupacion">Validador del filtro de ocupación.</param>
    /// <param name="validadorRango">Validador del rango de fechas.</param>
    public ServicioReportes(
        IRepositorioReportes repositorio,
        RelojCostaRica reloj,
        IValidator<FiltroOcupacionDto> validadorOcupacion,
        IValidator<FiltroRangoFechasDto> validadorRango)
    {
        _repositorio = repositorio;
        _reloj = reloj;
        _validadorOcupacion = validadorOcupacion;
        _validadorRango = validadorRango;
    }

    /// <inheritdoc />
    public async Task<Respuesta<ReporteOcupacionDto>> ObtenerOcupacionAsync(FiltroOcupacionDto filtro, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        var validacion = await _validadorOcupacion.ValidateAsync(filtro, ct);
        var aplicado = validacion.IsValid ? filtro : new FiltroOcupacionDto();
        var ahora = _reloj.AhoraCostaRica();
        var filas = await _repositorio.ConsultarOcupacionAsync(aplicado, ahora, ct);

        var eventos = filas
            .GroupBy(f => f.EventoId)
            .Select(g => ComponerOcupacion(g.ToList(), ahora))
            .OrderBy(e => e.FechaInicio)
            .ThenBy(e => e.EventoId)
            .ToList();
        var reporte = new ReporteOcupacionDto(aplicado, eventos);
        return validacion.IsValid
            ? Respuesta<ReporteOcupacionDto>.Exito(reporte)
            : Respuesta<ReporteOcupacionDto>.Validacion(validacion.Errors[0].ErrorMessage, validacion.AErrores(), reporte);
    }

    /// <inheritdoc />
    public async Task<Respuesta<ReporteIngresosDto>> ObtenerIngresosAsync(FiltroRangoFechasDto filtro, CancellationToken ct)
    {
        var (rango, error) = await ResolverAsync(filtro, ct);
        if (error is not null)
        {
            return Respuesta<ReporteIngresosDto>.Validacion(error, null, new ReporteIngresosDto(filtro, [], 0, 0, [], 0, 0, null));
        }

        var filas = await _repositorio.ConsultarVentasPorEventoZonaAsync(rango.Inicio, rango.FinExclusivo, ct);
        var vigentes = ComponerIngresos(filas.Where(f => !f.Cancelado));
        var cancelados = ComponerIngresos(filas.Where(f => f.Cancelado));
        return Respuesta<ReporteIngresosDto>.Exito(new ReporteIngresosDto(
            rango.ComoFiltro(),
            vigentes,
            vigentes.Sum(e => e.Boletos),
            vigentes.Sum(e => e.Ingresos),
            cancelados,
            cancelados.Sum(e => e.Boletos),
            cancelados.Sum(e => e.Ingresos),
            rango.Aviso));
    }

    /// <inheritdoc />
    public async Task<Respuesta<ReporteCategoriasDto>> ObtenerVentasPorCategoriaAsync(FiltroRangoFechasDto filtro, CancellationToken ct)
    {
        var (rango, error) = await ResolverAsync(filtro, ct);
        if (error is not null)
        {
            return Respuesta<ReporteCategoriasDto>.Validacion(error, null, new ReporteCategoriasDto(filtro, [], new VentasCanceladasDto(0, 0, 0), 0, 0, null));
        }

        var filas = await _repositorio.ConsultarVentasPorCategoriaAsync(rango.Inicio, rango.FinExclusivo, ct);
        var vigentes = filas.Where(f => !f.Cancelado).ToList();
        var totalIngresos = vigentes.Sum(f => f.Ingresos);
        var categorias = vigentes
            .Select(f => new VentasCategoriaDto(f.CategoriaId, f.Categoria, f.Activa, f.EventosConVentas, f.Boletos, f.Ingresos, Porcentajes.Calcular(f.Ingresos, totalIngresos)))
            .OrderByDescending(c => c.Ingresos)
            .ThenBy(c => c.Nombre, StringComparer.CurrentCulture)
            .ToList();
        var canceladas = filas.Where(f => f.Cancelado).ToList();
        var filaCancelados = new VentasCanceladasDto(canceladas.Sum(f => f.EventosConVentas), canceladas.Sum(f => f.Boletos), canceladas.Sum(f => f.Ingresos));
        return Respuesta<ReporteCategoriasDto>.Exito(
            new ReporteCategoriasDto(rango.ComoFiltro(), categorias, filaCancelados, vigentes.Sum(f => f.Boletos), totalIngresos, rango.Aviso));
    }

    /// <inheritdoc />
    public async Task<Respuesta<ArchivoGeneradoDto>> ExportarOcupacionCsvAsync(FiltroOcupacionDto filtro, CancellationToken ct)
    {
        var respuesta = await ObtenerOcupacionAsync(filtro, ct);
        if (!respuesta.EsCorrecto)
        {
            return Respuesta<ArchivoGeneradoDto>.Validacion(respuesta.Mensaje, respuesta.Errores);
        }

        var csv = new EscritorCsv().Encabezados("Nivel", "Evento", "Zona", "Fecha", "Estado", "Capacidad", "Vendidos", "Disponibles", "PorcentajeOcupacion", "BoletosCancelados");
        foreach (var evento in respuesta.Dato!.Eventos)
        {
            var estado = TextoEstado(evento.Estado);
            csv.Fila("Evento", evento.Nombre, null, evento.FechaInicio, estado, evento.Capacidad, evento.Vendidos, evento.Disponibles, evento.PorcentajeOcupacion, evento.BoletosCancelados);
            foreach (var zona in evento.Zonas)
            {
                csv.Fila("Zona", evento.Nombre, zona.Zona, evento.FechaInicio, estado, zona.Capacidad, zona.Vendidos, zona.Disponibles, zona.PorcentajeOcupacion, null);
            }
        }

        return Archivo("ocupacion", csv);
    }

    /// <inheritdoc />
    public async Task<Respuesta<ArchivoGeneradoDto>> ExportarIngresosCsvAsync(FiltroRangoFechasDto filtro, CancellationToken ct)
    {
        var respuesta = await ObtenerIngresosAsync(filtro, ct);
        if (!respuesta.EsCorrecto)
        {
            return Respuesta<ArchivoGeneradoDto>.Validacion(respuesta.Mensaje, respuesta.Errores);
        }

        var reporte = respuesta.Dato!;
        var csv = new EscritorCsv().Encabezados("Nivel", "Evento", "Zona", "FechaEvento", "Boletos", "Ingresos", "Cancelado");
        EscribirIngresos(csv, reporte.Eventos, cancelado: false);
        EscribirIngresos(csv, reporte.Cancelados, cancelado: true);
        csv.Fila("Total", null, null, null, reporte.TotalBoletos, reporte.TotalIngresos, null);
        csv.Fila("TotalCancelados", null, null, null, reporte.TotalBoletosCancelados, reporte.TotalCancelados, null);
        return Archivo("ingresos", csv);
    }

    /// <inheritdoc />
    public async Task<Respuesta<ArchivoGeneradoDto>> ExportarVentasPorCategoriaCsvAsync(FiltroRangoFechasDto filtro, CancellationToken ct)
    {
        var respuesta = await ObtenerVentasPorCategoriaAsync(filtro, ct);
        if (!respuesta.EsCorrecto)
        {
            return Respuesta<ArchivoGeneradoDto>.Validacion(respuesta.Mensaje, respuesta.Errores);
        }

        var reporte = respuesta.Dato!;
        var csv = new EscritorCsv().Encabezados("Categoria", "Activa", "EventosConVentas", "Boletos", "Ingresos", "PorcentajeDelTotal");
        foreach (var categoria in reporte.Categorias)
        {
            csv.Fila(categoria.Nombre, categoria.Activa, categoria.EventosConVentas, categoria.Boletos, categoria.Ingresos, categoria.PorcentajeDelTotal);
        }

        csv.Fila(FilaEventosCancelados, null, reporte.FilaCancelados.EventosConVentas, reporte.FilaCancelados.Boletos, reporte.FilaCancelados.Ingresos, null);
        csv.Fila("Total", null, reporte.Categorias.Sum(c => c.EventosConVentas), reporte.TotalBoletos, reporte.TotalIngresos, reporte.Categorias.Count > 0 ? 100m : 0m);
        return Archivo("ventas-por-categoria", csv);
    }

    /// <summary>Texto del estado efectivo para pantallas y CSV.</summary>
    /// <param name="estado">Estado.</param>
    /// <returns>Texto en español.</returns>
    public static string TextoEstado(EstadoEvento estado) => estado switch
    {
        EstadoEvento.Publicado => "Publicado",
        EstadoEvento.Agotado => "Agotado",
        EstadoEvento.Finalizado => "Finalizado",
        EstadoEvento.Cancelado => "Cancelado",
        EstadoEvento.Borrador => "Borrador",
        _ => "Eliminado",
    };

    /// <summary>Evento → zonas; los cancelados tienen vendidos vigentes 0 y sus boletos aparte (research R3).</summary>
    private static OcupacionEventoDto ComponerOcupacion(List<OcupacionFilaDto> zonas, DateTime ahora)
    {
        var primera = zonas[0];
        var cancelado = primera.EstadoAdministrado == EstadoAdministradoEvento.Cancelado;
        var detalle = zonas
            .Select(z =>
            {
                var vendidos = cancelado ? 0 : z.Boletos;
                return new OcupacionZonaDto(z.Zona, z.Capacidad, vendidos, z.Capacidad - vendidos, Porcentajes.Calcular(vendidos, z.Capacidad));
            })
            .ToList();
        var capacidad = detalle.Sum(z => z.Capacidad);
        var vendidosEvento = detalle.Sum(z => z.Vendidos);
        var boletos = zonas.Sum(z => z.Boletos);
        var estado = CalculadoraEstadoEvento.Calcular(primera.EstadoAdministrado, false, primera.FechaInicio, capacidad, boletos, ahora);
        return new OcupacionEventoDto(
            primera.EventoId,
            primera.Evento,
            primera.FechaInicio,
            estado,
            capacidad,
            vendidosEvento,
            capacidad - vendidosEvento,
            Porcentajes.Calcular(vendidosEvento, capacidad),
            cancelado ? boletos : 0,
            detalle);
    }

    private static List<IngresosEventoDto> ComponerIngresos(IEnumerable<VentasEventoZonaFilaDto> filas) =>
        filas
            .GroupBy(f => f.EventoId)
            .Select(g =>
            {
                var primera = g.First();
                var zonas = g.OrderBy(z => z.FilaInicial).Select(z => new IngresosZonaDto(z.Zona, z.Boletos, z.Ingresos)).ToList();
                return new IngresosEventoDto(primera.EventoId, primera.Evento, primera.FechaInicio, zonas.Sum(z => z.Boletos), zonas.Sum(z => z.Ingresos), zonas);
            })
            .OrderBy(e => e.FechaInicio)
            .ThenBy(e => e.EventoId)
            .ToList();

    private static void EscribirIngresos(EscritorCsv csv, IEnumerable<IngresosEventoDto> eventos, bool cancelado)
    {
        foreach (var evento in eventos)
        {
            csv.Fila("Evento", evento.Nombre, null, evento.FechaInicio, evento.Boletos, evento.Ingresos, cancelado);
            foreach (var zona in evento.Zonas)
            {
                csv.Fila("Zona", evento.Nombre, zona.Zona, evento.FechaInicio, zona.Boletos, zona.Ingresos, cancelado);
            }
        }
    }

    private async Task<(RangoResuelto Rango, string? Error)> ResolverAsync(FiltroRangoFechasDto filtro, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        var validacion = await _validadorRango.ValidateAsync(filtro, ct);
        var rango = RangoFechas.Resolver(filtro, _reloj.HoyCostaRica());
        if (!validacion.IsValid)
        {
            return (rango, validacion.Errors[0].ErrorMessage);
        }

        return (rango, rango.EsValido ? null : RangoFechas.MensajeInvertido);
    }

    private Respuesta<ArchivoGeneradoDto> Archivo(string reporte, EscritorCsv csv) =>
        Respuesta<ArchivoGeneradoDto>.Exito(new ArchivoGeneradoDto(
            string.Create(CultureInfo.InvariantCulture, $"{reporte}_{_reloj.HoyCostaRica():yyyy-MM-dd}.csv"),
            EscritorCsv.TipoContenido,
            csv.ObtenerBytes()));
}
