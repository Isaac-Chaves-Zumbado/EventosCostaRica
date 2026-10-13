using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Compras;
using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.Domain.Usuarios;
using EventosCostaRica.UnitTests.Domain;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace EventosCostaRica.UnitTests.Application;

/// <summary>Dobles y helpers comunes de las pruebas de <see cref="ServicioCompras"/>.</summary>
public abstract class ServicioComprasBase
{
    protected static readonly Guid Comprador = Guid.NewGuid();

    protected ServicioComprasBase(DateTimeOffset? ahoraUtc = null)
    {
        var (reloj, _) = Utilidades.CrearReloj(ahoraUtc);
        Evento = EventosPrueba.Publicado();
        Eventos.ObtenerConZonasAsync(Evento.Id, false, Arg.Any<CancellationToken>()).Returns(Evento);
        Compras.ObtenerAsientosVendidosAsync(Evento.Id, Arg.Any<CancellationToken>()).Returns(_ => Vendidos);
        Unidad.IniciarTransaccionAsync(Arg.Any<CancellationToken>()).Returns(Transaccion);
        Usuarios.ObtenerPorIdAsync(Comprador, Arg.Any<CancellationToken>())
            .Returns(Usuario.Reconstituir(Comprador, "Ana", "Pérez", "ana@b.cr", RolUsuario.Cliente, true, false, Utilidades.AhoraCostaRica));
        Generador.Generar().Returns("ECR-AAAAAAAA", "ECR-BBBBBBBB", "ECR-CCCCCCCC", "ECR-DDDDDDDD");
        Servicio = new ServicioCompras(
            Eventos,
            Compras,
            Usuarios,
            Unidad,
            Generador,
            Utilidades.CrearMapper(new PerfilMapeoCompras()),
            reloj,
            new SeleccionAsientosDtoValidador(),
            new ConfirmarCompraDtoValidador());
    }

    protected IRepositorioEventos Eventos { get; } = Substitute.For<IRepositorioEventos>();

    protected IRepositorioCompras Compras { get; } = Substitute.For<IRepositorioCompras>();

    protected IRepositorioUsuarios Usuarios { get; } = Substitute.For<IRepositorioUsuarios>();

    protected IUnidadDeTrabajo Unidad { get; } = Substitute.For<IUnidadDeTrabajo>();

    protected ITransaccion Transaccion { get; } = Substitute.For<ITransaccion>();

    protected IGeneradorCodigoCompra Generador { get; } = Substitute.For<IGeneradorCodigoCompra>();

    protected Evento Evento { get; }

    protected HashSet<PosicionAsiento> Vendidos { get; } = [];

    protected ServicioCompras Servicio { get; }

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Confirmación con los precios vigentes (VIP = zona 1, General = zona 2).</summary>
    protected ConfirmarCompraDto Confirmacion(params string[] asientos) => new()
    {
        EventoId = Evento.Id,
        Asientos = [.. asientos],
        PreciosZonaMostrados = new() { [1] = 25_000, [2] = 10_000 },
        TokenCompra = Guid.NewGuid(),
    };

    protected void VenderTodo()
    {
        for (var f = 1; f <= Evento.Filas; f++)
        {
            for (var n = 1; n <= Evento.AsientosPorFila; n++)
            {
                Vendidos.Add(new PosicionAsiento(f, n));
            }
        }
    }
}

public sealed class ServicioComprasMapaPruebas : ServicioComprasBase
{
    [Fact]
    public async Task Mapa_Inexistente_Devuelve404()
    {
        Assert.Equal(404, (await Servicio.ObtenerMapaAsync(99, Ct)).Codigo);
    }

    [Fact]
    public async Task Mapa_ZonasConColorEnOrdenYVendidosComoTexto()
    {
        Vendidos.Add(new PosicionAsiento(2, 3));
        Vendidos.Add(new PosicionAsiento(1, 1));

        var mapa = (await Servicio.ObtenerMapaAsync(Evento.Id, Ct)).Dato!;

        Assert.True(mapa.AdmiteVentas);
        Assert.Null(mapa.Mensaje);
        Assert.Equal(8, mapa.Filas);
        Assert.Equal(10, mapa.AsientosPorFila);
        Assert.Equal(["VIP", "General"], mapa.Zonas.Select(z => z.Nombre));
        Assert.Equal(["primary", "secondary"], mapa.Zonas.Select(z => z.Color));
        Assert.Equal(["A-1", "B-3"], mapa.Vendidos);
    }

