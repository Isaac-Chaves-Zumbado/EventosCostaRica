using EventosCostaRica.Infrastructure.Compras;

namespace EventosCostaRica.IntegrationTests.Infraestructura;

/// <summary>
/// Generador de códigos de compra (spec 005 T010). Está aquí y no en UnitTests porque la implementación
/// es interna de Infrastructure, que solo expone sus internos a este proyecto.
/// </summary>
public sealed class GeneradorCodigoCompraPruebas
{
    [Fact]
    public void Formato_ECRMas8SimbolosSinAmbiguos()
    {
        var generador = new GeneradorCodigoCompra();

        for (var i = 0; i < 1_000; i++)
        {
            Assert.Matches("^ECR-[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{8}$", generador.Generar());
        }
    }

    [Fact]
    public void SinRepetidosEn10000Codigos()
    {
        var generador = new GeneradorCodigoCompra();

        var codigos = Enumerable.Range(0, 10_000).Select(_ => generador.Generar()).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(10_000, codigos.Count);
    }
}
