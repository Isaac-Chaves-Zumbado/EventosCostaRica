using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.UnitTests.Domain;

public sealed class EventoEstadoPruebas
{
    private static readonly DateTime Ahora = EventosPrueba.Ahora;

    [Theory]
    [InlineData(EstadoAdministradoEvento.Borrador, false, 10, 0, EstadoEvento.Borrador)]
    [InlineData(EstadoAdministradoEvento.Publicado, false, 10, 0, EstadoEvento.Publicado)]
    [InlineData(EstadoAdministradoEvento.Publicado, false, 10, 100, EstadoEvento.Agotado)]
    [InlineData(EstadoAdministradoEvento.Publicado, false, -1, 0, EstadoEvento.Finalizado)]
    [InlineData(EstadoAdministradoEvento.Publicado, false, 0, 0, EstadoEvento.Finalizado)]
    [InlineData(EstadoAdministradoEvento.Publicado, false, -1, 100, EstadoEvento.Finalizado)]
    [InlineData(EstadoAdministradoEvento.Cancelado, false, 10, 0, EstadoEvento.Cancelado)]
    [InlineData(EstadoAdministradoEvento.Borrador, true, 10, 0, EstadoEvento.Eliminado)]
    [InlineData(EstadoAdministradoEvento.Publicado, false, 10, 99, EstadoEvento.Publicado)]
    public void Calcular_AplicaLaPrecedencia(EstadoAdministradoEvento administrado, bool eliminado, int diasHastaInicio, int vendidos, EstadoEvento esperado) =>
        Assert.Equal(esperado, CalculadoraEstadoEvento.Calcular(administrado, eliminado, Ahora.AddDays(diasHastaInicio), 100, vendidos, Ahora));

    [Fact]
    public void AdmiteVentas_SoloPublicadoConVentaAbierta()
    {
        var evento = EventosPrueba.Publicado();

        Assert.True(evento.AdmiteVentas(Ahora, 0));
        Assert.False(evento.AdmiteVentas(Ahora, evento.Capacidad));
        Assert.False(evento.AdmiteVentas(EventosPrueba.Futura, 0));
        Assert.False(EventosPrueba.Borrador().AdmiteVentas(Ahora, 0));
    }

    [Theory]
    [InlineData(1, 'A')]
    [InlineData(10, 'J')]
    public void FilaHelper_ConvierteEnAmbosSentidos(int fila, char letra)
    {
        Assert.Equal(letra, FilaHelper.ALetra(fila));
        Assert.Equal(fila, FilaHelper.DesdeLetra(letra));
        Assert.Equal(fila, FilaHelper.DesdeLetra(char.ToLowerInvariant(letra)));
    }

    [Fact]
    public void FilaHelper_RechazaValoresFueraDeRango()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FilaHelper.ALetra(11));
        Assert.Null(FilaHelper.DesdeLetra('K'));
    }
}

public sealed class EventoDistribucionPruebas
{
    private static DistribucionEvento Distribucion(int filas, int asientos, params DefinicionZona[] zonas) => new(filas, asientos, zonas);

    private static string Error(DistribucionEvento distribucion) =>
        Evento.Crear(EventosPrueba.Datos(), EventosPrueba.Categoria(), distribucion, EventosPrueba.Ahora).Mensaje;

    [Fact]
    public void Crear_Valido_QuedaEnBorradorConZonasOrdenadas()
    {
        var evento = EventosPrueba.Borrador();

        Assert.Equal(EstadoAdministradoEvento.Borrador, evento.EstadoAdministrado);
        Assert.Equal(80, evento.Capacidad);
        Assert.Equal(["VIP", "General"], evento.Zonas.Select(z => z.Nombre));
        Assert.Equal("concierto de prueba", evento.NombreNormalizado);
        Assert.Equal(DateOnly.FromDateTime(EventosPrueba.Futura), evento.FechaDia);
    }

    [Fact]
    public void FilaSinZona_Falla() =>
        Assert.Equal("La fila C no pertenece a ninguna zona", Error(Distribucion(10, 10, new DefinicionZona(null, "VIP", 1, 2, 1), new DefinicionZona(null, "General", 4, 10, 1))));

    [Fact]
    public void ZonasTraslapadas_Falla() =>
        Assert.Equal("Las zonas VIP y General se traslapan", Error(Distribucion(10, 10, new DefinicionZona(null, "VIP", 1, 3, 1), new DefinicionZona(null, "General", 3, 10, 1))));

    [Theory]
    [InlineData(0, 10)]
    [InlineData(11, 10)]
    [InlineData(10, 0)]
    [InlineData(10, 11)]
    public void FilasOAsientosFueraDeRango_Falla(int filas, int asientos) =>
        Assert.NotEmpty(Error(Distribucion(filas, asientos, new DefinicionZona(null, "General", 1, Math.Max(1, Math.Min(filas, 10)), 1))));