    [Fact]
    public async Task Mapa_Agotado_NoAdmiteVentas()
    {
        VenderTodo();

        var mapa = (await Servicio.ObtenerMapaAsync(Evento.Id, Ct)).Dato!;

        Assert.False(mapa.AdmiteVentas);
        Assert.Equal(Compra.MensajeAgotado, mapa.Mensaje);
    }

    [Fact]
    public async Task Mapa_Cancelado_NoDisponible()
    {
        Evento.Eliminar(EventosPrueba.Ahora, 0);

        var mapa = (await Servicio.ObtenerMapaAsync(Evento.Id, Ct)).Dato!;

        Assert.Equal(Compra.MensajeNoDisponible, mapa.Mensaje);
    }

    [Fact]
    public async Task Disponibilidad_DevuelveVendidosYEstado()
    {
        Vendidos.Add(new PosicionAsiento(3, 7));

        var disponibilidad = (await Servicio.ObtenerDisponibilidadAsync(Evento.Id, Ct)).Dato!;

        Assert.True(disponibilidad.AdmiteVentas);
        Assert.Equal(["C-7"], disponibilidad.Vendidos);
        Assert.Equal(404, (await Servicio.ObtenerDisponibilidadAsync(99, Ct)).Codigo);
    }
}

public sealed class ServicioComprasMapaFinalizadoPruebas : ServicioComprasBase
{
    public ServicioComprasMapaFinalizadoPruebas()
        : base(Utilidades.AhoraUtc.AddDays(30))
    {
    }

    [Fact]
    public async Task Mapa_Finalizado_VentaCerrada()
    {
        var mapa = (await Servicio.ObtenerMapaAsync(Evento.Id, Ct)).Dato!;

        Assert.False(mapa.AdmiteVentas);
        Assert.Equal(Compra.MensajeVentaCerrada, mapa.Mensaje);
    }
}

public sealed class ServicioComprasResumenComprobantePruebas : ServicioComprasBase
{
    [Fact]
    public async Task Resumen_LineasZonasPreciosTotalYTokenNuevo()
    {
        var respuesta = await Servicio.PrepararResumenAsync(new SeleccionAsientosDto { EventoId = Evento.Id, Asientos = ["c-2", "A-1", "B-2"] }, Ct);

        var resumen = respuesta.Dato!;
        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal(["A-1", "B-2", "C-2"], resumen.Lineas.Select(l => l.Asiento));
        Assert.Equal(["VIP", "VIP", "General"], resumen.Lineas.Select(l => l.Zona));
        Assert.Equal(3, resumen.Cantidad);
        Assert.Equal(60_000, resumen.Total);
        Assert.Equal(25_000, resumen.PreciosZona[1]);
        Assert.Equal(10_000, resumen.PreciosZona[2]);
        Assert.NotEqual(Guid.Empty, resumen.TokenCompra);
        Assert.Equal(Evento.Nombre, resumen.Nombre);
    }

