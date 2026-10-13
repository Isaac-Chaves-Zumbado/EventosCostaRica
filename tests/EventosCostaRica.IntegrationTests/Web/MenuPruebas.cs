using EventosCostaRica.IntegrationTests.Infraestructura;

namespace EventosCostaRica.IntegrationTests.Web;

public sealed class MenuPruebas : IClassFixture<FabricaAplicacionPruebas>
{
    private readonly FabricaAplicacionPruebas _fabrica;

    public MenuPruebas(FabricaAplicacionPruebas fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task Visitante_VeInicioLoginYRegistro()
    {
        using var cliente = _fabrica.CrearCliente();

        var html = await cliente.GetHtmlAsync("/");

        Assert.Contains("Iniciar sesión", html, StringComparison.Ordinal);
        Assert.Contains("Registrarse", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Mis boletos", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Administración", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cliente_VeSusOpcionesSinAdministracion()
    {
        var correo = $"cli-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo);
        using var cliente = _fabrica.CrearCliente();
        await cliente.IniciarSesionAsync(correo);

        var html = await cliente.GetHtmlAsync("/");

        Assert.Contains("Mis boletos", html, StringComparison.Ordinal);
        Assert.Contains("Mi perfil", html, StringComparison.Ordinal);
        Assert.Contains("Cerrar sesión", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Administración", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Ventas por categoría", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Administrador_VeAdministracionYReportes()
    {
        using var cliente = _fabrica.CrearCliente();
        await cliente.IniciarSesionAsync(FabricaAplicacionPruebas.CorreoAdmin);

        var html = await cliente.GetHtmlAsync("/");

        foreach (var opcion in new[] { "Usuarios", "Eventos", "Categorías", "Ocupación", "Ingresos", "Ventas por categoría" })
        {
            Assert.Contains(opcion, html, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Cliente_EnPaginaDeAdmin_VeAccesoDenegado()
    {
        var correo = $"cli-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo);
        using var cliente = _fabrica.CrearCliente();
        await cliente.IniciarSesionAsync(correo);

        using var respuesta = await cliente.GetAsync("/admin");

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/cuenta/acceso-denegado"));
    }

    [Fact]
    public async Task Visitante_EnPaginaDeAdmin_VaAlLogin()
    {
        using var cliente = _fabrica.CrearCliente();

        using var respuesta = await cliente.GetAsync("/admin");

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/cuenta/iniciar-sesion"));
    }
}
