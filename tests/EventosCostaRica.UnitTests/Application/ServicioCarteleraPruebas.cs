using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Cartelera;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Eventos;
using NSubstitute;

namespace EventosCostaRica.UnitTests.Application;

public sealed class ServicioCarteleraPruebas
{
    private readonly IRepositorioCartelera _repositorio = Substitute.For<IRepositorioCartelera>();
    private readonly ServicioCartelera _servicio;

    public ServicioCarteleraPruebas()
    {
        var (reloj, _) = Utilidades.CrearReloj();
        _repositorio.ListarProximosAsync(Arg.Any<FiltroCarteleraDto>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new ResultadoPaginado<EventoTarjetaDto>([], 1, FiltroCarteleraDto.TamanoPagina, 0));
        _repositorio.ListarCategoriasConEventosProximosAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([]);
        _servicio = new ServicioCartelera(_repositorio, reloj, new FiltroCarteleraDtoValidador());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SinEventos_Devuelve200ConListaVacia()
    {
        var respuesta = await _servicio.ObtenerCarteleraAsync(new FiltroCarteleraDto(), Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Empty(respuesta.Dato!.Eventos.Elementos);
    }

    [Fact]
    public async Task ConsultaConLaHoraDeCostaRica()
    {
        await _servicio.ObtenerCarteleraAsync(new FiltroCarteleraDto(), Ct);

        await _repositorio.Received(1).ListarProximosAsync(Arg.Any<FiltroCarteleraDto>(), Utilidades.AhoraCostaRica, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, 0)]
    [InlineData(-3, -1)]
    public async Task FiltroInvalido_Devuelve400ConLaCarteleraSinFiltros(int pagina, int? categoriaId)
    {
        var respuesta = await _servicio.ObtenerCarteleraAsync(new FiltroCarteleraDto { Texto = "rock", Pagina = pagina, CategoriaId = categoriaId }, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(ServicioCartelera.MensajeFiltroInvalido, respuesta.Mensaje);
        Assert.NotNull(respuesta.Dato);
        Assert.False(respuesta.Dato.Filtro.TieneFiltros);
        await _repositorio.Received(1).ListarProximosAsync(
            Arg.Is<FiltroCarteleraDto>(f => f.Texto == null && f.CategoriaId == null && f.Pagina == 1), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Texto_SeRecortaA100YSinEspaciosSobrantes()
    {
        var largo = "  " + new string('a', 150) + "  ";

        var respuesta = await _servicio.ObtenerCarteleraAsync(new FiltroCarteleraDto { Texto = largo }, Ct);

        Assert.Equal(100, respuesta.Dato!.Filtro.Texto!.Length);
    }

    [Fact]
    public async Task TextoEnBlanco_SeIgnora()
    {
        var respuesta = await _servicio.ObtenerCarteleraAsync(new FiltroCarteleraDto { Texto = "   " }, Ct);

        Assert.Null(respuesta.Dato!.Filtro.Texto);
        Assert.False(respuesta.Dato.Filtro.TieneFiltros);
    }
}

public sealed class ServicioCarteleraDetallePruebas
{
    private readonly IRepositorioCartelera _repositorio = Substitute.For<IRepositorioCartelera>();
    private readonly ServicioCartelera _servicio;

    public ServicioCarteleraDetallePruebas()
    {
        var (reloj, _) = Utilidades.CrearReloj();
        _servicio = new ServicioCartelera(_repositorio, reloj, new FiltroCarteleraDtoValidador());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InexistenteOEliminado_Devuelve404ParaTodos(bool esAdministrador)
    {
        _repositorio.ObtenerDetalleAsync(7, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns((EventoDetallePublicoDto?)null);

        var respuesta = await _servicio.ObtenerDetalleAsync(7, esAdministrador, Ct);

        Assert.Equal(404, respuesta.Codigo);
        Assert.Equal(ServicioCartelera.MensajeNoDisponible, respuesta.Mensaje);
    }

    [Fact]
    public async Task Borrador_Devuelve404AlPublico()
    {
        Detalle(EstadoEvento.Borrador);

        Assert.Equal(404, (await _servicio.ObtenerDetalleAsync(1, false, Ct)).Codigo);
    }

    [Fact]
    public async Task Borrador_EsVistaPreviaParaElAdministrador()
    {
        Detalle(EstadoEvento.Borrador);

        var respuesta = await _servicio.ObtenerDetalleAsync(1, true, Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.True(respuesta.Dato!.EsVistaPrevia);
        Assert.False(respuesta.Dato.AdmiteVentas);
    }

    [Theory]
    [InlineData(EstadoEvento.Cancelado)]
    [InlineData(EstadoEvento.Finalizado)]
    [InlineData(EstadoEvento.Agotado)]
    public async Task SinVentaAbierta_Devuelve200SinCompra(EstadoEvento estado)
    {
        Detalle(estado);

        var respuesta = await _servicio.ObtenerDetalleAsync(1, false, Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.False(respuesta.Dato!.AdmiteVentas);
        Assert.False(respuesta.Dato.EsVistaPrevia);
    }

    [Fact]
    public async Task PublicadoAbierto_AdmiteVentas()
    {
        Detalle(EstadoEvento.Publicado);

        var respuesta = await _servicio.ObtenerDetalleAsync(1, false, Ct);

        Assert.True(respuesta.Dato!.AdmiteVentas);
    }

    private void Detalle(EstadoEvento estado) =>
        _repositorio.ObtenerDetalleAsync(1, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new EventoDetallePublicoDto { Id = 1, Nombre = "Evento", Estado = estado });
}
