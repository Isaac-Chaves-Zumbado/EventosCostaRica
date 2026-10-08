using System.Diagnostics;
using System.Net;
using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.IntegrationTests.Infraestructura;

namespace EventosCostaRica.IntegrationTests.Persistencia;

/// <summary>SC-001: con 100 eventos y 10.000 boletos en SQLite de archivo, cada reporte responde en menos de 3 s.</summary>
public sealed class ReportesRendimientoPruebas : IAsyncLifetime
{
    private readonly FabricaArchivoPruebas _fabrica = new();

    public async ValueTask InitializeAsync()
    {
        var comprador = (await _fabrica.CrearUsuarioAsync("masivo@pruebas.test")).Id;
        await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Concierto");
            var creacion = DatosEventos.Ahora.AddDays(-30);
            var asientos = Enumerable.Range(1, 10).SelectMany(f => Enumerable.Range(1, 10).Select(n => new PosicionAsiento(f, n))).ToList();
            for (var i = 0; i < 100; i++)
            {
                var evento = Evento.Crear(
                    new DatosEvento($"Evento {i:000}", "Descripción", DatosEventos.Ahora.Date.AddDays(1 + i).AddHours(20), "Estadio"),
                    categoria,
                    new DistribucionEvento(10, 10, [new DefinicionZona(null, "VIP", 1, 2, 25_000), new DefinicionZona(null, "General", 3, 10, 10_000)]),
                    creacion).Valor!;
                evento.AsignarBanner("uploads/eventos/prueba.png");
                Assert.True(evento.Publicar(creacion).EsCorrecto);
                c.Eventos.Add(evento);
                await c.SaveChangesAsync(TestContext.Current.CancellationToken);
                var compra = Compra.Crear(evento, comprador, asientos, new HashSet<PosicionAsiento>(), $"ECR-{i:00000000}", Guid.NewGuid(), DatosEventos.Ahora.AddDays(-(i % 20))).Valor!;
                c.Compras.Add(compra);
            }

            return await c.SaveChangesAsync(TestContext.Current.CancellationToken);
        });
    }

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Theory]
    [InlineData("/reportes/ocupacion?estado=todos")]
    [InlineData("/reportes/ingresos")]
    [InlineData("/reportes/ventas-por-categoria")]
    [InlineData("/reportes/ingresos/csv")]
    public async Task CadaReporte_MenosDe3Segundos(string url)
    {
        using var admin = _fabrica.CrearCliente();
        await admin.IniciarSesionAsync(FabricaAplicacionPruebas.CorreoAdmin);

        var cronometro = Stopwatch.StartNew();
        using var respuesta = await admin.GetAsync(url);
        cronometro.Stop();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.True(cronometro.Elapsed < TimeSpan.FromSeconds(3), $"Tardó {cronometro.ElapsedMilliseconds} ms");
    }
}
