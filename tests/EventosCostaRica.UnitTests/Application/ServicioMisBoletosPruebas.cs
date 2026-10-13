using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.MisBoletos;
using EventosCostaRica.Domain.Eventos;
using NSubstitute;

namespace EventosCostaRica.UnitTests.Application;

public sealed class ServicioMisBoletosPruebas
{
    private static readonly DateTime Ahora = Utilidades.AhoraCostaRica;
    private static readonly DateTime Futura = Ahora.AddDays(3);
    private static readonly DateTime Pasada = Ahora.AddDays(-3);

    private readonly IRepositorioMisBoletos _repositorio = Substitute.For<IRepositorioMisBoletos>();
    private readonly ServicioMisBoletos _servicio;
    private readonly Guid _usuario = Guid.NewGuid();

    public ServicioMisBoletosPruebas()
    {
        var (reloj, _) = Utilidades.CrearReloj();
        _servicio = new ServicioMisBoletos(_repositorio, reloj, new FiltroMisBoletosDtoValidador());
        _repositorio.ListarAsync(Arg.Any<Guid>(), Arg.Any<PestanaMisBoletos>(), Arg.Any<int>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new ResultadoPaginado<EventoConBoletosDto>([], 1, FiltroMisBoletosDto.TamanoPagina, 0));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(EstadoAdministradoEvento.Cancelado, true, true, EstadoEventoComprado.EventoCancelado)]
    [InlineData(EstadoAdministradoEvento.Cancelado, false, false, EstadoEventoComprado.EventoCancelado)]
    [InlineData(EstadoAdministradoEvento.Publicado, false, true, EstadoEventoComprado.Finalizado)]
    [InlineData(EstadoAdministradoEvento.Publicado, true, true, EstadoEventoComprado.Reprogramado)]
    [InlineData(EstadoAdministradoEvento.Publicado, true, false, EstadoEventoComprado.Vigente)]
    public void Precedencia_CanceladoFinalizadoReprogramadoVigente(EstadoAdministradoEvento administrado, bool futuro, bool reprogramado, EstadoEventoComprado esperado)
    {
        Assert.Equal(esperado, ServicioMisBoletos.CalcularEstado(administrado, futuro ? Futura : Pasada, reprogramado, Ahora));
    }

    [Fact]
    public async Task CalculaElEstadoDeCadaEvento()
    {
        var evento = new EventoConBoletosDto { EstadoAdministrado = EstadoAdministradoEvento.Publicado, FechaInicio = Futura, Reprogramado = true };
        _repositorio.ListarAsync(_usuario, PestanaMisBoletos.Proximos, 1, Ahora, Arg.Any<CancellationToken>())
            .Returns(new ResultadoPaginado<EventoConBoletosDto>([evento], 1, 10, 1));

        var respuesta = await _servicio.ObtenerAsync(_usuario, new FiltroMisBoletosDto(), Ct);

        Assert.Equal(EstadoEventoComprado.Reprogramado, respuesta.Dato!.Eventos.Elementos[0].Estado);
        Assert.True(respuesta.Dato.TieneCompras);
        await _repositorio.DidNotReceive().TieneComprasAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PestanaVacia_ConsultaSiTieneCompras()
    {
        _repositorio.TieneComprasAsync(_usuario, Arg.Any<CancellationToken>()).Returns(true);

        var respuesta = await _servicio.ObtenerAsync(_usuario, new FiltroMisBoletosDto { Pestana = PestanaMisBoletos.Pasados }, Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.True(respuesta.Dato!.TieneCompras);
        Assert.Equal(PestanaMisBoletos.Pasados, respuesta.Dato.Pestana);
    }

    [Theory]
    [InlineData(0, PestanaMisBoletos.Pasados)]
    [InlineData(1, (PestanaMisBoletos)9)]
    public async Task FiltroInvalido_400ConProximosPagina1(int pagina, PestanaMisBoletos pestana)
    {
        var respuesta = await _servicio.ObtenerAsync(_usuario, new FiltroMisBoletosDto { Pagina = pagina, Pestana = pestana }, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(PestanaMisBoletos.Proximos, respuesta.Dato!.Pestana);
        await _repositorio.Received(1).ListarAsync(_usuario, PestanaMisBoletos.Proximos, 1, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }
}