    [Fact]
    public async Task Resumen_SinAsientos_Devuelve400()
    {
        var respuesta = await Servicio.PrepararResumenAsync(new SeleccionAsientosDto { EventoId = Evento.Id }, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(Compra.MensajeSinAsientos, respuesta.Mensaje);
    }

    [Theory]
    [InlineData("K-11")]
    [InlineData("I-1")]
    public async Task Resumen_AsientoInexistente_Devuelve400(string asiento)
    {
        var respuesta = await Servicio.PrepararResumenAsync(new SeleccionAsientosDto { EventoId = Evento.Id, Asientos = [asiento] }, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal($"El asiento {asiento} no existe en este evento", respuesta.Mensaje);
    }

    [Fact]
    public async Task Resumen_EventoInexistente_Devuelve404()
    {
        Assert.Equal(404, (await Servicio.PrepararResumenAsync(new SeleccionAsientosDto { EventoId = 99, Asientos = ["A-1"] }, Ct)).Codigo);
    }

    [Fact]
    public async Task Resumen_AsientosVendidos_Devuelve409ConLaSeleccionRestante()
    {
        Vendidos.Add(new PosicionAsiento(1, 2));

        var respuesta = await Servicio.PrepararResumenAsync(new SeleccionAsientosDto { EventoId = Evento.Id, Asientos = ["A-1", "A-2"] }, Ct);

        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal(["A-1"], respuesta.Dato!.Conflicto!.SeleccionRestante);
    }

    [Fact]
    public async Task Comprobante_Propio_Devuelve200()
    {
        var comprobante = new ComprobanteDto { Codigo = "ECR-AAAAAAAA" };
        Compras.ObtenerComprobanteAsync("ECR-AAAAAAAA", Comprador, Arg.Any<CancellationToken>()).Returns(comprobante);

        var respuesta = await Servicio.ObtenerComprobanteAsync(Comprador, " ecr-aaaaaaaa ", Ct);

        Assert.Same(comprobante, respuesta.Dato);
    }

    [Fact]
    public async Task Comprobante_InexistenteOAjeno_Devuelve404()
    {
        var respuesta = await Servicio.ObtenerComprobanteAsync(Guid.NewGuid(), "ECR-AAAAAAAA", Ct);

        Assert.Equal(404, respuesta.Codigo);
        Assert.Equal(ServicioCompras.MensajeCompraNoEncontrada, respuesta.Mensaje);
    }
}

public sealed class ServicioComprasConfirmarPruebas : ServicioComprasBase
{
    [Fact]
    public async Task Confirmar_CaminoFeliz_GuardaYConfirmaLaTransaccion()
    {
        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, Confirmacion("A-1", "C-3"), Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("ECR-AAAAAAAA", respuesta.Dato!.Codigo);
        await Compras.Received(1).AgregarAsync(Arg.Is<Compra>(c => c.Total == 35_000 && c.Boletos.Count == 2), Arg.Any<CancellationToken>());
        await Unidad.Received(1).GuardarCambiosAsync(Arg.Any<CancellationToken>());
        await Transaccion.Received(1).ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirmar_TokenYaUsado_DevuelveLaMismaCompraSinCrearOtra()
    {
        var dto = Confirmacion("A-1");
        var previa = Compra.Crear(Evento, Comprador, [new PosicionAsiento(1, 1)], new HashSet<PosicionAsiento>(), "ECR-PREVIA22", dto.TokenCompra, EventosPrueba.Ahora).Valor!;
        Compras.ObtenerPorTokenAsync(Comprador, dto.TokenCompra, Arg.Any<CancellationToken>()).Returns(previa);

        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, dto, Ct);

        Assert.Equal("ECR-PREVIA22", respuesta.Dato!.Codigo);
        await Unidad.DidNotReceive().IniciarTransaccionAsync(Arg.Any<CancellationToken>());
        await Compras.DidNotReceive().AgregarAsync(Arg.Any<Compra>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirmar_SinToken_Devuelve400()
    {
        var dto = Confirmacion("A-1");
        dto.TokenCompra = Guid.Empty;

        Assert.Equal(400, (await Servicio.ConfirmarCompraAsync(Comprador, dto, Ct)).Codigo);
        await Unidad.DidNotReceive().IniciarTransaccionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirmar_EventoCancelado_Devuelve400SinGuardar()
    {
        Evento.Eliminar(EventosPrueba.Ahora, 0);

        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, Confirmacion("A-1"), Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(Compra.MensajeNoDisponible, respuesta.Mensaje);
        await Transaccion.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirmar_UsuarioInactivo_Devuelve403()
    {
        Usuarios.ObtenerPorIdAsync(Comprador, Arg.Any<CancellationToken>())
            .Returns(Usuario.Reconstituir(Comprador, "Ana", "Pérez", "ana@b.cr", RolUsuario.Cliente, false, false, Utilidades.AhoraCostaRica));

        Assert.Equal(403, (await Servicio.ConfirmarCompraAsync(Comprador, Confirmacion("A-1"), Ct)).Codigo);
        await Compras.DidNotReceive().AgregarAsync(Arg.Any<Compra>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirmar_AsientoFueraDeLaDistribucion_Devuelve400()
    {
        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, Confirmacion("J-1"), Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal("El asiento J-1 no existe en este evento", respuesta.Mensaje);
    }

    [Fact]
    public async Task Confirmar_ColisionDeCodigo_ReintentaConOtroCodigo()
    {
        Unidad.GuardarCambiosAsync(Arg.Any<CancellationToken>()).Returns(
            Task.FromException<int>(new ConflictoUnicidadException("UNIQUE constraint failed: Compras.Codigo")),
            Task.FromResult(1));

        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, Confirmacion("A-1"), Ct);

        Assert.Equal("ECR-BBBBBBBB", respuesta.Dato!.Codigo);
        await Transaccion.Received(1).ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirmar_TresColisionesDeCodigo_Devuelve500()
    {
        Unidad.GuardarCambiosAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConflictoUnicidadException("UNIQUE constraint failed: Compras.Codigo"));

        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, Confirmacion("A-1"), Ct);

        Assert.Equal(500, respuesta.Codigo);
        await Unidad.Received(ServicioCompras.IntentosCodigo).GuardarCambiosAsync(Arg.Any<CancellationToken>());
        await Transaccion.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirmar_BaseOcupada_Devuelve409()
    {
        Unidad.IniciarTransaccionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new BaseDatosOcupadaException());

        Assert.Equal(409, (await Servicio.ConfirmarCompraAsync(Comprador, Confirmacion("A-1"), Ct)).Codigo);
    }
}

public sealed class ServicioComprasConflictoPruebas : ServicioComprasBase
{
    [Fact]
    public async Task AsientosVendidos_Devuelve409ConLosOcupadosYLaSeleccionRestante()
    {
        Vendidos.Add(new PosicionAsiento(2, 4));
        Vendidos.Add(new PosicionAsiento(2, 5));

        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, Confirmacion("B-5", "B-4", "B-6"), Ct);

        var conflicto = respuesta.Dato!.Conflicto!;
        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal("Estos asientos ya no están disponibles: B-4, B-5", respuesta.Mensaje);
        Assert.Equal(TipoConflictoCompra.AsientosNoDisponibles, conflicto.Tipo);
        Assert.Equal(["B-4", "B-5"], conflicto.AsientosNoDisponibles);
        Assert.Equal(["B-6"], conflicto.SeleccionRestante);
        await Compras.DidNotReceive().AgregarAsync(Arg.Any<Compra>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PrecioCambiado_Devuelve409ConElResumenRecalculado()
    {
        var dto = Confirmacion("A-1", "C-1");
        dto.PreciosZonaMostrados[1] = 20_000;

        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, dto, Ct);

        var conflicto = respuesta.Dato!.Conflicto!;
        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal(ServicioCompras.MensajePreciosCambiados, respuesta.Mensaje);
        Assert.Equal(TipoConflictoCompra.PreciosCambiados, conflicto.Tipo);
        Assert.Equal(35_000, conflicto.ResumenActualizado!.Total);
        Assert.Equal(dto.TokenCompra, conflicto.ResumenActualizado.TokenCompra);
        await Compras.DidNotReceive().AgregarAsync(Arg.Any<Compra>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ConflictoDeAsientos_TienePrioridadSobreElDePrecio()
    {
        Vendidos.Add(new PosicionAsiento(1, 1));
        var dto = Confirmacion("A-1", "C-1");
        dto.PreciosZonaMostrados[1] = 1;

        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, dto, Ct);

        Assert.Equal(TipoConflictoCompra.AsientosNoDisponibles, respuesta.Dato!.Conflicto!.Tipo);
    }

    [Fact]
    public async Task ViolacionDelIndiceDeBoletos_SeTraduceA409()
    {
        Unidad.GuardarCambiosAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            Vendidos.Add(new PosicionAsiento(1, 1));
            return Task.FromException<int>(new ConflictoUnicidadException("UNIQUE constraint failed: Boletos.EventoId, Boletos.Fila, Boletos.Numero"));
        });

        var respuesta = await Servicio.ConfirmarCompraAsync(Comprador, Confirmacion("A-1", "A-2"), Ct);

        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal(["A-1"], respuesta.Dato!.Conflicto!.AsientosNoDisponibles);
        Assert.Equal(["A-2"], respuesta.Dato.Conflicto.SeleccionRestante);
    }
}
