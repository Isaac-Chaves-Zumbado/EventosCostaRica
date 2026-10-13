using System.Net;
using System.Text.Json;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.IntegrationTests.Web;

/// <summary>Compra de punta a punta (spec 005 US1, US2 y US3).</summary>
public sealed class ComprasPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();
    private int _eventoId;
    private ClientePruebas _ana = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _eventoId = await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Concierto");
            return (await DatosEventos.EventoAsync(c, categoria, "Gran Concierto", 5)).Id;
        });
        await _fabrica.CrearUsuarioAsync("ana@pruebas.test");
        _ana = _fabrica.CrearCliente();
        await _ana.IniciarSesionAsync("ana@pruebas.test");
    }

    public async ValueTask DisposeAsync()
    {
        _ana.Dispose();
        await _fabrica.DisposeAsync();
    }

    [Fact]
    public async Task Mapa_MuestraAsientosAccesiblesYPreseleccion()
    {
        var html = await _ana.GetHtmlAsync($"/compras/eventos/{_eventoId}?seleccion=A-2,Z-9");

        Assert.Contains("ESCENARIO", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Fila A, asiento 1, zona VIP, ₡20.000, disponible\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Fila A, asiento 2, zona VIP, ₡20.000, seleccionado\"", html, StringComparison.Ordinal);
        Assert.Contains("&quot;seleccion&quot;:[&quot;A-2&quot;]", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ResumenConfirmarYComprobante()
    {
        using var resumen = await FlujoCompra.ResumenAsync(_ana, _eventoId, "B-1", "A-1");
        var htmlResumen = await resumen.Content.ReadAsStringAsync(Ct);
        Assert.Contains("₡28.000", htmlResumen, StringComparison.Ordinal);
        Assert.Contains("2 boletos", htmlResumen, StringComparison.Ordinal);

        using var confirmacion = await FlujoCompra.ConfirmarAsync(_ana, _eventoId, FlujoCompra.CamposConfirmacion(htmlResumen));
        Assert.Equal(HttpStatusCode.Redirect, confirmacion.StatusCode);
        var url = confirmacion.Headers.Location!.OriginalString;
        Assert.Matches("^/compras/ECR-[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{8}$", url);

        var comprobante = await _ana.GetHtmlAsync(url);
        Assert.Contains("¡Compra realizada!", comprobante, StringComparison.Ordinal);
        Assert.Contains(url.Split('/')[^1], comprobante, StringComparison.Ordinal);
        Assert.Contains("<td>A-1</td><td>VIP</td>", comprobante, StringComparison.Ordinal);
        Assert.Contains("<td>B-1</td><td>General</td>", comprobante, StringComparison.Ordinal);
        Assert.Contains("₡28.000", comprobante, StringComparison.Ordinal);

        var recarga = await _ana.GetHtmlAsync(url);
        Assert.DoesNotContain("¡Compra realizada!", recarga, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReenviarLaMismaConfirmacion_NoDuplicaLaCompra()
    {
        using var resumen = await FlujoCompra.ResumenAsync(_ana, _eventoId, "C-3");
        var campos = FlujoCompra.CamposConfirmacion(await resumen.Content.ReadAsStringAsync(Ct));

        using var primera = await FlujoCompra.ConfirmarAsync(_ana, _eventoId, campos);
        using var segunda = await FlujoCompra.ConfirmarAsync(_ana, _eventoId, campos);

        Assert.Equal(primera.Headers.Location, segunda.Headers.Location);
        Assert.Equal(1, await _fabrica.ConContextoAsync(c => c.Compras.CountAsync(x => x.EventoId == _eventoId, Ct)));
    }

    [Fact]
    public async Task ComprobanteDeOtroUsuario_Devuelve404()
    {
        var codigo = await FlujoCompra.ComprarAsync(_ana, _eventoId, "D-5");
        await _fabrica.CrearUsuarioAsync("beto@pruebas.test");
        using var beto = _fabrica.CrearCliente();
        await beto.IniciarSesionAsync("beto@pruebas.test");

        using var respuesta = await beto.GetAsync($"/compras/{codigo}");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Contains("Compra no encontrada", await respuesta.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AsientoCompradoPorOtro_VuelveAlMapaConElAvisoYLaSeleccionRestante()
    {
        using var resumen = await FlujoCompra.ResumenAsync(_ana, _eventoId, "B-4", "B-5");
        var campos = FlujoCompra.CamposConfirmacion(await resumen.Content.ReadAsStringAsync(Ct));
        await _fabrica.CrearUsuarioAsync("carla@pruebas.test");
        using var carla = _fabrica.CrearCliente();
        await carla.IniciarSesionAsync("carla@pruebas.test");
        await FlujoCompra.ComprarAsync(carla, _eventoId, "B-4");

        using var confirmacion = await FlujoCompra.ConfirmarAsync(_ana, _eventoId, campos);

        Assert.True(ClientePruebas.RedirigeA(confirmacion, $"/compras/eventos/{_eventoId}"));
        Assert.Contains("seleccion=B-5", confirmacion.Headers.Location!.OriginalString, StringComparison.Ordinal);
        var mapa = await _ana.GetHtmlAsync(confirmacion.Headers.Location.OriginalString);
        Assert.Contains("Estos asientos ya no están disponibles: B-4", mapa, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Fila B, asiento 4, zona General, ₡8.000, vendido\"", mapa, StringComparison.Ordinal);
    }

    [Fact]
    public async Task VenderElUltimoAsiento_DejaElEventoAgotado()
    {
        var todos = Enumerable.Range(1, 4).SelectMany(f => Enumerable.Range(1, 5).Select(n => $"{(char)('A' + f - 1)}-{n}")).ToArray();

        await FlujoCompra.ComprarAsync(_ana, _eventoId, todos);

        var detalle = await _ana.GetHtmlAsync($"/eventos/{_eventoId}");
        Assert.Contains("Agotado", detalle, StringComparison.Ordinal);
        Assert.DoesNotContain("Comprar boletos", detalle, StringComparison.Ordinal);
        Assert.Contains("0 / 20", detalle, StringComparison.Ordinal);
        var mapa = await _ana.GetHtmlAsync($"/compras/eventos/{_eventoId}");
        Assert.Contains("Evento agotado", mapa, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Disponibilidad_JsonSinCache()
    {
        await FlujoCompra.ComprarAsync(_ana, _eventoId, "C-1", "A-5");

        using var respuesta = await _ana.GetAsync($"/compras/eventos/{_eventoId}/disponibilidad");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("no-store", respuesta.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(Ct));
        Assert.True(json.RootElement.GetProperty("admiteVentas").GetBoolean());
        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("mensaje").ValueKind);
        Assert.Equal(["A-5", "C-1"], json.RootElement.GetProperty("vendidos").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task Disponibilidad_EventoInexistente_Devuelve404()
    {
        using var respuesta = await _ana.GetAsync("/compras/eventos/9999/disponibilidad");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("/disponibilidad")]
    [InlineData("")]
    public async Task SinSesion_RedirigeAlLoginConRetorno(string sufijo)
    {
        using var visitante = _fabrica.CrearCliente();

        using var respuesta = await visitante.GetAsync($"/compras/eventos/{_eventoId}{sufijo}");

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/cuenta/iniciar-sesion"));
        Assert.Contains(Uri.EscapeDataString($"/compras/eventos/{_eventoId}{sufijo}"), respuesta.Headers.Location!.OriginalString, StringComparison.OrdinalIgnoreCase);
    }
}