    [Fact]
    public void MasDeCuatroZonas_Falla() =>
        Assert.Equal("El evento debe tener entre 1 y 4 zonas.", Error(Distribucion(5, 5,
            new DefinicionZona(null, "A", 1, 1, 1), new DefinicionZona(null, "B", 2, 2, 1), new DefinicionZona(null, "C", 3, 3, 1), new DefinicionZona(null, "D", 4, 4, 1), new DefinicionZona(null, "E", 5, 5, 1))));

    [Fact]
    public void NombreDeZonaRepetidoSinTildes_Falla() =>
        Assert.Contains("repetido", Error(Distribucion(2, 5, new DefinicionZona(null, "Platea", 1, 1, 1), new DefinicionZona(null, "PLATÉA", 2, 2, 1))), StringComparison.Ordinal);

    [Fact]
    public void NombreDeZonaVacio_Falla() =>
        Assert.Contains("nombre", Error(Distribucion(2, 5, new DefinicionZona(null, " ", 1, 2, 1))), StringComparison.Ordinal);

    [Theory]
    [InlineData(0)]
    [InlineData(5_000_001)]
    public void PrecioFueraDeRango_Falla(int precio) =>
        Assert.Contains("precio", Error(Distribucion(2, 5, new DefinicionZona(null, "General", 1, 2, precio))), StringComparison.Ordinal);

    [Fact]
    public void FilaInicialMayorQueFinal_Falla() =>
        Assert.Contains("rango", Error(Distribucion(4, 5, new DefinicionZona(null, "General", 3, 1, 1))), StringComparison.Ordinal);

    [Fact]
    public void FechaPasada_Falla() =>
        Assert.Equal(Evento.MensajeFechaFutura,
            Evento.Crear(EventosPrueba.Datos(EventosPrueba.Ahora.AddHours(-1)), EventosPrueba.Categoria(), EventosPrueba.VipGeneral(), EventosPrueba.Ahora).Mensaje);

    [Fact]
    public void CategoriaInactiva_Falla()
    {
        var categoria = EventosPrueba.Categoria();
        categoria.Desactivar();

        Assert.Equal("La categoría seleccionada no está activa",
            Evento.Crear(EventosPrueba.Datos(), categoria, EventosPrueba.VipGeneral(), EventosPrueba.Ahora).Mensaje);
    }

    [Theory]
    [InlineData("ab", "Lugar válido")]
    [InlineData("Nombre válido", "ab")]
    public void NombreOLugarCortos_Falla(string nombre, string lugar) =>
        Assert.False(Evento.Crear(EventosPrueba.Datos(nombre: nombre, lugar: lugar), EventosPrueba.Categoria(), EventosPrueba.VipGeneral(), EventosPrueba.Ahora).EsCorrecto);
}

public sealed class EventoPublicacionPruebas
{
    [Fact]
    public void Publicar_SinBanner_Falla() =>
        Assert.Equal("Agrega un banner antes de publicar", EventosPrueba.Borrador().Publicar(EventosPrueba.Ahora).Mensaje);

    [Fact]
    public void Publicar_FechaPasada_Falla()
    {
        var evento = EventosPrueba.Borrador(fecha: EventosPrueba.Ahora.AddDays(-1), ahoraCreacion: EventosPrueba.Ahora.AddDays(-5));
        evento.AsignarBanner("uploads/eventos/x.png");

        Assert.Equal(Evento.MensajeFechaFutura, evento.Publicar(EventosPrueba.Ahora).Mensaje);
    }

    [Fact]
    public void Publicar_NoBorrador_Falla() =>
        Assert.False(EventosPrueba.Publicado().Publicar(EventosPrueba.Ahora).EsCorrecto);

    [Fact]
    public void Despublicar_ConVentas_Falla() =>
        Assert.Equal("No se puede despublicar un evento con boletos vendidos", EventosPrueba.Publicado().Despublicar(1).Mensaje);

    [Fact]
    public void Despublicar_SinVentas_VuelveABorrador()
    {
        var evento = EventosPrueba.Publicado();

        Assert.True(evento.Despublicar(0).EsCorrecto);
        Assert.Equal(EstadoAdministradoEvento.Borrador, evento.EstadoAdministrado);
    }

    [Fact]
    public void AsignarBanner_DevuelveLaRutaAnterior()
    {
        var evento = EventosPrueba.Borrador();
        evento.AsignarBanner("uploads/eventos/a.png");

        Assert.Equal("uploads/eventos/a.png", evento.AsignarBanner("uploads/eventos/b.png"));
    }
}

