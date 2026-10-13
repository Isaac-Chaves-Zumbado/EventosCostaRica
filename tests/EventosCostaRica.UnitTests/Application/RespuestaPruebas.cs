using EventosCostaRica.Application.Comun;

namespace EventosCostaRica.UnitTests.Application;

public sealed class RespuestaPruebas
{
    [Fact]
    public void Exito_DevuelveCodigo200YDato()
    {
        var respuesta = Respuesta<int>.Exito(5, "listo");

        Assert.True(respuesta.EsCorrecto);
        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal(5, respuesta.Dato);
        Assert.Equal("listo", respuesta.Mensaje);
        Assert.Empty(respuesta.Errores);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(409)]
    [InlineData(500)]
    public void Fabricas_DeError_UsanElCodigoEstandar(int codigo)
    {
        var respuesta = codigo switch
        {
            400 => Respuesta<string>.Validacion("v"),
            401 => Respuesta<string>.NoAutorizado("n"),
            403 => Respuesta<string>.Prohibido("p"),
            404 => Respuesta<string>.NoEncontrado("e"),
            409 => Respuesta<string>.Conflicto("c"),
            _ => Respuesta<string>.Error("x"),
        };

        Assert.False(respuesta.EsCorrecto);
        Assert.Equal(codigo, respuesta.Codigo);
        Assert.Null(respuesta.Dato);
    }

    [Fact]
    public void Validacion_ConservaErroresPorCampo()
    {
        var errores = new Dictionary<string, string[]> { ["Correo"] = ["requerido"] };

        var respuesta = Respuesta<bool>.Validacion("Revisa", errores);

        Assert.Equal(["requerido"], respuesta.Errores["Correo"]);
    }

    [Fact]
    public void Conflicto_PuedeLlevarDatoDelConflicto()
    {
        var respuesta = Respuesta<string>.Conflicto("choque", "B-4");

        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal("B-4", respuesta.Dato);
    }

    [Theory]
    [InlineData(0, 25, 10, 1)]
    [InlineData(1, 25, 10, 1)]
    [InlineData(3, 25, 10, 3)]
    [InlineData(999, 25, 10, 3)]
    [InlineData(5, 0, 10, 1)]
    public void AjustarPagina_DevuelveUnaPaginaValida(int pedida, int total, int tamano, int esperada) =>
        Assert.Equal(esperada, ResultadoPaginado<int>.AjustarPagina(pedida, total, tamano));

    [Fact]
    public void TotalPaginas_EsAlMenosUno() =>
        Assert.Equal(1, new ResultadoPaginado<int>([], 1, 10, 0).TotalPaginas);

    [Fact]
    public void RelojCostaRica_ConvierteUtcAHoraLocal()
    {
        var (reloj, _) = Utilidades.CrearReloj();

        Assert.Equal(Utilidades.AhoraCostaRica, reloj.AhoraCostaRica());
        Assert.Equal(DateOnly.FromDateTime(Utilidades.AhoraCostaRica), reloj.HoyCostaRica());
    }
}
