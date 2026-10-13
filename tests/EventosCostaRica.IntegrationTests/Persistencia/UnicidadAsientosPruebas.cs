using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.IntegrationTests.Persistencia;

/// <summary>Prueba obligatoria (constitución III/IV): la base impide vender dos veces el mismo asiento.</summary>
public sealed class UnicidadAsientosPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();
    private Guid _compradorId;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() =>
        _compradorId = (await _fabrica.CrearUsuarioAsync("unicidad@pruebas.test")).Id;

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Fact]
    public async Task MismoAsientoEnElMismoEvento_ViolaElIndiceUnico()
    {
        await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Concierto");
            var evento = await DatosEventos.EventoAsync(c, categoria, "Único");
            c.Compras.Add(Comprar(evento, "ECR-AAAAAAAA"));
            await c.SaveChangesAsync(Ct);

            // Se omite la validación de dominio (vendidos vacío) para que actúe la base.
            c.Compras.Add(Comprar(evento, "ECR-BBBBBBBB"));
            var error = await Assert.ThrowsAsync<DbUpdateException>(() => c.SaveChangesAsync(Ct));
            Assert.Contains("Boletos.EventoId, Boletos.Fila, Boletos.Numero", error.InnerException!.Message, StringComparison.Ordinal);
            return 0;
        });

        Assert.Equal(1, await _fabrica.ConContextoAsync(c => c.Boletos.CountAsync(Ct)));
    }

    [Fact]
    public async Task MismoAsientoEnOtroEvento_SePermite()
    {
        var boletos = await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Teatro");
            var primero = await DatosEventos.EventoAsync(c, categoria, "Primero");
            var segundo = await DatosEventos.EventoAsync(c, categoria, "Segundo");
            c.Compras.Add(Comprar(primero, "ECR-CCCCCCCC"));
            c.Compras.Add(Comprar(segundo, "ECR-DDDDDDDD"));
            await c.SaveChangesAsync(Ct);
            return await c.Boletos.CountAsync(b => b.Fila == 1 && b.Numero == 1, Ct);
        });

        Assert.Equal(2, boletos);
    }

    [Fact]
    public async Task CodigoRepetido_ViolaElIndiceUnico()
    {
        await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Danza");
            var evento = await DatosEventos.EventoAsync(c, categoria, "Códigos");
            c.Compras.Add(Comprar(evento, "ECR-EEEEEEEE", fila: 1));
            await c.SaveChangesAsync(Ct);
            c.Compras.Add(Comprar(evento, "ECR-EEEEEEEE", fila: 2));
            var error = await Assert.ThrowsAsync<DbUpdateException>(() => c.SaveChangesAsync(Ct));
            Assert.Contains("Compras.Codigo", error.InnerException!.Message, StringComparison.Ordinal);
            return 0;
        });
    }

    private Compra Comprar(Evento evento, string codigo, int fila = 1) =>
        Compra.Crear(evento, _compradorId, [new PosicionAsiento(fila, 1)], new HashSet<PosicionAsiento>(), codigo, Guid.NewGuid(), DatosEventos.Ahora).Valor!;
}
