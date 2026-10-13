using System.Net;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EventosCostaRica.IntegrationTests.Web;

/// <summary>Cartelera y detalle de punta a punta (spec 004 US1 y US3).</summary>
public sealed class DetalleEventoPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();
    private readonly VentasSimuladas _ventas = new();
    private int _publicadoId;
    private int _borradorId;
    private int _reprogramadoId;
    private int _canceladoId;

    public DetalleEventoPruebas()
    {
        _fabrica.ServiciosAdicionales = s => s.Replace(ServiceDescriptor.Singleton<IConsultaVentas>(_ventas));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Concierto");
            var publicado = await DatosEventos.EventoAsync(c, categoria, "Sinfónica Nacional", 5);
            _publicadoId = publicado.Id;
            _borradorId = (await DatosEventos.EventoAsync(c, categoria, "Borrador secreto", 6, publicar: false)).Id;
            var cancelado = await DatosEventos.EventoAsync(c, categoria, "Concierto cancelado", 7);
            cancelado.Eliminar(DatosEventos.Ahora, 0);

            var reprogramado = await DatosEventos.EventoAsync(c, categoria, "Rock reprogramado", 8);
            var zonas = reprogramado.Zonas.OrderBy(z => z.FilaInicial)
                .Select(z => new DefinicionZona(z.Id, z.Nombre, z.FilaInicial, z.FilaFinal, z.Precio)).ToList();
            var resultado = reprogramado.Editar(
                new DatosEvento(reprogramado.Nombre, "Descripción", reprogramado.FechaInicio.AddDays(10), "Estadio Nacional"),
                categoria,
                new DistribucionEvento(reprogramado.Filas, reprogramado.AsientosPorFila, zonas),
                3,
                DatosEventos.Ahora);
            Assert.True(resultado.EsCorrecto, resultado.Mensaje);
            await c.SaveChangesAsync(Ct);
            _reprogramadoId = reprogramado.Id;
            _canceladoId = cancelado.Id;
            return 0;
        });
    }

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Fact]
    public async Task Inicio_SinSesionMuestraTarjetasConFormatoCostaRica()
    {
        using var visitante = _fabrica.CrearCliente();

        var html = await visitante.GetHtmlAsync("/");

        Assert.Contains("Sinfónica Nacional", html, StringComparison.Ordinal);
        Assert.Contains("Desde ₡8.000", html, StringComparison.Ordinal);
        Assert.Contains("lun 12/10/2026, 8:00 p. m.", html, StringComparison.Ordinal);
        Assert.Contains("Reprogramado", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Borrador secreto", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Concierto cancelado", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Inicio_FiltroSinCoincidencias_OfreceLimpiarFiltros()
    {
        using var visitante = _fabrica.CrearCliente();

        var html = await visitante.GetHtmlAsync("/?texto=zzzz");

        Assert.Contains("No se encontraron eventos", html, StringComparison.Ordinal);
        Assert.Contains("Limpiar filtros", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Inicio_PaginaInvalida_MuestraAvisoYLaCartelera()
    {
        using var visitante = _fabrica.CrearCliente();

        using var respuesta = await visitante.GetAsync("/?pagina=0");
        var html = await respuesta.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("El filtro no es válido", html, StringComparison.Ordinal);
        Assert.Contains("Sinfónica Nacional", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Detalle_DisponiblesPorZonaYBotonDeCompra()
    {
        var zonas = await _fabrica.ConContextoAsync(c => c.Set<Zona>().Where(z => z.EventoId == _publicadoId).OrderBy(z => z.FilaInicial).ToListAsync(Ct));
        _ventas.PorZona.Clear();
        _ventas.PorZona[zonas[0].Id] = 2;
        _ventas.PorZona[zonas[1].Id] = 5;
        using var visitante = _fabrica.CrearCliente();

        var html = await visitante.GetHtmlAsync($"/eventos/{_publicadoId}");

        Assert.Contains("<td>3 / 5</td>", html, StringComparison.Ordinal);
        Assert.Contains("<td>10 / 15</td>", html, StringComparison.Ordinal);
        Assert.Contains("13 / 20", html, StringComparison.Ordinal);
        Assert.Contains("₡20.000", html, StringComparison.Ordinal);
        Assert.Contains("B–D", html, StringComparison.Ordinal);
        Assert.Contains($"href=\"/compras/eventos/{_publicadoId}\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Detalle_Reprogramado_MuestraLosDatosOriginales()
    {
        using var visitante = _fabrica.CrearCliente();

        var html = await visitante.GetHtmlAsync($"/eventos/{_reprogramadoId}");

        Assert.Contains("Reprogramado", html, StringComparison.Ordinal);
        Assert.Contains("jue 15/10/2026, 8:00 p. m. · Teatro Nacional", html, StringComparison.Ordinal);
        Assert.Contains("Estadio Nacional", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Detalle_Cancelado_SoloLecturaSinCompra()
    {
        using var visitante = _fabrica.CrearCliente();

        var html = await visitante.GetHtmlAsync($"/eventos/{_canceladoId}");

        Assert.Contains("Cancelado", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Comprar boletos", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Detalle_BorradorOInexistente_EventoNoDisponibleParaVisitantes(bool borrador)
    {
        using var visitante = _fabrica.CrearCliente();

        using var respuesta = await visitante.GetAsync($"/eventos/{(borrador ? _borradorId : 9999)}");
        var html = await respuesta.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Contains("Evento no disponible", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Borrador secreto", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Detalle_Borrador_EsVistaPreviaParaElAdministrador()
    {
        using var admin = _fabrica.CrearCliente();
        await admin.IniciarSesionAsync(FabricaAplicacionPruebas.CorreoAdmin);

        var html = await admin.GetHtmlAsync($"/eventos/{_borradorId}");

        Assert.Contains("Borrador secreto", html, StringComparison.Ordinal);
        Assert.Contains("Vista previa", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Comprar boletos", html, StringComparison.Ordinal);
    }
}
