using EventosCostaRica.Application.Cartelera;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Persistencia;

/// <summary>Búsqueda y filtro por categoría de la cartelera (spec 004 US2).</summary>
public sealed class CarteleraFiltrosPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();
    private int _conciertoId;
    private int _deportesId;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        (_conciertoId, _deportesId) = await _fabrica.ConContextoAsync(async c =>
        {
            var concierto = await DatosEventos.CategoriaAsync(c, "Concierto");
            var teatro = await DatosEventos.CategoriaAsync(c, "Teatro");
            var deportes = await DatosEventos.CategoriaAsync(c, "Deportes");
            await DatosEventos.CategoriaAsync(c, "Familiar");
            await DatosEventos.EventoAsync(c, concierto, "Sinfónica Nacional", 5, lugar: "Teatro Nacional");
            await DatosEventos.EventoAsync(c, concierto, "Rock en el Estadio", 6, lugar: "Estadio Nacional");
            await DatosEventos.EventoAsync(c, teatro, "La Casa de Bernarda", 7, lugar: "Teatro Melico Salazar");
            await DatosEventos.EventoAsync(c, concierto, "100% Salsa_Brava", 8, lugar: "Palacio de los Deportes");
            await DatosEventos.EventoAsync(c, deportes, "Clásico pasado", -1, lugar: "Estadio Nacional");
            return (concierto.Id, deportes.Id);
        });
    }

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Theory]
    [InlineData("SINFONICA", "Sinfónica Nacional")]
    [InlineData("melico", "La Casa de Bernarda")]
    [InlineData("estádio", "Rock en el Estadio")]
    [InlineData("100%", "100% Salsa_Brava")]
    [InlineData("a_b", "100% Salsa_Brava")]
    public async Task Texto_SinTildesNiMayusculasEnNombreOLugar(string texto, string esperado)
    {
        var cartelera = await ObtenerAsync(new FiltroCarteleraDto { Texto = texto });

        Assert.Equal([esperado], cartelera.Eventos.Elementos.Select(e => e.Nombre));
    }

    [Fact]
    public async Task Texto_ComodinesNoCoincidenConTodo()
    {
        var cartelera = await ObtenerAsync(new FiltroCarteleraDto { Texto = "%" });

        Assert.Equal(["100% Salsa_Brava"], cartelera.Eventos.Elementos.Select(e => e.Nombre));
    }

    [Fact]
    public async Task Texto_SeRecortaA100Caracteres()
    {
        var cartelera = await ObtenerAsync(new FiltroCarteleraDto { Texto = "nacional" + new string('x', 200) });

        Assert.Equal(100, cartelera.Filtro.Texto!.Length);
        Assert.Empty(cartelera.Eventos.Elementos);
    }

    [Fact]
    public async Task PorCategoria()
    {
        var cartelera = await ObtenerAsync(new FiltroCarteleraDto { CategoriaId = _conciertoId });

        Assert.Equal(["Sinfónica Nacional", "Rock en el Estadio", "100% Salsa_Brava"], cartelera.Eventos.Elementos.Select(e => e.Nombre));
    }

    [Fact]
    public async Task TextoYCategoriaCombinados()
    {
        var cartelera = await ObtenerAsync(new FiltroCarteleraDto { Texto = "nacional", CategoriaId = _conciertoId });

        Assert.Equal(["Sinfónica Nacional", "Rock en el Estadio"], cartelera.Eventos.Elementos.Select(e => e.Nombre));
    }

    [Fact]
    public async Task CategoriaSinEventosProximos_DevuelveVacio()
    {
        var cartelera = await ObtenerAsync(new FiltroCarteleraDto { CategoriaId = _deportesId });

        Assert.Empty(cartelera.Eventos.Elementos);
        Assert.True(cartelera.Filtro.TieneFiltros);
    }

    [Fact]
    public async Task Selector_SoloCategoriasConEventosProximos()
    {
        var cartelera = await ObtenerAsync(new FiltroCarteleraDto());

        Assert.Equal(["Concierto", "Teatro"], cartelera.Categorias.Select(c => c.Nombre));
    }

    private async Task<CarteleraDto> ObtenerAsync(FiltroCarteleraDto filtro)
    {
        await using var scope = _fabrica.Services.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<IServicioCartelera>();
        return (await servicio.ObtenerCarteleraAsync(filtro, Ct)).Dato!;
    }
}
