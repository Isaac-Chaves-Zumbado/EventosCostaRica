using System.Net;
using System.Text;
using EventosCostaRica.IntegrationTests.Infraestructura;
using EventosCostaRica.IntegrationTests.Persistencia;

namespace EventosCostaRica.IntegrationTests.Web;

/// <summary>Pantallas y descargas CSV de reportes (spec 007 US4).</summary>
public sealed class ReportesCsvPruebas : IClassFixture<ReportesFixture>
{
    private const string Rango = "desde=2026-10-01&hasta=2026-10-03";
    private readonly ReportesFixture _datos;

    public ReportesCsvPruebas(ReportesFixture datos)
    {
        _datos = datos;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task IngresosCsv_ArchivoConLasMismasFilasQueLaPantalla()
    {
        using var admin = await AdminAsync();

        using var respuesta = await admin.GetAsync($"/reportes/ingresos/csv?{Rango}");
        var bytes = await respuesta.Content.ReadAsByteArrayAsync(Ct);
        var lineas = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        var pantalla = await admin.GetHtmlAsync($"/reportes/ingresos?{Rango}");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("text/csv; charset=utf-8", respuesta.Content.Headers.ContentType!.ToString());
        Assert.Equal("ingresos_2026-10-07.csv", respuesta.Content.Headers.ContentDisposition!.FileName?.Trim('"'));
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        Assert.Equal("Nivel;Evento;Zona;FechaEvento;Boletos;Ingresos;Cancelado", lineas[0]);
        Assert.Contains("Evento;Sinfónica;;2026-10-12 20:00;3;48000;No", lineas);
        Assert.Contains("Total;;;;5;88000;", lineas);
        Assert.Contains("TotalCancelados;;;;2;16000;", lineas);
        Assert.Contains("₡88.000", pantalla, StringComparison.Ordinal);
        Assert.Contains("₡16.000", pantalla, StringComparison.Ordinal);
        Assert.Contains($"href=\"/reportes/ingresos/csv?{Rango.Replace("&", "&amp;", StringComparison.Ordinal)}\"", pantalla, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/reportes/ocupacion/csv?estado=todos", "ocupacion_2026-10-07.csv")]
    [InlineData("/reportes/ventas-por-categoria/csv?" + Rango, "ventas-por-categoria_2026-10-07.csv")]
    public async Task OtrosCsv_NombreYTipo(string url, string nombre)
    {
        using var admin = await AdminAsync();

        using var respuesta = await admin.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(nombre, respuesta.Content.Headers.ContentDisposition!.FileName?.Trim('"'));
    }

    [Theory]
    [InlineData("/reportes/ocupacion")]
    [InlineData("/reportes/ingresos")]
    [InlineData("/reportes/ventas-por-categoria")]
    public async Task Pantallas_CarganParaElAdministrador(string url)
    {
        using var admin = await AdminAsync();

        using var respuesta = await admin.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [Fact]
    public async Task RangoInvertido_MensajeEnPantallaYCsvVuelveAlReporte()
    {
        using var admin = await AdminAsync();

        var html = await admin.GetHtmlAsync("/reportes/ingresos?desde=2026-10-05&hasta=2026-10-01");
        using var csv = await admin.GetAsync("/reportes/ingresos/csv?desde=2026-10-05&hasta=2026-10-01");

        Assert.Contains("La fecha inicial no puede ser posterior a la final", html, StringComparison.Ordinal);
        Assert.True(ClientePruebas.RedirigeA(csv, "/reportes/ingresos"));
    }

    [Theory]
    [InlineData("/reportes/ingresos/csv")]
    [InlineData("/reportes/ocupacion")]
    public async Task Cliente_AccesoDenegado(string url)
    {
        using var cliente = _datos.Fabrica.CrearCliente();
        var correo = $"cliente-{Guid.NewGuid():N}@pruebas.test";
        await _datos.Fabrica.CrearUsuarioAsync(correo);
        await cliente.IniciarSesionAsync(correo);

        using var respuesta = await cliente.GetAsync(url);

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/cuenta/acceso-denegado"));
    }

    [Fact]
    public async Task Visitante_AlLogin()
    {
        using var visitante = _datos.Fabrica.CrearCliente();

        using var respuesta = await visitante.GetAsync("/reportes/ventas-por-categoria/csv");

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/cuenta/iniciar-sesion"));
    }

    private async Task<ClientePruebas> AdminAsync()
    {
        var admin = _datos.Fabrica.CrearCliente();
        await admin.IniciarSesionAsync(FabricaAplicacionPruebas.CorreoAdmin);
        return admin;
    }
}
