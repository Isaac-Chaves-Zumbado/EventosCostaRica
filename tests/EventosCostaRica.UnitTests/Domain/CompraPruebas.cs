using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.UnitTests.Domain;

public sealed class PosicionAsientoPruebas
{
    [Theory]
    [InlineData("A-1", 1, 1)]
    [InlineData("J-10", 10, 10)]
    [InlineData(" b-4 ", 2, 4)]
    public void Parsear_Valido(string texto, int fila, int numero)
    {
        var resultado = PosicionAsiento.Parsear(texto);

        Assert.True(resultado.EsCorrecto);
        Assert.Equal(new PosicionAsiento(fila, numero), resultado.Valor);
    }

    [Theory]
    [InlineData("K-1")]
    [InlineData("A-0")]
    [InlineData("A-11")]
    [InlineData("A1")]
    [InlineData("AA-1")]
    [InlineData("A--1")]
    [InlineData("A-+1")]
    [InlineData("basura")]
    [InlineData("")]
    [InlineData(null)]
    public void Parsear_Invalido(string? texto)
    {
        var resultado = PosicionAsiento.Parsear(texto);

        Assert.False(resultado.EsCorrecto);
        Assert.StartsWith("El asiento", resultado.Mensaje, StringComparison.Ordinal);
    }

    [Fact]
    public void ToString_LetraGuionNumero()
    {
        Assert.Equal("B-4", new PosicionAsiento(2, 4).ToString());
        Assert.Equal("J-10", new PosicionAsiento(10, 10).ToString());
    }
}

public sealed class CompraPruebas
{
    private static readonly Guid Comprador = Guid.NewGuid();
    private static readonly HashSet<PosicionAsiento> SinVentas = [];

    [Fact]
    public void Crear_AsignaZonaYPrecioSegunLaFila()
    {
        var evento = EventosPrueba.Publicado();

        var compra = Crear(evento, [new(3, 5), new(1, 1), new(2, 10)]).Valor!;

        Assert.Equal(["A-1", "B-10", "C-5"], compra.Boletos.Select(b => b.Asiento.ToString()));
        Assert.Equal([1, 1, 2], compra.Boletos.Select(b => b.ZonaId));
        Assert.Equal([25_000, 25_000, 10_000], compra.Boletos.Select(b => b.PrecioPagado));
        Assert.Equal(60_000, compra.Total);
        Assert.All(compra.Boletos, b => Assert.Equal(evento.Id, b.EventoId));
        Assert.Equal("ECR-ABCDEFGH", compra.Codigo);
        Assert.Equal(EventosPrueba.Ahora, compra.FechaCompra);
    }

    [Fact]
    public void Crear_SinAsientos()
    {
        Assert.Equal(Compra.MensajeSinAsientos, Crear(EventosPrueba.Publicado(), []).Mensaje);
    }

    [Fact]
    public void Crear_AsientoRepetido()
    {
        Assert.Equal(Compra.MensajeRepetido, Crear(EventosPrueba.Publicado(), [new(1, 1), new(1, 1)]).Mensaje);
    }

    [Theory]
    [InlineData(9, 1, "I-1")]
    [InlineData(1, 11, "A-11")]
    public void Crear_AsientoFueraDeLaDistribucion(int fila, int numero, string texto)
    {
        var resultado = Crear(EventosPrueba.Publicado(), [new(fila, numero)]);

        Assert.Equal($"El asiento {texto} no existe en este evento", resultado.Mensaje);
    }

    [Fact]
    public void Crear_AsientosVendidos_ListaLosOcupados()
    {
        var resultado = Crear(EventosPrueba.Publicado(), [new(2, 5), new(2, 4), new(3, 1)], [new(2, 4), new(2, 5)]);

        Assert.Equal("Estos asientos ya no están disponibles: B-4, B-5", resultado.Mensaje);
    }

    [Fact]
    public void Crear_EventoEnBorrador_NoDisponible()
    {
        Assert.Equal(Compra.MensajeNoDisponible, Crear(EventosPrueba.Borrador(), [new(1, 1)]).Mensaje);
    }

    [Fact]
    public void Crear_EventoCancelado_NoDisponible()
    {
        var evento = EventosPrueba.Publicado();
        evento.Eliminar(EventosPrueba.Ahora, 1);

        Assert.Equal(Compra.MensajeNoDisponible, Crear(evento, [new(1, 1)]).Mensaje);
    }

    [Fact]
    public void Crear_EventoIniciado_VentaCerrada()
    {
        var evento = EventosPrueba.Publicado();

        var resultado = Compra.Crear(evento, Comprador, [new(1, 1)], SinVentas, "ECR-ABCDEFGH", Guid.NewGuid(), evento.FechaInicio);

        Assert.Equal(Compra.MensajeVentaCerrada, resultado.Mensaje);
    }

    [Fact]
    public void Crear_EventoAgotado()
    {
        var evento = EventosPrueba.Publicado();
        var todos = Enumerable.Range(1, evento.Filas)
            .SelectMany(f => Enumerable.Range(1, evento.AsientosPorFila).Select(n => new PosicionAsiento(f, n)))
            .ToHashSet();

        Assert.Equal(Compra.MensajeAgotado, Crear(evento, [new(1, 1)], todos).Mensaje);
    }

    private static global::EventosCostaRica.Domain.Comun.Resultado<Compra> Crear(
        Evento evento,
        PosicionAsiento[] asientos,
        HashSet<PosicionAsiento>? vendidos = null) =>
        Compra.Crear(evento, Comprador, asientos, vendidos ?? SinVentas, "ECR-ABCDEFGH", Guid.NewGuid(), EventosPrueba.Ahora);
}
