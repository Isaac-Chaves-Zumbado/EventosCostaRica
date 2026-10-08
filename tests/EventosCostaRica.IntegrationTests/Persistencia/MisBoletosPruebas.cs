using EventosCostaRica.Application.MisBoletos;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Persistencia;

/// <summary>Consulta de Mis boletos: agrupación, privacidad, pestañas y paginación (spec 006).</summary>
public sealed class MisBoletosPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();
    private Guid _ana;
    private Guid _beto;
    private int _rockId;
    private int _canceladoId;
    private int _pasadoId;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _ana = (await _fabrica.CrearUsuarioAsync("ana@pruebas.test")).Id;
        _beto = (await _fabrica.CrearUsuarioAsync("beto@pruebas.test")).Id;
        await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Concierto");
            var rock = await DatosEventos.EventoAsync(c, categoria, "Rock", 3);
            await DatosEventos.CompraAsync(c, rock, _ana, "B-2", "B-1");
            await DatosEventos.CompraAsync(c, rock, _ana, "A-1");
            await DatosEventos.CompraAsync(c, rock, _beto, "C-1");
            _rockId = rock.Id;

            var jazz = await DatosEventos.EventoAsync(c, categoria, "Jazz", 2);
            await DatosEventos.CompraAsync(c, jazz, _ana, "D-5");

            var cancelado = await DatosEventos.EventoAsync(c, categoria, "Cancelado", 6);
            await DatosEventos.CompraAsync(c, cancelado, _ana, "A-2");
            cancelado.Eliminar(DatosEventos.Ahora, 1);

            var pasado = await DatosEventos.EventoAsync(c, categoria, "Pasado", -5);
            await DatosEventos.CompraAsync(c, pasado, _ana, "A-3");
            var masViejo = await DatosEventos.EventoAsync(c, categoria, "Más viejo", -20);
            await DatosEventos.CompraAsync(c, masViejo, _ana, "A-4");

            var soloBeto = await DatosEventos.EventoAsync(c, categoria, "Solo Beto", 4);
            await DatosEventos.CompraAsync(c, soloBeto, _beto, "A-1");
            await c.SaveChangesAsync(Ct);
            _canceladoId = cancelado.Id;
            _pasadoId = pasado.Id;
            return 0;
        });
    }

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Fact]
    public async Task DosComprasDelMismoEvento_UnaTarjetaConTodosLosAsientos()
    {
        var rock = (await ObtenerAsync(_ana)).Eventos.Elementos.Single(e => e.EventoId == _rockId);

        Assert.Equal(["A-1", "B-1", "B-2"], rock.Boletos.Select(b => b.Asiento));
        Assert.Equal(3, rock.CantidadBoletos);
        Assert.Equal(2, rock.Compras.Count);
        Assert.Equal(["VIP", "General", "General"], rock.Boletos.Select(b => b.Zona));
        Assert.Equal([20_000, 8_000, 8_000], rock.Boletos.Select(b => b.PrecioPagado));
    }

    [Fact]
    public async Task SoloAparecenLasComprasDelUsuario()
    {
        var ana = await ObtenerAsync(_ana);
        var beto = await ObtenerAsync(_beto);

        Assert.DoesNotContain(ana.Eventos.Elementos, e => e.Nombre == "Solo Beto");
        Assert.DoesNotContain(ana.Eventos.Elementos.SelectMany(e => e.Boletos), b => b.Asiento == "C-1");
        Assert.Equal(["C-1"], beto.Eventos.Elementos.Single(e => e.EventoId == _rockId).Boletos.Select(b => b.Asiento));
    }

    [Fact]
    public async Task Proximos_OrdenAscendenteIncluyeCanceladosFuturos()
    {
        var proximos = await ObtenerAsync(_ana);

        Assert.Equal(["Jazz", "Rock", "Cancelado"], proximos.Eventos.Elementos.Select(e => e.Nombre));
        var cancelado = proximos.Eventos.Elementos.Single(e => e.EventoId == _canceladoId);
        Assert.Equal(EstadoEventoComprado.EventoCancelado, cancelado.Estado);
        Assert.Equal(EstadoEventoComprado.Vigente, proximos.Eventos.Elementos[0].Estado);
    }

    [Fact]
    public async Task Pasados_OrdenDescendenteYFinalizados()
    {
        var pasados = await ObtenerAsync(_ana, PestanaMisBoletos.Pasados);

        Assert.Equal(["Pasado", "Más viejo"], pasados.Eventos.Elementos.Select(e => e.Nombre));
        Assert.All(pasados.Eventos.Elementos, e => Assert.Equal(EstadoEventoComprado.Finalizado, e.Estado));
    }

    [Fact]
    public async Task PrecioPagadoIntactoTrasCambiarElPrecioDeLaZona()
    {
        await _fabrica.ConContextoAsync(async c =>
        {
            var zona = c.Zonas.Single(z => z.EventoId == _rockId && z.Nombre == "VIP");
            zona.CambiarPrecio(99_000);
            return await c.SaveChangesAsync(Ct);
        });

        var rock = (await ObtenerAsync(_ana)).Eventos.Elementos.Single(e => e.EventoId == _rockId);

        Assert.Equal(20_000, rock.Boletos.Single(b => b.Asiento == "A-1").PrecioPagado);
    }

    [Fact]
    public async Task AlLlegarLaHora_PasaDeProximosAPasados()
    {
        _fabrica.Tiempo.Advance(TimeSpan.FromDays(2) + TimeSpan.FromHours(8) + TimeSpan.FromMinutes(1));

        var proximos = await ObtenerAsync(_ana);
        var pasados = await ObtenerAsync(_ana, PestanaMisBoletos.Pasados);

        Assert.DoesNotContain(proximos.Eventos.Elementos, e => e.Nombre == "Jazz");
        Assert.Equal("Jazz", pasados.Eventos.Elementos[0].Nombre);
    }

    [Fact]
    public async Task PaginaDe10Eventos_NoDeBoletos()
    {
        var carla = (await _fabrica.CrearUsuarioAsync("carla@pruebas.test")).Id;
        await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Teatro");
            for (var i = 0; i < 12; i++)
            {
                var evento = await DatosEventos.EventoAsync(c, categoria, $"Función {i:00}", 10 + i);
                await DatosEventos.CompraAsync(c, evento, carla, "A-1", "A-2", "B-1");
            }

            return 0;
        });

        var primera = await ObtenerAsync(carla);
        var segunda = await ObtenerAsync(carla, pagina: 2);

        Assert.Equal(12, primera.Eventos.TotalElementos);
        Assert.Equal(10, primera.Eventos.Elementos.Count);
        Assert.Equal(2, segunda.Eventos.Elementos.Count);
        Assert.All(primera.Eventos.Elementos, e => Assert.Equal(3, e.CantidadBoletos));
    }

    [Fact]
    public async Task UsuarioNuevo_SinCompras()
    {
        var nuevo = (await _fabrica.CrearUsuarioAsync("nuevo@pruebas.test")).Id;

        var resultado = await ObtenerAsync(nuevo);

        Assert.False(resultado.TieneCompras);
        Assert.Empty(resultado.Eventos.Elementos);
    }

    [Fact]
    public async Task SoloPasados_TieneComprasAunqueProximosEsteVacio()
    {
        var diego = (await _fabrica.CrearUsuarioAsync("diego@pruebas.test")).Id;
        await _fabrica.ConContextoAsync(async c =>
        {
            var pasado = await c.Eventos.FindAsync([_pasadoId], Ct);
            await c.Entry(pasado!).Collection(e => e.Zonas).LoadAsync(Ct);
            await DatosEventos.CompraAsync(c, pasado!, diego, "D-1");
            return 0;
        });

        var proximos = await ObtenerAsync(diego);

        Assert.True(proximos.TieneCompras);
        Assert.Empty(proximos.Eventos.Elementos);
    }

    private async Task<MisBoletosDto> ObtenerAsync(Guid usuario, PestanaMisBoletos pestana = PestanaMisBoletos.Proximos, int pagina = 1)
    {
        await using var scope = _fabrica.Services.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<IServicioMisBoletos>();
        return (await servicio.ObtenerAsync(usuario, new FiltroMisBoletosDto { Pestana = pestana, Pagina = pagina }, Ct)).Dato!;
    }
}
