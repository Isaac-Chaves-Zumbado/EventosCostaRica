using System.Net;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.IntegrationTests.Web;

/// <summary>Compra imposible en eventos no vendibles y entradas inválidas (spec 005 US4).</summary>
public sealed class VentaCerradaPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();
    private ClientePruebas _cliente = null!;
    private int _finalizadoId;
    private int _canceladoId;
    private int _borradorId;
    private int _abiertoId;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Teatro");
            _finalizadoId = (await DatosEventos.EventoAsync(c, categoria, "Ya pasó", -1)).Id;
            var cancelado = await DatosEventos.EventoAsync(c, categoria, "Cancelado", 4);
            cancelado.Eliminar(DatosEventos.Ahora, 0);
            await c.SaveChangesAsync(Ct);
            _canceladoId = cancelado.Id;
            _borradorId = (await DatosEventos.EventoAsync(c, categoria, "Borrador", 6, publicar: false)).Id;
            _abiertoId = (await DatosEventos.EventoAsync(c, categoria, "Abierto", 8)).Id;
            return 0;
        });
        await _fabrica.CrearUsuarioAsync("cerrada@pruebas.test");
        _cliente = _fabrica.CrearCliente();
        await _cliente.IniciarSesionAsync("cerrada@pruebas.test");
    }

    public async ValueTask DisposeAsync()
    {
        _cliente.Dispose();
        await _fabrica.DisposeAsync();
    }

    [Fact]
    public async Task Finalizado_VentaCerrada()
    {
        var html = await _cliente.GetHtmlAsync($"/compras/eventos/{_finalizadoId}");

        Assert.Contains("La venta de este evento está cerrada", html, StringComparison.Ordinal);
        Assert.DoesNotContain("ESCENARIO", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CanceladoOBorrador_NoDisponible()
    {
        Assert.Contains("El evento ya no está disponible", await _cliente.GetHtmlAsync($"/compras/eventos/{_canceladoId}"), StringComparison.Ordinal);
        Assert.Contains("El evento ya no está disponible", await _cliente.GetHtmlAsync($"/compras/eventos/{_borradorId}"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Inexistente_404()
    {
        using var respuesta = await _cliente.GetAsync("/compras/eventos/9999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task ConfirmarEnFinalizado_NoRegistraNada()
    {
        var campos = new List<KeyValuePair<string, string>>
        {
            new("asientos", "A-1"),
            new("preciosZona[1]", "20000"),
            new("tokenCompra", Guid.NewGuid().ToString()),
        };

        using var respuesta = await FlujoCompra.ConfirmarAsync(_cliente, _finalizadoId, campos);

        Assert.True(ClientePruebas.RedirigeA(respuesta, $"/compras/eventos/{_finalizadoId}"));
        Assert.Equal(0, await _fabrica.ConContextoAsync(c => c.Compras.CountAsync(Ct)));
    }

    [Theory]
    [InlineData("K-11")]
    [InlineData("E-1")]
    [InlineData("A-6")]
    public async Task AsientoInexistente_VuelveAlMapaSinRegistros(string asiento)
    {
        using var resumen = await FlujoCompra.ResumenAsync(_cliente, _abiertoId, asiento);
        var campos = new List<KeyValuePair<string, string>>
        {
            new("asientos", asiento),
            new("preciosZona[1]", "20000"),
            new("tokenCompra", Guid.NewGuid().ToString()),
        };
        using var confirmacion = await FlujoCompra.ConfirmarAsync(_cliente, _abiertoId, campos);

        Assert.True(ClientePruebas.RedirigeA(resumen, $"/compras/eventos/{_abiertoId}"));
        Assert.True(ClientePruebas.RedirigeA(confirmacion, $"/compras/eventos/{_abiertoId}"));
        var mapa = await _cliente.GetHtmlAsync(confirmacion.Headers.Location!.OriginalString);
        Assert.Contains($"El asiento {asiento} no existe en este evento", mapa, StringComparison.Ordinal);
        Assert.Equal(0, await _fabrica.ConContextoAsync(c => c.Boletos.CountAsync(Ct)));
    }

    [Fact]
    public async Task SinAsientos_VuelveAlMapa()
    {
        using var resumen = await FlujoCompra.ResumenAsync(_cliente, _abiertoId);

        Assert.True(ClientePruebas.RedirigeA(resumen, $"/compras/eventos/{_abiertoId}"));
    }

    [Fact]
    public async Task VisitanteRegresaALaCompraTrasIniciarSesion()
    {
        using var visitante = _fabrica.CrearCliente();
        using var mapa = await visitante.GetAsync($"/compras/eventos/{_abiertoId}");
        var login = mapa.Headers.Location!.IsAbsoluteUri ? mapa.Headers.Location.PathAndQuery : mapa.Headers.Location.OriginalString;
        Assert.True(ClientePruebas.RedirigeA(mapa, "/cuenta/iniciar-sesion"));

        await _fabrica.CrearUsuarioAsync("visitante@pruebas.test");
        using var respuesta = await visitante.PostFormAsync(login, login, new Dictionary<string, string>
        {
            ["Correo"] = "visitante@pruebas.test",
            ["Contrasena"] = FabricaAplicacionPruebas.ContrasenaPrueba,
        });

        Assert.True(ClientePruebas.RedirigeA(respuesta, $"/compras/eventos/{_abiertoId}"));
    }

    [Fact]
    public async Task UsuarioDesactivadoAlConfirmar_CierraSesion()
    {
        var cuenta = await _fabrica.CrearUsuarioAsync("desactivar@pruebas.test");
        using var cliente = _fabrica.CrearCliente();
        await cliente.IniciarSesionAsync("desactivar@pruebas.test");
        using var resumen = await FlujoCompra.ResumenAsync(cliente, _abiertoId, "A-1");
        var campos = FlujoCompra.CamposConfirmacion(await resumen.Content.ReadAsStringAsync(Ct));
        var token = ClientePruebas.ExtraerToken(await cliente.GetHtmlAsync("/perfil"));
        await _fabrica.ConContextoAsync(async c =>
        {
            var usuario = await c.Users.SingleAsync(u => u.Id == cuenta.Id, Ct);
            usuario.Activo = false;
            return await c.SaveChangesAsync(Ct);
        });

        // El token se leyó antes de desactivar: después ya no hay página con sesión para obtenerlo.
        using var contenido = new FormUrlEncodedContent(campos.Append(new("__RequestVerificationToken", token)));
        using var confirmacion = await cliente.Http.PostAsync(new Uri($"/compras/eventos/{_abiertoId}/confirmar", UriKind.Relative), contenido, Ct);

        Assert.True(ClientePruebas.RedirigeA(confirmacion, "/cuenta/iniciar-sesion"));
        Assert.Equal(0, await _fabrica.ConContextoAsync(c => c.Compras.CountAsync(Ct)));
    }
}
