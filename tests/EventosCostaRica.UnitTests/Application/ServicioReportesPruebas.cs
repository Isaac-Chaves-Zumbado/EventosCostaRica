using System.Text;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Reportes;
using EventosCostaRica.Domain.Eventos;
using NSubstitute;

namespace EventosCostaRica.UnitTests.Application;

public abstract class ServicioReportesBase
{
    protected ServicioReportesBase()
    {
        var (reloj, _) = Utilidades.CrearReloj();
        Servicio = new ServicioReportes(Repositorio, reloj, new FiltroOcupacionDtoValidador(), new FiltroRangoFechasDtoValidador());
        Repositorio.ConsultarOcupacionAsync(Arg.Any<FiltroOcupacionDto>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns([]);
        Repositorio.ConsultarVentasPorEventoZonaAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns([]);
        Repositorio.ConsultarVentasPorCategoriaAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns([]);
    }

    protected static DateTime Futura { get; } = Utilidades.AhoraCostaRica.AddDays(5);

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected IRepositorioReportes Repositorio { get; } = Substitute.For<IRepositorioReportes>();

    protected ServicioReportes Servicio { get; }

    protected static FiltroRangoFechasDto RangoInvertido() => new() { Desde = new(2026, 10, 5), Hasta = new(2026, 10, 1) };

    protected static OcupacionFilaDto Zona(int eventoId, string zona, int capacidad, int boletos, EstadoAdministradoEvento estado = EstadoAdministradoEvento.Publicado, string evento = "Concierto") =>
        new() { EventoId = eventoId, Evento = evento, FechaInicio = Futura.AddDays(eventoId), EstadoAdministrado = estado, Zona = zona, Capacidad = capacidad, Boletos = boletos };

    protected static VentasEventoZonaFilaDto Venta(int eventoId, string zona, int fila, int boletos, long ingresos, bool cancelado = false) =>
        new() { EventoId = eventoId, Evento = $"Evento {eventoId}", FechaInicio = Futura.AddDays(eventoId), Cancelado = cancelado, Zona = zona, FilaInicial = fila, Boletos = boletos, Ingresos = ingresos };

    protected static VentasCategoriaFilaDto Categoria(int id, string nombre, long ingresos, int boletos = 1, bool cancelado = false, bool activa = true) =>
        new() { CategoriaId = id, Categoria = nombre, Activa = activa, Cancelado = cancelado, EventosConVentas = 1, Boletos = boletos, Ingresos = ingresos };
}

public sealed class ServicioReportesOcupacionPruebas : ServicioReportesBase
{
    [Fact]
    public async Task ComponeEventoZonasConPorcentajes()
    {
        Repositorio.ConsultarOcupacionAsync(Arg.Any<FiltroOcupacionDto>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([Zona(1, "VIP", 20, 5), Zona(1, "General", 80, 40)]);

        var evento = (await Servicio.ObtenerOcupacionAsync(new FiltroOcupacionDto(), Ct)).Dato!.Eventos.Single();

        Assert.Equal(100, evento.Capacidad);
        Assert.Equal(45, evento.Vendidos);
        Assert.Equal(55, evento.Disponibles);
        Assert.Equal(45.0m, evento.PorcentajeOcupacion);
        Assert.Equal(EstadoEvento.Publicado, evento.Estado);
        Assert.Equal([25.0m, 50.0m], evento.Zonas.Select(z => z.PorcentajeOcupacion));
        Assert.Equal(evento.Vendidos, evento.Zonas.Sum(z => z.Vendidos));
    }

    [Fact]
    public async Task Cancelado_VendidosVigentesCeroYBoletosCancelados()
    {
        Repositorio.ConsultarOcupacionAsync(Arg.Any<FiltroOcupacionDto>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([Zona(2, "General", 50, 7, EstadoAdministradoEvento.Cancelado)]);

        var evento = (await Servicio.ObtenerOcupacionAsync(new FiltroOcupacionDto { Estado = EstadoOcupacion.Cancelados }, Ct)).Dato!.Eventos.Single();

        Assert.Equal(0, evento.Vendidos);
        Assert.Equal(0m, evento.PorcentajeOcupacion);
        Assert.Equal(50, evento.Disponibles);
        Assert.Equal(7, evento.BoletosCancelados);
        Assert.Equal(EstadoEvento.Cancelado, evento.Estado);
    }

    [Fact]
    public async Task Agotado_EstadoAgotado()
    {
        Repositorio.ConsultarOcupacionAsync(Arg.Any<FiltroOcupacionDto>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([Zona(3, "General", 10, 10)]);

        var evento = (await Servicio.ObtenerOcupacionAsync(new FiltroOcupacionDto(), Ct)).Dato!.Eventos.Single();

        Assert.Equal(EstadoEvento.Agotado, evento.Estado);
        Assert.Equal(100.0m, evento.PorcentajeOcupacion);
    }

    [Fact]
    public async Task FiltroInvalido_400ConElFiltroPorDefecto()
    {
        var respuesta = await Servicio.ObtenerOcupacionAsync(new FiltroOcupacionDto { Estado = (EstadoOcupacion)99, CategoriaId = 3 }, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(EstadoOcupacion.Proximos, respuesta.Dato!.Filtro.Estado);
        Assert.Null(respuesta.Dato.Filtro.CategoriaId);
    }
}

public sealed class ServicioReportesIngresosPruebas : ServicioReportesBase
{
    [Fact]
    public async Task CanceladosAparteYZonasSumanAlEvento()
    {
        Repositorio.ConsultarVentasPorEventoZonaAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([Venta(1, "General", 3, 8, 110_000), Venta(1, "VIP", 1, 4, 100_000), Venta(2, "General", 1, 2, 20_000, cancelado: true)]);

        var reporte = (await Servicio.ObtenerIngresosAsync(new FiltroRangoFechasDto(), Ct)).Dato!;

        var evento = reporte.Eventos.Single();
        Assert.Equal(["VIP", "General"], evento.Zonas.Select(z => z.Zona));
        Assert.Equal(12, evento.Boletos);
        Assert.Equal(210_000, evento.Ingresos);
        Assert.Equal(210_000, reporte.TotalIngresos);
        Assert.Equal(12, reporte.TotalBoletos);
        Assert.Equal(2, reporte.Cancelados.Single().EventoId);
        Assert.Equal(20_000, reporte.TotalCancelados);
    }

    [Fact]
    public async Task RangoPorDefecto_ConsultaLosUltimos30Dias()
    {
        var reporte = (await Servicio.ObtenerIngresosAsync(new FiltroRangoFechasDto(), Ct)).Dato!;

        Assert.Equal(new DateOnly(2026, 9, 8), reporte.Filtro.Desde);
        await Repositorio.Received(1).ConsultarVentasPorEventoZonaAsync(new DateTime(2026, 9, 8), new DateTime(2026, 10, 8), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RangoInvertido_400SinConsultar()
    {
        var respuesta = await Servicio.ObtenerIngresosAsync(RangoInvertido(), Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(RangoFechas.MensajeInvertido, respuesta.Mensaje);
        await Repositorio.DidNotReceive().ConsultarVentasPorEventoZonaAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SoloDesdeFuturo_400()
    {
        Assert.Equal(400, (await Servicio.ObtenerIngresosAsync(new FiltroRangoFechasDto { Desde = new(2026, 12, 1) }, Ct)).Codigo);
    }

    [Fact]
    public async Task RangoLargo_Aviso()
    {
        var reporte = (await Servicio.ObtenerIngresosAsync(new FiltroRangoFechasDto { Desde = new(2024, 1, 1) }, Ct)).Dato!;

        Assert.Equal(RangoFechas.MensajeRangoLargo, reporte.Aviso);
    }
}

public sealed class ServicioReportesCategoriasPruebas : ServicioReportesBase
{
    [Fact]
    public async Task PorcentajesSobreElTotalVigente_CanceladosAparte_OrdenPorIngresos()
    {
        Repositorio.ConsultarVentasPorCategoriaAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([
                Categoria(1, "Teatro", 25_000),
                Categoria(2, "Concierto", 75_000, boletos: 5),
                Categoria(2, "Concierto", 40_000, boletos: 2, cancelado: true),
                Categoria(3, "Familiar", 0, boletos: 0, activa: false),
            ]);

        var reporte = (await Servicio.ObtenerVentasPorCategoriaAsync(new FiltroRangoFechasDto(), Ct)).Dato!;

        Assert.Equal(["Concierto", "Teatro", "Familiar"], reporte.Categorias.Select(c => c.Nombre));
        Assert.Equal([75.0m, 25.0m, 0m], reporte.Categorias.Select(c => c.PorcentajeDelTotal));
        Assert.Equal(100_000, reporte.TotalIngresos);
        Assert.Equal(40_000, reporte.FilaCancelados.Ingresos);
        Assert.Equal(2, reporte.FilaCancelados.Boletos);
        Assert.False(reporte.Categorias.Single(c => c.Nombre == "Familiar").Activa);
    }

    [Fact]
    public async Task RangoInvertido_400()
    {
        Assert.Equal(400, (await Servicio.ObtenerVentasPorCategoriaAsync(RangoInvertido(), Ct)).Codigo);
    }
}

public sealed class ServicioReportesExportacionPruebas : ServicioReportesBase
{
    [Fact]
    public async Task Ocupacion_ColumnasYFilasEventoZona()
    {
        Repositorio.ConsultarOcupacionAsync(Arg.Any<FiltroOcupacionDto>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([Zona(1, "VIP", 20, 5, evento: "Concierto; edición 2026")]);

        var archivo = (await Servicio.ExportarOcupacionCsvAsync(new FiltroOcupacionDto(), Ct)).Dato!;
        var lineas = Lineas(archivo);

        Assert.Equal("ocupacion_2026-10-07.csv", archivo.NombreArchivo);
        Assert.Equal("text/csv; charset=utf-8", archivo.TipoContenido);
        Assert.Equal("Nivel;Evento;Zona;Fecha;Estado;Capacidad;Vendidos;Disponibles;PorcentajeOcupacion;BoletosCancelados", lineas[0]);
        Assert.StartsWith("Evento;\"Concierto; edición 2026\";;2026-10-13 12:00;Publicado;20;5;15;25,0;0", lineas[1], StringComparison.Ordinal);
        Assert.StartsWith("Zona;\"Concierto; edición 2026\";VIP;", lineas[2], StringComparison.Ordinal);
        Assert.Equal(3, lineas.Length);
    }

    [Fact]
    public async Task Ingresos_FilasTotalYTotalCancelados()
    {
        Repositorio.ConsultarVentasPorEventoZonaAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([Venta(1, "VIP", 1, 4, 100_000), Venta(2, "General", 1, 2, 20_000, cancelado: true)]);

        var archivo = (await Servicio.ExportarIngresosCsvAsync(new FiltroRangoFechasDto(), Ct)).Dato!;
        var lineas = Lineas(archivo);

        Assert.Equal("ingresos_2026-10-07.csv", archivo.NombreArchivo);
        Assert.Equal("Nivel;Evento;Zona;FechaEvento;Boletos;Ingresos;Cancelado", lineas[0]);
        Assert.Equal("Evento;Evento 1;;2026-10-13 12:00;4;100000;No", lineas[1]);
        Assert.Equal("Zona;Evento 1;VIP;2026-10-13 12:00;4;100000;No", lineas[2]);
        Assert.Equal("Evento;Evento 2;;2026-10-14 12:00;2;20000;Sí", lineas[3]);
        Assert.Equal("Total;;;;4;100000;", lineas[5]);
        Assert.Equal("TotalCancelados;;;;2;20000;", lineas[6]);
    }

    [Fact]
    public async Task VentasPorCategoria_FilaCanceladosYTotal()
    {
        Repositorio.ConsultarVentasPorCategoriaAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([Categoria(1, "Teatro", 30_000, boletos: 3, activa: false)]);

        var archivo = (await Servicio.ExportarVentasPorCategoriaCsvAsync(new FiltroRangoFechasDto(), Ct)).Dato!;
        var lineas = Lineas(archivo);

        Assert.Equal("ventas-por-categoria_2026-10-07.csv", archivo.NombreArchivo);
        Assert.Equal("Categoria;Activa;EventosConVentas;Boletos;Ingresos;PorcentajeDelTotal", lineas[0]);
        Assert.Equal("Teatro;No;1;3;30000;100,0", lineas[1]);
        Assert.Equal("Eventos cancelados;;0;0;0;", lineas[2]);
        Assert.Equal("Total;;1;3;30000;100,0", lineas[3]);
    }

    [Fact]
    public async Task FiltroInvalido_400()
    {
        Assert.Equal(400, (await Servicio.ExportarIngresosCsvAsync(RangoInvertido(), Ct)).Codigo);
        Assert.Equal(400, (await Servicio.ExportarVentasPorCategoriaCsvAsync(RangoInvertido(), Ct)).Codigo);
        Assert.Equal(400, (await Servicio.ExportarOcupacionCsvAsync(new FiltroOcupacionDto { CategoriaId = 0 }, Ct)).Codigo);
    }

    private static string[] Lineas(ArchivoGeneradoDto archivo) =>
        Encoding.UTF8.GetString(archivo.Contenido, 3, archivo.Contenido.Length - 3).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
}
