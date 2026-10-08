using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Persistencia;

public sealed class EventosEsquemaPruebas
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task IndiceUnicoFiltrado_RechazaMismoNombreYFechaActivos()
    {
        using var baseDatos = new BaseDatosSqliteEnMemoria();
        await using var contexto = baseDatos.CrearContexto();
        var categoria = await DatosEventos.CategoriaAsync(contexto, "Concierto");
        await DatosEventos.EventoAsync(contexto, categoria, "Gran Concierto");

        await Assert.ThrowsAsync<DbUpdateException>(() => DatosEventos.EventoAsync(contexto, categoria, "GRAN CONCIERTO"));
    }

    [Fact]
    public async Task IndiceUnicoFiltrado_PermiteDuplicadoSiElOtroEstaCanceladoOEliminado()
    {
        using var baseDatos = new BaseDatosSqliteEnMemoria();
        await using var contexto = baseDatos.CrearContexto();
        var categoria = await DatosEventos.CategoriaAsync(contexto, "Concierto");
        var cancelado = await DatosEventos.EventoAsync(contexto, categoria, "Gran Concierto");
        cancelado.Eliminar(DatosEventos.Ahora, 0);
        var eliminado = await DatosEventos.EventoAsync(contexto, categoria, "Otra Función", publicar: false);
        eliminado.Eliminar(DatosEventos.Ahora, 0);
        await contexto.SaveChangesAsync(Ct);

        await DatosEventos.EventoAsync(contexto, categoria, "Gran Concierto");
        await DatosEventos.EventoAsync(contexto, categoria, "Otra Función");

        Assert.Equal(4, await contexto.Eventos.IgnoreQueryFilters().CountAsync(Ct));
    }

    [Fact]
    public async Task CategoriaConEventos_NoSePuedeBorrarFisicamente()
    {
        using var baseDatos = new BaseDatosSqliteEnMemoria();
        await using var contexto = baseDatos.CrearContexto();
        var categoria = await DatosEventos.CategoriaAsync(contexto, "Teatro");
        await DatosEventos.EventoAsync(contexto, categoria, "Obra");

        // Contexto nuevo: el evento no está en memoria, así que la FK RESTRICT de la base es la que actúa.
        await using var otro = baseDatos.CrearContexto();
        otro.Categorias.Remove(await otro.Categorias.SingleAsync(c => c.Id == categoria.Id, Ct));

        await Assert.ThrowsAsync<DbUpdateException>(() => otro.SaveChangesAsync(Ct));
    }
}

public sealed class BorradoLogicoPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Fact]
    public async Task EventoEliminado_SoloApareceConElFiltroEliminadosYSePuedeRestaurar()
    {
        var id = await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Teatro");
            var evento = await DatosEventos.EventoAsync(c, categoria, "Borrador a eliminar", publicar: false);
            return evento.Id;
        });
        await using var scope = _fabrica.Services.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<IServicioAdministracionEventos>();

        Assert.Equal("Evento eliminado", (await servicio.EliminarAsync(id, Ct)).Mensaje);

        var normales = await _fabrica.ConContextoAsync(c => c.Eventos.CountAsync(e => e.Id == id, Ct));
        var eliminados = await servicio.ListarAsync(new FiltroEventosAdminDto { Estado = EstadoEvento.Eliminado }, Ct);
        Assert.Equal(0, normales);
        Assert.Contains(eliminados.Dato!.Elementos, e => e.Id == id && e.Estado == EstadoEvento.Eliminado);
        Assert.Equal(404, (await servicio.ObtenerDetalleAsync(id, Ct)).Codigo);

        Assert.Equal(200, (await servicio.RestaurarAsync(id, Ct)).Codigo);
        var restaurado = await _fabrica.ConContextoAsync(c => c.Eventos.SingleAsync(e => e.Id == id, Ct));
        Assert.Equal(EstadoAdministradoEvento.Borrador, restaurado.EstadoAdministrado);
    }

    [Fact]
    public async Task RestaurarConNombreOcupado_Devuelve409YSigueEliminado()
    {
        var id = await _fabrica.ConContextoAsync(async c =>
        {
            var categoria = await DatosEventos.CategoriaAsync(c, "Danza");
            var evento = await DatosEventos.EventoAsync(c, categoria, "Función repetida", publicar: false);
            evento.Eliminar(DatosEventos.Ahora, 0);
            await c.SaveChangesAsync(Ct);
            await DatosEventos.EventoAsync(c, categoria, "Función repetida", publicar: false);
            return evento.Id;
        });
        await using var scope = _fabrica.Services.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<IServicioAdministracionEventos>();

        Assert.Equal(409, (await servicio.RestaurarAsync(id, Ct)).Codigo);
        var sigue = await _fabrica.ConContextoAsync(c => c.Eventos.IgnoreQueryFilters().SingleAsync(e => e.Id == id, Ct));
        Assert.True(sigue.Eliminado);
    }
}

