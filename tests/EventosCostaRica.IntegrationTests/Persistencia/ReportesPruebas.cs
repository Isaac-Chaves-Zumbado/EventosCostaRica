using EventosCostaRica.Application.Reportes;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Persistencia;

/// <summary>
/// Datos comunes de los reportes (spec 007). Compras del 30/09 al 04/10; el rango 01/10–03/10 deja
/// fuera la primera y la última para probar los bordes.
/// </summary>
public sealed class ReportesFixture : IAsyncLifetime
{
    public static readonly FiltroRangoFechasDto Rango = new() { Desde = new(2026, 10, 1), Hasta = new(2026, 10, 3) };

    public FabricaAplicacionPruebas Fabrica { get; } = new();

    public int SinfonicaId { get; private set; }

    public int ObraId { get; private set; }

    public int PartidoId { get; private set; }

    public int PasadoId { get; private set; }

    public int TeatroId { get; private set; }

    public async ValueTask InitializeAsync()
    {
        var ana = (await Fabrica.CrearUsuarioAsync("ana@pruebas.test")).Id;
        var beto = (await Fabrica.CrearUsuarioAsync("beto@pruebas.test")).Id;
        var carla = await Fabrica.CrearUsuarioAsync("carla@pruebas.test");
        await Fabrica.ConContextoAsync(async c =>
        {
            var concierto = await DatosEventos.CategoriaAsync(c, "Concierto");
            var teatro = await DatosEventos.CategoriaAsync(c, "Teatro");
            var deportes = await DatosEventos.CategoriaAsync(c, "Deportes");

            var sinfonica = await DatosEventos.EventoAsync(c, concierto, "Sinfónica", 5);
            await DatosEventos.CompraEnAsync(c, sinfonica, ana, new DateTime(2026, 10, 1, 0, 0, 0), "A-1", "A-2");
            await DatosEventos.CompraEnAsync(c, sinfonica, beto, new DateTime(2026, 10, 3, 23, 59, 0), "B-1");
            await DatosEventos.CompraEnAsync(c, sinfonica, ana, new DateTime(2026, 10, 4, 0, 0, 0), "C-1");
            await DatosEventos.CompraEnAsync(c, sinfonica, ana, new DateTime(2026, 9, 30, 23, 59, 0), "C-2");

            var obra = await DatosEventos.EventoAsync(c, teatro, "Obra", 6);
            await DatosEventos.CompraEnAsync(c, obra, carla.Id, new DateTime(2026, 10, 2, 10, 0, 0), "A-3");
            obra.Zonas.Single(z => z.Nombre == "VIP").CambiarPrecio(99_000);

            var partido = await DatosEventos.EventoAsync(c, deportes, "Partido", 7);
            await DatosEventos.CompraEnAsync(c, partido, ana, new DateTime(2026, 10, 2, 9, 0, 0), "D-1", "D-2");
            partido.Eliminar(DatosEventos.Ahora, 2);

            var pasado = await DatosEventos.EventoAsync(c, concierto, "Pasado", -2);
            await DatosEventos.CompraEnAsync(c, pasado, ana, new DateTime(2026, 10, 2, 9, 0, 0), "A-5");

            await DatosEventos.EventoAsync(c, concierto, "Borrador", 8, publicar: false);
            var eliminado = await DatosEventos.EventoAsync(c, concierto, "Eliminado", 9, publicar: false);
            eliminado.Eliminar(DatosEventos.Ahora, 0);
            teatro.Desactivar();

            var usuario = await c.Users.SingleAsync(u => u.Id == carla.Id, TestContext.Current.CancellationToken);
            usuario.Activo = false;
            await c.SaveChangesAsync(TestContext.Current.CancellationToken);

            (SinfonicaId, ObraId, PartidoId, PasadoId, TeatroId) = (sinfonica.Id, obra.Id, partido.Id, pasado.Id, teatro.Id);
            return 0;
        });
    }

    public async ValueTask DisposeAsync() => await Fabrica.DisposeAsync();

    public async Task<T> ConServicioAsync<T>(Func<IServicioReportes, Task<T>> accion)
    {
        await using var scope = Fabrica.Services.CreateAsyncScope();
        return await accion(scope.ServiceProvider.GetRequiredService<IServicioReportes>());
    }
}

public sealed class ReporteOcupacionPruebas : IClassFixture<ReportesFixture>
{
    private readonly ReportesFixture _datos;

    public ReporteOcupacionPruebas(ReportesFixture datos)
    {
        _datos = datos;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(EstadoOcupacion.Proximos, new[] { "Sinfónica", "Obra" })]
    [InlineData(EstadoOcupacion.Finalizados, new[] { "Pasado" })]
    [InlineData(EstadoOcupacion.Cancelados, new[] { "Partido" })]
    [InlineData(EstadoOcupacion.Todos, new[] { "Pasado", "Sinfónica", "Obra", "Partido" })]
    public async Task FiltroPorEstado_SinBorradoresNiEliminados(EstadoOcupacion estado, string[] esperados)
    {
        var reporte = await ObtenerAsync(new FiltroOcupacionDto { Estado = estado });

        Assert.Equal(esperados, reporte.Eventos.Select(e => e.Nombre));
    }

    [Fact]
    public async Task VendidosPorZonaSumanAlEvento()
    {
        var sinfonica = (await ObtenerAsync(new FiltroOcupacionDto())).Eventos.Single(e => e.EventoId == _datos.SinfonicaId);

        Assert.Equal(20, sinfonica.Capacidad);
        Assert.Equal(5, sinfonica.Vendidos);
        Assert.Equal(15, sinfonica.Disponibles);
        Assert.Equal(25.0m, sinfonica.PorcentajeOcupacion);
        Assert.Equal([2, 3], sinfonica.Zonas.Select(z => z.Vendidos));
        Assert.Equal(sinfonica.Capacidad, sinfonica.Zonas.Sum(z => z.Capacidad));
    }

