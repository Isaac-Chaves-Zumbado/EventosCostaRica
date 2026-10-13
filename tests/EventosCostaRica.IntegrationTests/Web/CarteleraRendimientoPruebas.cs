using System.Diagnostics;
using System.Net;
using EventosCostaRica.IntegrationTests.Infraestructura;

namespace EventosCostaRica.IntegrationTests.Web;

/// <summary>SC-002: con 100 eventos la cartelera y el detalle responden en menos de 2 s.</summary>
public sealed class CarteleraRendimientoPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();
    private int _ultimoId;

    public async ValueTask InitializeAsync()
    {
        _ultimoId = await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Concierto");
            var id = 0;
            for (var i = 0; i < 100; i++)
            {
                id = (await DatosEventos.EventoAsync(c, categoria, $"Evento {i:000}", 1 + i, lugar: $"Lugar {i % 7}")).Id;
            }

            return id;
        });
    }

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Theory]
    [InlineData("/")]
    [InlineData("/?texto=lugar%203&pagina=2")]
    [InlineData("detalle")]
    public async Task RespondeEnMenosDe2Segundos(string ruta)
    {
        using var visitante = _fabrica.CrearCliente();
        var url = ruta == "detalle" ? $"/eventos/{_ultimoId}" : ruta;
        using (await visitante.GetAsync(url))
        {
            // Calentamiento: compilación de vistas y consultas.
        }

        var cronometro = Stopwatch.StartNew();
        using var respuesta = await visitante.GetAsync(url);
        cronometro.Stop();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.True(cronometro.Elapsed < TimeSpan.FromSeconds(2), $"Tardó {cronometro.ElapsedMilliseconds} ms");
    }
}