public sealed class ListadoEventosAdminPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _fabrica.ConContextoAsync(async c =>
        {
            var concierto = await DatosEventos.CategoriaAsync(c, "Concierto");
            var teatro = await DatosEventos.CategoriaAsync(c, "Teatro");
            await DatosEventos.EventoAsync(c, concierto, "Sinfónica Nacional", 5);
            await DatosEventos.EventoAsync(c, concierto, "Borrador musical", 6, publicar: false);
            await DatosEventos.EventoAsync(c, teatro, "Obra pasada", -3);
            var cancelado = await DatosEventos.EventoAsync(c, teatro, "Obra cancelada", 8, lugar: "Teatro Melico");
            cancelado.Eliminar(DatosEventos.Ahora, 0);
            for (var i = 0; i < 9; i++)
            {
                await DatosEventos.EventoAsync(c, teatro, $"Relleno {i}", 20 + i);
            }

            return await c.SaveChangesAsync(Ct);
        });
    }

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Fact]
    public async Task EstadoCalculado_SegunLaFechaActual()
    {
        var todos = await ListarAsync(new FiltroEventosAdminDto { Texto = "obra" });

        Assert.Contains(todos.Elementos, e => e.Nombre == "Obra pasada" && e.Estado == EstadoEvento.Finalizado);
        Assert.Contains(todos.Elementos, e => e.Nombre == "Obra cancelada" && e.Estado == EstadoEvento.Cancelado);
    }

    [Theory]
    [InlineData(EstadoEvento.Borrador, "Borrador musical")]
    [InlineData(EstadoEvento.Finalizado, "Obra pasada")]
    [InlineData(EstadoEvento.Cancelado, "Obra cancelada")]
    public async Task FiltroPorEstado(EstadoEvento estado, string esperado)
    {
        var resultado = await ListarAsync(new FiltroEventosAdminDto { Estado = estado });

        Assert.Equal([esperado], resultado.Elementos.Select(e => e.Nombre));
    }

    [Fact]
    public async Task FiltroPublicado_ExcluyeFinalizadosYCancelados()
    {
        var resultado = await ListarAsync(new FiltroEventosAdminDto { Estado = EstadoEvento.Publicado, Texto = "sinfonica" });

        Assert.Equal(["Sinfónica Nacional"], resultado.Elementos.Select(e => e.Nombre));
    }

    [Fact]
    public async Task FiltroPorCategoriaYTextoSinTildes()
    {
        var categoriaId = await _fabrica.ConContextoAsync(c => c.Categorias.Where(x => x.Nombre == "Concierto").Select(x => x.Id).SingleAsync(Ct));

        var resultado = await ListarAsync(new FiltroEventosAdminDto { CategoriaId = categoriaId, Texto = "SINFONICA" });

        Assert.Equal(["Sinfónica Nacional"], resultado.Elementos.Select(e => e.Nombre));
    }

    [Fact]
    public async Task OrdenPorFechaDescendenteYPaginaDe10()
    {
        var primera = await ListarAsync(new FiltroEventosAdminDto());
        var segunda = await ListarAsync(new FiltroEventosAdminDto { Pagina = 2 });

        Assert.Equal(10, primera.Elementos.Count);
        Assert.Equal(primera.Elementos.OrderByDescending(e => e.FechaInicio).Select(e => e.Id), primera.Elementos.Select(e => e.Id));
        Assert.Equal(3, segunda.Elementos.Count);
        Assert.Equal(20, primera.Elementos[0].Capacidad);
    }

    private async Task<global::EventosCostaRica.Application.Comun.ResultadoPaginado<EventoAdminListadoDto>> ListarAsync(FiltroEventosAdminDto filtro)
    {
        await using var scope = _fabrica.Services.CreateAsyncScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IRepositorioEventos>();
        return await repositorio.ListarAdminAsync(filtro, DatosEventos.Ahora, Ct);
    }
}