    [Fact]
    public async Task Cancelado_VendidosCeroYBoletosCancelados()
    {
        var partido = (await ObtenerAsync(new FiltroOcupacionDto { Estado = EstadoOcupacion.Cancelados })).Eventos.Single();

        Assert.Equal(0, partido.Vendidos);
        Assert.Equal(2, partido.BoletosCancelados);
        Assert.Equal(EstadoEvento.Cancelado, partido.Estado);
    }

    [Fact]
    public async Task CompraDeUsuarioDesactivado_Cuenta()
    {
        var obra = (await ObtenerAsync(new FiltroOcupacionDto())).Eventos.Single(e => e.EventoId == _datos.ObraId);

        Assert.Equal(1, obra.Vendidos);
    }

    [Fact]
    public async Task FiltroPorCategoria()
    {
        var reporte = await ObtenerAsync(new FiltroOcupacionDto { Estado = EstadoOcupacion.Todos, CategoriaId = _datos.TeatroId });

        Assert.Equal(["Obra"], reporte.Eventos.Select(e => e.Nombre));
    }

    private Task<ReporteOcupacionDto> ObtenerAsync(FiltroOcupacionDto filtro) =>
        _datos.ConServicioAsync(async s => (await s.ObtenerOcupacionAsync(filtro, Ct)).Dato!);
}

public sealed class ReporteIngresosPruebas : IClassFixture<ReportesFixture>
{
    private readonly ReportesFixture _datos;

    public ReporteIngresosPruebas(ReportesFixture datos)
    {
        _datos = datos;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task BordesDelRangoIncluidos_FueraDelRangoExcluidos()
    {
        var reporte = await ObtenerAsync();

        var sinfonica = reporte.Eventos.Single(e => e.EventoId == _datos.SinfonicaId);
        Assert.Equal(3, sinfonica.Boletos);
        Assert.Equal(48_000, sinfonica.Ingresos);
        Assert.Equal(["VIP", "General"], sinfonica.Zonas.Select(z => z.Zona));
    }

    [Fact]
    public async Task TotalEsLaSumaDelPrecioPagado_NoDelVigente()
    {
        var reporte = await ObtenerAsync();

        Assert.Equal(20_000, reporte.Eventos.Single(e => e.EventoId == _datos.ObraId).Ingresos);
        Assert.Equal(5, reporte.TotalBoletos);
        Assert.Equal(88_000, reporte.TotalIngresos);
        Assert.Equal(reporte.Eventos.Sum(e => e.Ingresos), reporte.TotalIngresos);
    }

    [Fact]
    public async Task CanceladosAparte()
    {
        var reporte = await ObtenerAsync();

        Assert.DoesNotContain(reporte.Eventos, e => e.EventoId == _datos.PartidoId);
        Assert.Equal(_datos.PartidoId, reporte.Cancelados.Single().EventoId);
        Assert.Equal(16_000, reporte.TotalCancelados);
    }

    [Fact]
    public async Task IncluyeFinalizadosYComprasDeUsuariosDesactivados()
    {
        var reporte = await ObtenerAsync();

        Assert.Contains(reporte.Eventos, e => e.EventoId == _datos.PasadoId);
        Assert.Contains(reporte.Eventos, e => e.EventoId == _datos.ObraId);
    }

    private Task<ReporteIngresosDto> ObtenerAsync() =>
        _datos.ConServicioAsync(async s => (await s.ObtenerIngresosAsync(ReportesFixture.Rango, Ct)).Dato!);
}

public sealed class ReporteCategoriasPruebas : IClassFixture<ReportesFixture>
{
    private readonly ReportesFixture _datos;

    public ReporteCategoriasPruebas(ReportesFixture datos)
    {
        _datos = datos;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SumaDeCategorias_IgualAlTotalDeIngresos()
    {
        var categorias = await _datos.ConServicioAsync(async s => (await s.ObtenerVentasPorCategoriaAsync(ReportesFixture.Rango, Ct)).Dato!);
        var ingresos = await _datos.ConServicioAsync(async s => (await s.ObtenerIngresosAsync(ReportesFixture.Rango, Ct)).Dato!);

        Assert.Equal(ingresos.TotalIngresos, categorias.Categorias.Sum(c => c.Ingresos));
        Assert.Equal(ingresos.TotalIngresos, categorias.TotalIngresos);
        Assert.Equal(ingresos.TotalCancelados, categorias.FilaCancelados.Ingresos);
    }

    [Fact]
    public async Task OrdenPorIngresos_InactivaMarcada_CanceladosFueraDeLosPorcentajes()
    {
        var reporte = await _datos.ConServicioAsync(async s => (await s.ObtenerVentasPorCategoriaAsync(ReportesFixture.Rango, Ct)).Dato!);

        Assert.Equal(["Concierto", "Teatro"], reporte.Categorias.Select(c => c.Nombre));
        var concierto = reporte.Categorias[0];
        Assert.Equal(2, concierto.EventosConVentas);
        Assert.Equal(4, concierto.Boletos);
        Assert.Equal(68_000, concierto.Ingresos);
        Assert.Equal(77.3m, concierto.PorcentajeDelTotal);
        Assert.False(reporte.Categorias[1].Activa);
        Assert.Equal(new VentasCanceladasDto(1, 2, 16_000), reporte.FilaCancelados);
        Assert.DoesNotContain(reporte.Categorias, c => c.Nombre == "Deportes");
    }
}
