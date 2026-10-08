using System.Net;
using EventosCostaRica.IntegrationTests.Infraestructura;

namespace EventosCostaRica.IntegrationTests.Web;

/// <summary>Mis boletos de punta a punta (spec 006 US1 y US4).</summary>
public sealed class MisBoletosWebPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();
    private int _eventoId;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _eventoId = await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Concierto");
            return (await DatosEventos.EventoAsync(c, categoria, "Sinfónica Nacional", 5)).Id;
        });
    }

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Fact]
    public async Task SinSesion_RedirigeAlLogin()
    {
        using var visitante = _fabrica.CrearCliente();

        using var respuesta = await visitante.GetAsync("/mis-boletos");

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/cuenta/iniciar-sesion"));
    }

    [Fact]
    public async Task SinCompras_AunNoTienesBoletos()
    {
        await _fabrica.CrearUsuarioAsync("vacio@pruebas.test");
        using var cliente = _fabrica.CrearCliente();
        await cliente.IniciarSesionAsync("vacio@pruebas.test");

        var html = await cliente.GetHtmlAsync("/mis-boletos");

        Assert.Contains("Aún no tienes boletos", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TarjetaConBoletosComprasYComprobantes()
    {
        await _fabrica.CrearUsuarioAsync("ana@pruebas.test");
        using var ana = _fabrica.CrearCliente();
        await ana.IniciarSesionAsync("ana@pruebas.test");
        var primera = await FlujoCompra.ComprarAsync(ana, _eventoId, "A-1");
        var segunda = await FlujoCompra.ComprarAsync(ana, _eventoId, "B-2", "B-3");

        var html = await ana.GetHtmlAsync("/mis-boletos");

        Assert.Contains($"href=\"/eventos/{_eventoId}\"", html, StringComparison.Ordinal);
        Assert.Contains("3 boletos", html, StringComparison.Ordinal);
        Assert.Contains("A-1 · VIP · ₡20.000", html, StringComparison.Ordinal);
        Assert.Contains("B-2 · General · ₡8.000", html, StringComparison.Ordinal);
        Assert.Contains("Ver compras (2)", html, StringComparison.Ordinal);
        Assert.Contains($"href=\"/compras/{primera}\"", html, StringComparison.Ordinal);
        Assert.Contains($"href=\"/compras/{segunda}\"", html, StringComparison.Ordinal);
        Assert.Contains("B-2, B-3", html, StringComparison.Ordinal);
        Assert.Contains("₡16.000", html, StringComparison.Ordinal);
        Assert.Contains("Vigente", html, StringComparison.Ordinal);

        var comprobante = await ana.GetHtmlAsync($"/compras/{segunda}");
        Assert.Contains("<td>B-3</td>", comprobante, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PestanaPasadosVacia_MensajeDePestana()
    {
        await _fabrica.CrearUsuarioAsync("beto@pruebas.test");
        using var beto = _fabrica.CrearCliente();
        await beto.IniciarSesionAsync("beto@pruebas.test");
        await FlujoCompra.ComprarAsync(beto, _eventoId, "C-4");

        var html = await beto.GetHtmlAsync("/mis-boletos?pestana=pasados");

        Assert.Contains("No tienes eventos en esta pestaña", html, StringComparison.Ordinal);
        Assert.Contains("tab tab-active\" href=\"/mis-boletos?pestana=pasados\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ComprobanteAjeno_404CompraNoEncontrada()
    {
        await _fabrica.CrearUsuarioAsync("carla@pruebas.test");
        await _fabrica.CrearUsuarioAsync("diego@pruebas.test");
        using var carla = _fabrica.CrearCliente();
        using var diego = _fabrica.CrearCliente();
        await carla.IniciarSesionAsync("carla@pruebas.test");
        await diego.IniciarSesionAsync("diego@pruebas.test");
        var codigo = await FlujoCompra.ComprarAsync(carla, _eventoId, "D-5");

        using var respuesta = await diego.GetAsync($"/compras/{codigo}");
        var misBoletos = await diego.GetHtmlAsync("/mis-boletos");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Contains("Compra no encontrada", await respuesta.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.DoesNotContain(codigo, misBoletos, StringComparison.Ordinal);
    }
}
