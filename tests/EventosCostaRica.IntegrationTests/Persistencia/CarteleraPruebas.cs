using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Cartelera;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EventosCostaRica.IntegrationTests.Persistencia;

/// <summary>Cartelera pública: qué eventos aparecen, orden, paginación y agotados (spec 004 US1).</summary>
public sealed class CarteleraPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();
    private readonly VentasSimuladas _ventas = new();
    private int _agotadoId;

    public CarteleraPruebas()
    {
        _fabrica.ServiciosAdicionales = s => s.Replace(ServiceDescriptor.Singleton<IConsultaVentas>(_ventas));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _agotadoId = await _fabrica.ConContextoAsync(async c =>
        {
            var teatro = await DatosEventos.CategoriaAsync(c, "Teatro");
            await DatosEventos.EventoAsync(c, teatro, "Borrador", 3, publicar: false);
            await DatosEventos.EventoAsync(c, teatro, "Pasado", -2);
            var cancelado = await DatosEventos.EventoAsync(c, teatro, "Cancelado", 4);
            cancelado.Eliminar(DatosEventos.Ahora, 0);
            var eliminado = await DatosEventos.EventoAsync(c, teatro, "Eliminado", 4, publicar: false);
            eliminado.Eliminar(DatosEventos.Ahora, 0);
            await c.SaveChangesAsync(Ct);

            var agotado = await DatosEventos.EventoAsync(c, teatro, "Agotado", 2);
            for (var i = 1; i <= 13; i++)
            {
                await DatosEventos.EventoAsync(c, teatro, $"Función {i:00}", 10 + i);
            }

            return agotado.Id;
        });
        _ventas.PorEvento[_agotadoId] = 20;
    }

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Fact]
    public async Task SoloPublicadosFuturos_OrdenadosPorFecha()
    {
        var primera = await ListarAsync(new FiltroCarteleraDto());
        var segunda = await ListarAsync(new FiltroCarteleraDto { Pagina = 2 });
        var nombres = primera.Elementos.Concat(segunda.Elementos).Select(e => e.Nombre).ToList();

        Assert.Equal(14, primera.TotalElementos);
        Assert.Equal(["Agotado", .. Enumerable.Range(1, 13).Select(i => $"Función {i:00}")], nombres);
        Assert.DoesNotContain("Borrador", nombres);
        Assert.DoesNotContain("Pasado", nombres);
        Assert.DoesNotContain("Cancelado", nombres);
        Assert.DoesNotContain("Eliminado", nombres);
    }

    [Fact]
    public async Task PaginaDe12_YFueraDeRangoSeAjusta()
    {
        var primera = await ListarAsync(new FiltroCarteleraDto());
        var fuera = await ListarAsync(new FiltroCarteleraDto { Pagina = 99 });

        Assert.Equal(12, primera.Elementos.Count);
        Assert.Equal(2, fuera.Pagina);
        Assert.Equal(2, fuera.Elementos.Count);
    }

    [Fact]
    public async Task IncluyeAgotados_ConPrecioDesdeYCategoria()
    {
        var primera = await ListarAsync(new FiltroCarteleraDto());

        var agotado = Assert.Single(primera.Elementos, e => e.Agotado);
        Assert.Equal(_agotadoId, agotado.Id);
        Assert.Equal(8_000, agotado.PrecioDesde);
        Assert.Equal("Teatro", agotado.Categoria);
        Assert.All(primera.Elementos.Where(e => e.Id != _agotadoId), e => Assert.False(e.Agotado));
    }

    [Fact]
    public async Task EventoQueEmpiezaAhora_YaNoAparece()
    {
        await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await c.Categorias.FirstAsync(Ct);
            return await DatosEventos.EventoAsync(c, categoria, "Mañana", 1);
        });

        var conMañana = await ListarAsync(new FiltroCarteleraDto());
        await using var scope = _fabrica.Services.CreateAsyncScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IRepositorioCartelera>();
        var alInicio = await repositorio.ListarProximosAsync(new FiltroCarteleraDto(), DatosEventos.Ahora.Date.AddDays(1).AddHours(20), Ct);

        Assert.Contains(conMañana.Elementos, e => e.Nombre == "Mañana");
        Assert.DoesNotContain(alInicio.Elementos, e => e.Nombre == "Mañana");
    }

    private async Task<ResultadoPaginado<EventoTarjetaDto>> ListarAsync(FiltroCarteleraDto filtro)
    {
        await using var scope = _fabrica.Services.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<IServicioCartelera>();
        return (await servicio.ObtenerCarteleraAsync(filtro, Ct)).Dato!.Eventos;
    }
}
