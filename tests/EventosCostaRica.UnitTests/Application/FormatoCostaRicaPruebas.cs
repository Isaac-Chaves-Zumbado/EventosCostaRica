using EventosCostaRica.Application.Comun;

namespace EventosCostaRica.UnitTests.Application;

public sealed class FormatoCostaRicaPruebas
{
    [Theory]
    [InlineData(2026, 11, 14, 20, 0, "sáb 14/11/2026, 8:00 p. m.")]
    [InlineData(2026, 11, 15, 12, 0, "dom 15/11/2026, 12:00 p. m.")]
    [InlineData(2026, 11, 16, 0, 5, "lun 16/11/2026, 12:05 a. m.")]
    [InlineData(2026, 10, 7, 9, 30, "mié 07/10/2026, 9:30 a. m.")]
    public void Fecha_FormatoCostaRica(int anio, int mes, int dia, int hora, int minuto, string esperado)
    {
        Assert.Equal(esperado, FormatoCostaRica.Fecha(new DateTime(anio, mes, dia, hora, minuto, 0)));
    }

    [Fact]
    public void FechaCorta_DiaMesAnio()
    {
        Assert.Equal("14/11/2026", FormatoCostaRica.FechaCorta(new DateTime(2026, 11, 14, 20, 0, 0)));
    }

    [Theory]
    [InlineData(0, "₡0")]
    [InlineData(5_000, "₡5.000")]
    [InlineData(25_000, "₡25.000")]
    [InlineData(5_000_000, "₡5.000.000")]
    public void Colones_SeparadorDeMilesConPunto(long monto, string esperado)
    {
        Assert.Equal(esperado, FormatoCostaRica.Colones(monto));
    }

    [Theory]
    [InlineData(45.5, "45,5 %")]
    [InlineData(0, "0,0 %")]
    [InlineData(100, "100,0 %")]
    public void Porcentaje_UnDecimalConComa(double valor, string esperado)
    {
        Assert.Equal(esperado, FormatoCostaRica.Porcentaje((decimal)valor));
    }
}