public sealed class EventoEdicionPruebas
{
    private static readonly DateTime Ahora = EventosPrueba.Ahora;

    [Fact]
    public void SinVentas_TodoEsEditableIncluidaLaDistribucion()
    {
        var evento = EventosPrueba.Publicado();
        var nueva = new DistribucionEvento(10, 10, [new DefinicionZona(null, "General", 1, 10, 9_000)]);

        var resultado = evento.Editar(EventosPrueba.Datos(nombre: "Nuevo nombre"), EventosPrueba.Categoria(), nueva, 0, Ahora);

        Assert.True(resultado.EsCorrecto);
        Assert.Equal(100, evento.Capacidad);
        Assert.Single(evento.Zonas);
        Assert.False(evento.Reprogramado);
    }

    [Fact]
    public void ConVentas_CambiarDistribucion_Falla()
    {
        var evento = EventosPrueba.Publicado();
        var nueva = new DistribucionEvento(10, 10, [new DefinicionZona(null, "General", 1, 10, 9_000)]);

        Assert.Equal(Evento.MensajeDistribucionBloqueada, evento.Editar(EventosPrueba.Datos(), EventosPrueba.Categoria(), nueva, 3, Ahora).Mensaje);
    }

    [Fact]
    public void ConVentas_RenombrarZona_Falla()
    {
        var evento = EventosPrueba.Publicado();
        var actual = EventosPrueba.DistribucionActual(evento);
        var renombrada = actual with { Zonas = [actual.Zonas[0] with { Nombre = "Platino" }, actual.Zonas[1]] };

        Assert.Equal(Evento.MensajeDistribucionBloqueada, evento.Editar(EventosPrueba.Datos(), EventosPrueba.Categoria(), renombrada, 3, Ahora).Mensaje);
    }

    [Fact]
    public void ConVentas_CambiarPrecio_Permitido()
    {
        var evento = EventosPrueba.Publicado();

        var resultado = evento.Editar(EventosPrueba.Datos(), EventosPrueba.Categoria(), EventosPrueba.DistribucionActual(evento, 30_000), 3, Ahora);

        Assert.True(resultado.EsCorrecto);
        Assert.Equal(30_000, evento.Zonas.First(z => z.Nombre == "VIP").Precio);
    }

    [Fact]
    public void ConVentas_CambiarFecha_MarcaReprogramadoYGuardaOriginales()
    {
        var evento = EventosPrueba.Publicado();
        var original = evento.FechaInicio;

        var resultado = evento.Editar(EventosPrueba.Datos(original.AddDays(3)), EventosPrueba.Categoria(), EventosPrueba.DistribucionActual(evento), 3, Ahora);

        Assert.True(resultado.EsCorrecto);
        Assert.True(evento.Reprogramado);
        Assert.Equal(original, evento.FechaOriginal);
        Assert.Equal("Teatro Nacional", evento.LugarOriginal);
    }

    [Fact]
    public void SegundaReprogramacion_ConservaLosOriginales()
    {
        var evento = EventosPrueba.Publicado();
        var original = evento.FechaInicio;
        evento.Editar(EventosPrueba.Datos(original.AddDays(3)), EventosPrueba.Categoria(), EventosPrueba.DistribucionActual(evento), 3, Ahora);

        evento.Editar(EventosPrueba.Datos(original.AddDays(6), lugar: "Estadio Nacional"), EventosPrueba.Categoria(), EventosPrueba.DistribucionActual(evento), 3, Ahora);

        Assert.Equal(original, evento.FechaOriginal);
        Assert.Equal("Teatro Nacional", evento.LugarOriginal);
        Assert.Equal("Estadio Nacional", evento.Lugar);
    }

    [Fact]
    public void ReprogramarAFechaPasada_Falla()
    {
        var evento = EventosPrueba.Publicado();

        Assert.Equal(Evento.MensajeFechaFutura,
            evento.Editar(EventosPrueba.Datos(Ahora.AddHours(-2)), EventosPrueba.Categoria(), EventosPrueba.DistribucionActual(evento), 3, Ahora).Mensaje);
    }

    [Fact]
    public void FinalizadoOCancelado_SonSoloLectura()
    {
        var finalizado = EventosPrueba.Publicado();
        var cancelado = EventosPrueba.Publicado();
        cancelado.Eliminar(Ahora, 0);

        Assert.Equal(Evento.MensajeSoloLectura,
            finalizado.Editar(EventosPrueba.Datos(), EventosPrueba.Categoria(), EventosPrueba.DistribucionActual(finalizado), 0, EventosPrueba.Futura.AddHours(1)).Mensaje);
        Assert.Equal(Evento.MensajeSoloLectura,
            cancelado.Editar(EventosPrueba.Datos(), EventosPrueba.Categoria(), EventosPrueba.DistribucionActual(cancelado), 0, Ahora).Mensaje);
    }

