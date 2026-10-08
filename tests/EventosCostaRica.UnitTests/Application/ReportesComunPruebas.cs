using System.Text;
using EventosCostaRica.Application.Reportes;

namespace EventosCostaRica.UnitTests.Application;

public sealed class RangoFechasPruebas
{
    private static readonly DateOnly Hoy = new(2026, 10, 7);

    [Fact]
    public void SinFechas_Ultimos30DiasContandoHoy()
    {
        var rango = RangoFechas.Resolver(new FiltroRangoFechasDto(), Hoy);

        Assert.Equal(new DateOnly(2026, 9, 8), rango.Desde);
        Assert.Equal(Hoy, rango.Hasta);
        Assert.Null(rango.Aviso);
    }

    [Fact]
    public void AmbasFechasInclusivas()
    {
        var rango = RangoFechas.Resolver(new FiltroRangoFechasDto { Desde = new(2026, 10, 1), Hasta = new(2026, 10, 3) }, Hoy);

        Assert.Equal(new DateTime(2026, 10, 1, 0, 0, 0), rango.Inicio);
        Assert.Equal(new DateTime(2026, 10, 4, 0, 0, 0), rango.FinExclusivo);
        Assert.True(rango.EsValido);
    }

    [Fact]
    public void SoloDesde_HastaEsHoy()
    {
        var rango = RangoFechas.Resolver(new FiltroRangoFechasDto { Desde = new(2026, 1, 1) }, Hoy);

        Assert.Equal(Hoy, rango.Hasta);
    }

    [Fact]
    public void MasDe366Dias_Aviso()
    {
        var largo = RangoFechas.Resolver(new FiltroRangoFechasDto { Desde = new(2025, 10, 6), Hasta = Hoy }, Hoy);
        var justo = RangoFechas.Resolver(new FiltroRangoFechasDto { Desde = new(2025, 10, 7), Hasta = Hoy }, Hoy);

        Assert.Equal(RangoFechas.MensajeRangoLargo, largo.Aviso);
        Assert.Null(justo.Aviso);
    }

    [Fact]
    public void DesdePosteriorAHasta_Invalido()
    {
        var filtro = new FiltroRangoFechasDto { Desde = new(2026, 10, 5), Hasta = new(2026, 10, 1) };

        Assert.False(RangoFechas.Resolver(filtro, Hoy).EsValido);
        Assert.Equal(RangoFechas.MensajeInvertido, new FiltroRangoFechasDtoValidador().Validate(filtro).Errors.Single().ErrorMessage);
    }
}

public sealed class PorcentajesPruebas
{
    [Theory]
    [InlineData(5, 11, 45.5)]
    [InlineData(1, 3, 33.3)]
    [InlineData(2, 3, 66.7)]
    [InlineData(1, 8, 12.5)]
    [InlineData(1, 16, 6.3)]
    [InlineData(10, 10, 100)]
    [InlineData(0, 0, 0)]
    [InlineData(5, 0, 0)]
    public void Calcular_UnDecimalRedondeoComercial(long parte, long total, double esperado)
    {
        Assert.Equal((decimal)esperado, Porcentajes.Calcular(parte, total));
    }
}

public sealed class EscritorCsvPruebas
{
    [Fact]
    public void Bom_SeparadorPuntoYComa_YFinDeLineaCrLf()
    {
        var bytes = new EscritorCsv().Encabezados("A", "B").Fila(1, 2).ObtenerBytes();

        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        Assert.Equal("A;B\r\n1;2\r\n", Texto(bytes));
    }

    [Theory]
    [InlineData("Concierto; edición 2026", "\"Concierto; edición 2026\"")]
    [InlineData("Dice \"hola\"", "\"Dice \"\"hola\"\"\"")]
    [InlineData("Línea\nnueva", "\"Línea\nnueva\"")]
    [InlineData("Sin cambios", "Sin cambios")]
    public void CamposConCaracteresEspeciales_EntreComillas(string valor, string esperado)
    {
        Assert.Equal(esperado + "\r\n", Texto(new EscritorCsv().Fila(valor).ObtenerBytes()));
    }

    [Theory]
    [InlineData("=SUMA(A1)", "'=SUMA(A1)")]
    [InlineData("+50", "'+50")]
    [InlineData("-10", "'-10")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("\tx", "'\tx")]
    public void InyeccionDeFormulas_SePrefijaConApostrofo(string valor, string esperado)
    {
        Assert.Equal(esperado + "\r\n", Texto(new EscritorCsv().Fila(valor).ObtenerBytes()));
    }

    [Fact]
    public void Formatos_EnteroDecimalFechaYBooleano()
    {
        var linea = Texto(new EscritorCsv()
            .Fila(25000, 210000L, 45.5m, 100m, new DateOnly(2026, 11, 14), new DateTime(2026, 11, 14, 20, 0, 0), true, false, null)
            .ObtenerBytes());

        Assert.Equal("25000;210000;45,5;100,0;2026-11-14;2026-11-14 20:00;Sí;No;\r\n", linea);
    }

    [Fact]
    public void SinFilas_SoloEncabezados()
    {
        Assert.Equal("Nivel;Evento\r\n", Texto(new EscritorCsv().Encabezados("Nivel", "Evento").ObtenerBytes()));
    }

    private static string Texto(byte[] bytes) => Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
}
