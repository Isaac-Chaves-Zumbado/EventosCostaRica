using EventosCostaRica.Domain.Comun;

namespace EventosCostaRica.UnitTests.Domain;

public sealed class NormalizadorTextoPruebas
{
    [Theory]
    [InlineData("José Ñandú ", "jose nandu")]
    [InlineData("  ÁRBOL ", "arbol")]
    [InlineData("Teatro Nacional", "teatro nacional")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void Normalizar_QuitaTildesMayusculasYEspacios(string? entrada, string esperado) =>
        Assert.Equal(esperado, NormalizadorTexto.Normalizar(entrada));

    [Fact]
    public void PatronContiene_EscapaComodines() =>
        Assert.Equal("%50\\% \\_off%", NormalizadorTexto.PatronContiene("50% _OFF"));
}