    [Fact]
    public void CategoriaInactivaDistintaALaActual_Falla()
    {
        var evento = EventosPrueba.Borrador();
        var otra = EventosPrueba.Categoria(2, "Deportes");
        otra.Desactivar();

        Assert.False(evento.Editar(EventosPrueba.Datos(), otra, EventosPrueba.DistribucionActual(evento), 0, Ahora).EsCorrecto);
    }

    [Fact]
    public void CategoriaActualInactiva_SeConserva()
    {
        var evento = EventosPrueba.Borrador();
        var actual = EventosPrueba.Categoria();
        actual.Desactivar();

        Assert.True(evento.Editar(EventosPrueba.Datos(), actual, EventosPrueba.DistribucionActual(evento), 0, Ahora).EsCorrecto);
    }

    [Fact]
    public void Zona_CambiarPrecio_ValidaElRango()
    {
        var zona = EventosPrueba.Borrador().Zonas.First();

        Assert.False(zona.CambiarPrecio(0).EsCorrecto);
        Assert.True(zona.CambiarPrecio(5_000_000).EsCorrecto);
    }
}

public sealed class EventoEliminacionPruebas
{
    private static readonly DateTime Ahora = EventosPrueba.Ahora;

    [Fact]
    public void Borrador_QuedaEliminado()
    {
        var evento = EventosPrueba.Borrador();

        Assert.True(evento.Eliminar(Ahora, 0).EsCorrecto);
        Assert.True(evento.Eliminado);
        Assert.Equal(Ahora, evento.FechaEliminacion);
    }

    [Fact]
    public void PublicadoOAgotado_QuedaCancelado()
    {
        var publicado = EventosPrueba.Publicado();
        var agotado = EventosPrueba.Publicado();

        Assert.True(publicado.Eliminar(Ahora, 3).EsCorrecto);
        Assert.True(agotado.Eliminar(Ahora, agotado.Capacidad).EsCorrecto);
        Assert.Equal(EstadoAdministradoEvento.Cancelado, publicado.EstadoAdministrado);
        Assert.Equal(EstadoAdministradoEvento.Cancelado, agotado.EstadoAdministrado);
        Assert.Equal(Ahora, publicado.FechaCancelacion);
    }

    [Fact]
    public void Finalizado_NoPuedeCancelarse() =>
        Assert.Equal("Un evento finalizado no puede cancelarse", EventosPrueba.Publicado().Eliminar(EventosPrueba.Futura.AddHours(1), 0).Mensaje);

    [Fact]
    public void Restaurar_VuelveABorrador()
    {
        var evento = EventosPrueba.Borrador();
        evento.Eliminar(Ahora, 0);

        Assert.True(evento.Restaurar().EsCorrecto);
        Assert.False(evento.Eliminado);
        Assert.Null(evento.FechaEliminacion);
        Assert.Equal(EstadoAdministradoEvento.Borrador, evento.EstadoAdministrado);
    }

    [Fact]
    public void Restaurar_NoEliminado_Falla() =>
        Assert.False(EventosPrueba.Borrador().Restaurar().EsCorrecto);
}

public sealed class CategoriaPruebas
{
    [Fact]
    public void Crear_QuedaActivaYNormalizada()
    {
        var categoria = Categoria.Crear("  Música Clásica ").Valor!;

        Assert.True(categoria.Activa);
        Assert.Equal("Música Clásica", categoria.Nombre);
        Assert.Equal("musica clasica", categoria.NombreNormalizado);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("")]
    public void NombreInvalido_Falla(string nombre) => Assert.False(Categoria.Crear(nombre).EsCorrecto);

    [Fact]
    public void NombreMayorA50_Falla() => Assert.False(Categoria.Crear(new string('x', 51)).EsCorrecto);

    [Fact]
    public void RenombrarDesactivarYReactivar()
    {
        var categoria = Categoria.Crear("Comedia").Valor!;

        Assert.True(categoria.Renombrar("Humor").EsCorrecto);
        categoria.Desactivar();
        Assert.False(categoria.Activa);
        categoria.Reactivar();
        Assert.True(categoria.Activa);
        Assert.Equal("humor", categoria.NombreNormalizado);
    }

    [Fact]
    public void ValidarEliminacion_ConEventos_Falla()
    {
        Assert.Equal("La categoría tiene eventos; solo puede desactivarse", Categoria.ValidarEliminacion(1).Mensaje);
        Assert.True(Categoria.ValidarEliminacion(0).EsCorrecto);
    }
}
