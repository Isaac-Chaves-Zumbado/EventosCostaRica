using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Usuarios;
using EventosCostaRica.Domain.Usuarios;
using EventosCostaRica.Infrastructure.Identidad;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Persistencia;

public sealed class BusquedaUsuariosPruebas : IAsyncLifetime
{
    private readonly FabricaAplicacionPruebas _fabrica = new();

    public async ValueTask InitializeAsync()
    {
        await CrearAsync("José", "Ávila Mora", "jose@pruebas.test", Roles.Cliente, true);
        await CrearAsync("María", "Núñez", "maria@pruebas.test", Roles.Cliente, false);
        await CrearAsync("Óscar", "Pérez", "oscar@pruebas.test", Roles.Administrador, true);
        await CrearAsync("Paula", "50% Gómez", "paula@pruebas.test", Roles.Cliente, true);
        for (var i = 0; i < 12; i++)
        {
            await CrearAsync($"Zeta{i:00}", "Relleno", $"zeta{i:00}@pruebas.test", Roles.Cliente, true);
        }
    }

    public async ValueTask DisposeAsync() => await _fabrica.DisposeAsync();

    [Fact]
    public async Task Busqueda_SinTildesNiMayusculas_EncuentraAlUsuario()
    {
        var pagina = await ListarAsync(new FiltroUsuariosDto { Busqueda = "JOSE avila" });

        Assert.Equal(["José Ávila Mora"], pagina.Elementos.Select(e => e.NombreCompleto));
    }

    [Fact]
    public async Task Filtros_RolYEstadoSeCombinanConLaBusqueda()
    {
        var desactivados = await ListarAsync(new FiltroUsuariosDto { Rol = RolUsuario.Cliente, Estado = EstadoFiltroUsuario.Desactivados });
        var admins = await ListarAsync(new FiltroUsuariosDto { Rol = RolUsuario.Administrador, Busqueda = "oscar" });

        Assert.Equal(["María Núñez"], desactivados.Elementos.Select(e => e.NombreCompleto));
        Assert.Equal(["Óscar Pérez"], admins.Elementos.Select(e => e.NombreCompleto));
    }

    [Fact]
    public async Task Listado_OrdenaPorNombreYPagina10()
    {
        var primera = await ListarAsync(new FiltroUsuariosDto());

        Assert.Equal(10, primera.Elementos.Count);
        Assert.Equal(primera.Elementos.OrderBy(e => e.NombreCompleto, StringComparer.Ordinal).Select(e => e.NombreCompleto), primera.Elementos.Select(e => e.NombreCompleto));
        Assert.True(primera.TotalPaginas >= 2);
    }

    [Fact]
    public async Task PaginaFueraDeRango_DevuelveLaUltima()
    {
        var pagina = await ListarAsync(new FiltroUsuariosDto { Pagina = 999 });

        Assert.Equal(pagina.TotalPaginas, pagina.Pagina);
        Assert.NotEmpty(pagina.Elementos);
    }

    [Fact]
    public async Task Comodines_SeEscapan()
    {
        var conPorcentaje = await ListarAsync(new FiltroUsuariosDto { Busqueda = "%" });
        var guionBajo = await ListarAsync(new FiltroUsuariosDto { Busqueda = "_" });

        Assert.Equal(["Paula 50% Gómez"], conPorcentaje.Elementos.Select(e => e.NombreCompleto));
        Assert.Empty(guionBajo.Elementos);
    }

    private async Task<ResultadoPaginado<UsuarioListadoDto>> ListarAsync(FiltroUsuariosDto filtro)
    {
        await using var scope = _fabrica.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IRepositorioUsuarios>().ListarAsync(filtro, TestContext.Current.CancellationToken);
    }

    private async Task CrearAsync(string nombre, string apellidos, string correo, string rol, bool activo)
    {
        _ = _fabrica.Server;
        await using var scope = _fabrica.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var cuenta = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = correo,
            Email = correo,
            Nombre = nombre,
            Apellidos = apellidos,
            Activo = activo,
            FechaRegistro = new DateTime(2026, 10, 1),
        };
        ServicioIdentidad.AplicarDatosDerivados(cuenta);
        var resultado = await userManager.CreateAsync(cuenta, FabricaAplicacionPruebas.ContrasenaPrueba);
        Assert.True(resultado.Succeeded, string.Join(" ", resultado.Errors.Select(e => e.Description)));
        await userManager.AddToRoleAsync(cuenta, rol);
    }
}
