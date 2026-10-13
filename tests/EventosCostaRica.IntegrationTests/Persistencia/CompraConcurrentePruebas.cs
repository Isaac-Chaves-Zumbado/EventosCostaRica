using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Compras;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Persistencia;

/// <summary>
/// Prueba obligatoria (constitución IV, SC-002): 10 confirmaciones simultáneas del mismo asiento sobre
/// SQLite en archivo producen exactamente un boleto y nueve conflictos.
/// </summary>
public sealed class CompraConcurrentePruebas
{
    private const int Compradores = 10;

    [Fact]
    public async Task DiezCompradoresMismoAsiento_SoloUnoLoObtiene()
    {
        await using var fabrica = new FabricaArchivoPruebas();
        var ct = TestContext.Current.CancellationToken;
        var (eventoId, precios) = await fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Concierto");
            var evento = await DatosEventos.EventoAsync(c, categoria, "Concurrido");
            return (evento.Id, evento.Zonas.ToDictionary(z => z.Id, z => z.Precio));
        });
        var compradores = new List<Guid>();
        for (var i = 0; i < Compradores; i++)
        {
            compradores.Add((await fabrica.CrearUsuarioAsync($"concurrente{i}@pruebas.test")).Id);
        }

        var respuestas = await Task.WhenAll(compradores.Select(id => Task.Run(() => ConfirmarAsync(fabrica, id, eventoId, precios), ct)));

        Assert.Single(respuestas, r => r.Codigo == CodigosRespuesta.Exito);
        var conflictos = respuestas.Where(r => r.Codigo == CodigosRespuesta.Conflicto).ToList();
        Assert.Equal(Compradores - 1, conflictos.Count);
        Assert.All(conflictos, r =>
        {
            Assert.Equal(TipoConflictoCompra.AsientosNoDisponibles, r.Dato!.Conflicto!.Tipo);
            Assert.Equal(["A-1"], r.Dato.Conflicto.AsientosNoDisponibles);
        });
        Assert.Equal(1, await fabrica.ConContextoAsync(c => c.Boletos.CountAsync(b => b.EventoId == eventoId, ct)));
        Assert.Equal(1, await fabrica.ConContextoAsync(c => c.Compras.CountAsync(x => x.EventoId == eventoId, ct)));
    }

    private static async Task<Respuesta<CompraConfirmadaDto>> ConfirmarAsync(FabricaArchivoPruebas fabrica, Guid compradorId, int eventoId, Dictionary<int, int> precios)
    {
        await using var scope = fabrica.Services.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<IServicioCompras>();
        var dto = new ConfirmarCompraDto
        {
            EventoId = eventoId,
            Asientos = ["A-1"],
            PreciosZonaMostrados = precios,
            TokenCompra = Guid.NewGuid(),
        };
        return await servicio.ConfirmarCompraAsync(compradorId, dto, TestContext.Current.CancellationToken);
    }
}
