using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.UnitTests.Domain;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace EventosCostaRica.UnitTests.Application;

public sealed class ServicioAdministracionEventosPruebas
{
    private readonly IRepositorioEventos _eventos = Substitute.For<IRepositorioEventos>();
    private readonly IRepositorioCategorias _categorias = Substitute.For<IRepositorioCategorias>();
    private readonly IConsultaVentas _ventas = Substitute.For<IConsultaVentas>();
    private readonly IAlmacenamientoArchivos _archivos = Substitute.For<IAlmacenamientoArchivos>();
    private readonly IUnidadDeTrabajo _unidad = Substitute.For<IUnidadDeTrabajo>();
    private readonly ITransaccion _transaccion = Substitute.For<ITransaccion>();
    private readonly IServicioCategorias _servicioCategorias = Substitute.For<IServicioCategorias>();
    private readonly ServicioAdministracionEventos _servicio;
    private readonly Categoria _categoria = EventosPrueba.Categoria();

    public ServicioAdministracionEventosPruebas()
    {
        var (reloj, _) = Utilidades.CrearReloj();
        _unidad.IniciarTransaccionAsync(Arg.Any<CancellationToken>()).Returns(_transaccion);
        _categorias.ObtenerPorIdAsync(1, Arg.Any<CancellationToken>()).Returns(_categoria);
        _servicioCategorias.ListarParaEventoAsync(Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(Respuesta<IReadOnlyList<CategoriaDto>>.Exito([]));
        _servicio = new ServicioAdministracionEventos(
            _eventos,
            _categorias,
            _ventas,
            _archivos,
            _unidad,
            _servicioCategorias,
            Utilidades.CrearMapper(new PerfilMapeoEventos()),
            reloj,
            new EventoFormularioDtoValidador(),
            new FiltroEventosAdminDtoValidador());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---- Crear (US1)

    [Fact]
    public async Task Crear_FormularioInvalido_Devuelve400()
    {
        var dto = Formulario();
        dto.Zonas.Clear();

        Assert.Equal(400, (await _servicio.CrearAsync(dto, null, Ct)).Codigo);
    }

    [Fact]
    public async Task Crear_ReglaDeDominio_Devuelve400()
    {
        var dto = Formulario();
        dto.Zonas[1].FilaInicial = 4;

        var respuesta = await _servicio.CrearAsync(dto, null, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal("La fila C no pertenece a ninguna zona", respuesta.Mensaje);
    }

    [Fact]
    public async Task Crear_NombreRepetidoEnLaFecha_Devuelve409()
    {
        _eventos.ExisteNombreEnFechaAsync(Arg.Any<string>(), Arg.Any<DateOnly>(), null, Arg.Any<CancellationToken>()).Returns(true);

        var respuesta = await _servicio.CrearAsync(Formulario(), null, Ct);

        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal(ServicioAdministracionEventos.MensajeNombreRepetido, respuesta.Mensaje);
    }

    [Fact]
    public async Task Crear_BannerInvalido_Devuelve400SinGuardar()
    {
        _archivos.GuardarBannerAsync(Arg.Any<ArchivoDto>(), Arg.Any<CancellationToken>())
            .Returns(Resultado<string>.Error("El banner debe ser JPG, PNG o WEBP de máximo 2 MB"));

        var respuesta = await _servicio.CrearAsync(Formulario(), Archivo(), Ct);

        Assert.Equal(400, respuesta.Codigo);
        await _eventos.DidNotReceiveWithAnyArgs().AgregarAsync(default!, Ct);
    }

    [Fact]
    public async Task Crear_Valido_Devuelve200EnBorrador()
    {
        var respuesta = await _servicio.CrearAsync(Formulario(), null, Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("Evento creado", respuesta.Mensaje);
        await _eventos.Received(1).AgregarAsync(Arg.Is<Evento>(e => e.EstadoAdministrado == EstadoAdministradoEvento.Borrador), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_ChoqueDeUnicidadEnLaBase_Devuelve409YBorraElBanner()
    {
        _archivos.GuardarBannerAsync(Arg.Any<ArchivoDto>(), Arg.Any<CancellationToken>()).Returns(Resultado<string>.Exito("uploads/eventos/nuevo.png"));
        _unidad.GuardarCambiosAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new ConflictoUnicidadException());

        var respuesta = await _servicio.CrearAsync(Formulario(), Archivo(), Ct);

        Assert.Equal(409, respuesta.Codigo);
        await _archivos.Received(1).EliminarAsync("uploads/eventos/nuevo.png", Arg.Any<CancellationToken>());
    }

    // ---- Publicar / despublicar (US2)

    [Fact]
    public async Task Publicar_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.PublicarAsync(99, Ct)).Codigo);

    [Fact]
    public async Task Publicar_SinBanner_Devuelve400()
    {
        Registrar(EventosPrueba.Borrador());

        var respuesta = await _servicio.PublicarAsync(7, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal("Agrega un banner antes de publicar", respuesta.Mensaje);
    }

    [Fact]
    public async Task Publicar_ConBanner_Devuelve200()
    {
        var evento = Registrar(EventosPrueba.Borrador());
        evento.AsignarBanner("uploads/eventos/a.png");

        var respuesta = await _servicio.PublicarAsync(7, Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("Evento publicado", respuesta.Mensaje);
    }

    [Fact]
    public async Task Despublicar_ConVentas_Devuelve400()
    {
        Registrar(EventosPrueba.Publicado());
        _ventas.ContarBoletosAsync(7, Arg.Any<CancellationToken>()).Returns(2);

        Assert.Equal(400, (await _servicio.DespublicarAsync(7, Ct)).Codigo);
    }

    [Fact]
    public async Task Despublicar_SinVentas_Devuelve200()
    {
        Registrar(EventosPrueba.Publicado());

        Assert.Equal(200, (await _servicio.DespublicarAsync(7, Ct)).Codigo);
    }

    [Fact]
    public async Task Despublicar_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.DespublicarAsync(99, Ct)).Codigo);

    // ---- Consultar (US3)

    [Fact]
    public async Task Listar_FiltroInvalido_Devuelve400() =>
        Assert.Equal(400, (await _servicio.ListarAsync(new FiltroEventosAdminDto { Pagina = 0 }, Ct)).Codigo);

    [Fact]
    public async Task Listar_Vacio_Devuelve200()
    {
        _eventos.ListarAdminAsync(Arg.Any<FiltroEventosAdminDto>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new ResultadoPaginado<EventoAdminListadoDto>([], 1, 10, 0));

        var respuesta = await _servicio.ListarAsync(new FiltroEventosAdminDto(), Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Empty(respuesta.Dato!.Elementos);
    }

    [Fact]
    public async Task ObtenerDetalle_Inexistente_Devuelve404()
    {
        var respuesta = await _servicio.ObtenerDetalleAsync(99, Ct);

        Assert.Equal(404, respuesta.Codigo);
        Assert.Equal(ServicioAdministracionEventos.MensajeNoEncontrado, respuesta.Mensaje);
    }

    [Fact]
    public async Task ObtenerDetalle_Existente_Devuelve200()
    {
        _eventos.ObtenerDetalleAdminAsync(7, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(new EventoAdminDetalleDto { Id = 7 });

        Assert.Equal(200, (await _servicio.ObtenerDetalleAsync(7, Ct)).Codigo);
    }

    // ---- Editar (US4)

    [Fact]
    public async Task Editar_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.EditarAsync(99, Formulario(), null, Ct)).Codigo);

    [Fact]
    public async Task Editar_NombreRepetido_Devuelve409SinConfirmar()
    {
        Registrar(EventosPrueba.Borrador());
        _eventos.ExisteNombreEnFechaAsync(Arg.Any<string>(), Arg.Any<DateOnly>(), 7, Arg.Any<CancellationToken>()).Returns(true);

        var respuesta = await _servicio.EditarAsync(7, Formulario(), null, Ct);

        Assert.Equal(409, respuesta.Codigo);
        await _transaccion.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Editar_ConBannerNuevo_EliminaElAnteriorTrasConfirmar()
    {
        var evento = Registrar(EventosPrueba.Borrador());
        evento.AsignarBanner("uploads/eventos/viejo.png");
        _archivos.GuardarBannerAsync(Arg.Any<ArchivoDto>(), Arg.Any<CancellationToken>()).Returns(Resultado<string>.Exito("uploads/eventos/nuevo.png"));

        var respuesta = await _servicio.EditarAsync(7, Formulario(), Archivo(), Ct);

        Assert.Equal(200, respuesta.Codigo);
        Received.InOrder(() =>
        {
            _transaccion.ConfirmarAsync(Arg.Any<CancellationToken>());
            _archivos.EliminarAsync("uploads/eventos/viejo.png", Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Editar_ErrorAlGuardar_EliminaElBannerNuevo()
    {
        Registrar(EventosPrueba.Borrador());
        _archivos.GuardarBannerAsync(Arg.Any<ArchivoDto>(), Arg.Any<CancellationToken>()).Returns(Resultado<string>.Exito("uploads/eventos/nuevo.png"));
        _unidad.GuardarCambiosAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new ConflictoUnicidadException());

        var respuesta = await _servicio.EditarAsync(7, Formulario(), Archivo(), Ct);

        Assert.Equal(409, respuesta.Codigo);
        await _archivos.Received(1).EliminarAsync("uploads/eventos/nuevo.png", Arg.Any<CancellationToken>());
        await _transaccion.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Editar_ConVentasCambiandoDistribucion_Devuelve400()
    {
        Registrar(EventosPrueba.Publicado());
        _ventas.ContarBoletosAsync(7, Arg.Any<CancellationToken>()).Returns(5);
        var dto = Formulario();
        dto.Filas = 10;
        dto.Zonas[1].FilaFinal = 10;

        var respuesta = await _servicio.EditarAsync(7, dto, null, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(Evento.MensajeDistribucionBloqueada, respuesta.Mensaje);
    }

    // ---- Eliminar / restaurar (US5)

    [Fact]
    public async Task Impacto_PublicadoConVentas_IndicaCancelacionYBoletos()
    {
        Registrar(EventosPrueba.Publicado());
        _ventas.ContarBoletosAsync(7, Arg.Any<CancellationToken>()).Returns(37);

        var respuesta = await _servicio.ObtenerImpactoEliminacionAsync(7, Ct);

        Assert.Equal(AccionEliminacion.Cancelar, respuesta.Dato!.Accion);
        Assert.Equal(37, respuesta.Dato.BoletosAfectados);
    }

    [Fact]
    public async Task Impacto_Borrador_IndicaEliminacion()
    {
        Registrar(EventosPrueba.Borrador());

        Assert.Equal(AccionEliminacion.EliminarBorrador, (await _servicio.ObtenerImpactoEliminacionAsync(7, Ct)).Dato!.Accion);
    }

    [Fact]
    public async Task Impacto_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.ObtenerImpactoEliminacionAsync(99, Ct)).Codigo);

    [Fact]
    public async Task Eliminar_Borrador_DiceEliminado()
    {
        Registrar(EventosPrueba.Borrador());

        Assert.Equal("Evento eliminado", (await _servicio.EliminarAsync(7, Ct)).Mensaje);
    }

    [Fact]
    public async Task Eliminar_Publicado_DiceCancelado()
    {
        Registrar(EventosPrueba.Publicado());

        Assert.Equal("Evento cancelado", (await _servicio.EliminarAsync(7, Ct)).Mensaje);
    }

    [Fact]
    public async Task Eliminar_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.EliminarAsync(99, Ct)).Codigo);

    [Fact]
    public async Task Restaurar_NombreRepetido_Devuelve409()
    {
        var evento = EventosPrueba.Borrador();
        evento.Eliminar(EventosPrueba.Ahora, 0);
        _eventos.ObtenerConZonasAsync(7, true, Arg.Any<CancellationToken>()).Returns(evento);
        _eventos.ExisteNombreEnFechaAsync(Arg.Any<string>(), Arg.Any<DateOnly>(), 7, Arg.Any<CancellationToken>()).Returns(true);

        Assert.Equal(409, (await _servicio.RestaurarAsync(7, Ct)).Codigo);
        Assert.True(evento.Eliminado);
    }

    [Fact]
    public async Task Restaurar_NoEliminado_Devuelve400()
    {
        _eventos.ObtenerConZonasAsync(7, true, Arg.Any<CancellationToken>()).Returns(EventosPrueba.Borrador());

        Assert.Equal(400, (await _servicio.RestaurarAsync(7, Ct)).Codigo);
    }

    [Fact]
    public async Task Restaurar_Valido_Devuelve200()
    {
        var evento = EventosPrueba.Borrador();
        evento.Eliminar(EventosPrueba.Ahora, 0);
        _eventos.ObtenerConZonasAsync(7, true, Arg.Any<CancellationToken>()).Returns(evento);

        var respuesta = await _servicio.RestaurarAsync(7, Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("Evento restaurado", respuesta.Mensaje);
    }

    [Fact]
    public async Task Restaurar_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.RestaurarAsync(99, Ct)).Codigo);

    private Evento Registrar(Evento evento)
    {
        _eventos.ObtenerConZonasAsync(7, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(evento);
        return evento;
    }

    private static ArchivoDto Archivo() => new(new MemoryStream([1, 2, 3]), "banner.png", "image/png", 3);

    private static EventoFormularioDto Formulario() => new()
    {
        Nombre = "Concierto de prueba",
        Descripcion = "Descripción",
        FechaInicio = EventosPrueba.Futura,
        Lugar = "Teatro Nacional",
        CategoriaId = 1,
        Filas = 8,
        AsientosPorFila = 10,
        Zonas =
        [
            new ZonaFormularioDto { Nombre = "VIP", FilaInicial = 1, FilaFinal = 2, Precio = 25_000 },
            new ZonaFormularioDto { Nombre = "General", FilaInicial = 3, FilaFinal = 8, Precio = 10_000 },
        ],
    };
}

public sealed class ServicioCategoriasPruebas
{
    private readonly IRepositorioCategorias _categorias = Substitute.For<IRepositorioCategorias>();
    private readonly IUnidadDeTrabajo _unidad = Substitute.For<IUnidadDeTrabajo>();
    private readonly ServicioCategorias _servicio;

    public ServicioCategoriasPruebas()
    {
        _servicio = new ServicioCategorias(_categorias, _unidad, new CategoriaFormularioDtoValidador());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Crear_NombreExistenteSinTildes_Devuelve409()
    {
        _categorias.ExisteNombreAsync("musica", null, Arg.Any<CancellationToken>()).Returns(true);

        var respuesta = await _servicio.CrearAsync(new CategoriaFormularioDto { Nombre = "MÚSICA" }, Ct);

        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal(ServicioCategorias.MensajeDuplicada, respuesta.Mensaje);
    }

    [Fact]
    public async Task Crear_Valido_Devuelve200() =>
        Assert.Equal(200, (await _servicio.CrearAsync(new CategoriaFormularioDto { Nombre = "Comedia" }, Ct)).Codigo);

    [Fact]
    public async Task Crear_NombreCorto_Devuelve400() =>
        Assert.Equal(400, (await _servicio.CrearAsync(new CategoriaFormularioDto { Nombre = "a" }, Ct)).Codigo);

    [Fact]
    public async Task Renombrar_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.RenombrarAsync(9, new CategoriaFormularioDto { Nombre = "Humor" }, Ct)).Codigo);

    [Fact]
    public async Task Eliminar_ConEventosIncluidosEliminados_Devuelve400()
    {
        _categorias.ObtenerPorIdAsync(1, Arg.Any<CancellationToken>()).Returns(EventosPrueba.Categoria());
        _categorias.ContarEventosAsync(1, Arg.Any<CancellationToken>()).Returns(1);

        var respuesta = await _servicio.EliminarAsync(1, Ct);

        Assert.Equal(400, respuesta.Codigo);
        _categorias.DidNotReceiveWithAnyArgs().Eliminar(default!);
    }

    [Fact]
    public async Task Eliminar_SinEventos_Devuelve200()
    {
        _categorias.ObtenerPorIdAsync(1, Arg.Any<CancellationToken>()).Returns(EventosPrueba.Categoria());

        Assert.Equal(200, (await _servicio.EliminarAsync(1, Ct)).Codigo);
    }

    [Fact]
    public async Task DesactivarYReactivar_Inexistente_Devuelve404()
    {
        Assert.Equal(404, (await _servicio.DesactivarAsync(9, Ct)).Codigo);
        Assert.Equal(404, (await _servicio.ReactivarAsync(9, Ct)).Codigo);
    }

    [Fact]
    public async Task ListarParaEvento_IncluyeLaInactivaActual()
    {
        _categorias.ListarAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new CategoriaDto { Id = 1, Nombre = "Concierto", Activa = true },
            new CategoriaDto { Id = 2, Nombre = "Familiar", Activa = false },
            new CategoriaDto { Id = 3, Nombre = "Teatro", Activa = false },
        ]);

        var respuesta = await _servicio.ListarParaEventoAsync(2, Ct);

        Assert.Equal([1, 2], respuesta.Dato!.Select(c => c.Id));
    }
}
