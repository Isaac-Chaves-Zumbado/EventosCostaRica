using System.Net;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.IntegrationTests.Infraestructura;

namespace EventosCostaRica.IntegrationTests.Web;

public sealed class AutenticacionPruebas : IClassFixture<FabricaAplicacionPruebas>
{
    private readonly FabricaAplicacionPruebas _fabrica;

    public AutenticacionPruebas(FabricaAplicacionPruebas fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task Login_Correcto_RedirigeAlInicioYMuestraMenuDeAdmin()
    {
        using var cliente = _fabrica.CrearCliente();

        using var respuesta = await cliente.IniciarSesionAsync(FabricaAplicacionPruebas.CorreoAdmin);

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/"));
        var html = await cliente.GetHtmlAsync("/");
        Assert.Contains("Administración", html, StringComparison.Ordinal);
        Assert.Contains("Reportes", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logout_VuelveAVisitante()
    {
        using var cliente = _fabrica.CrearCliente();
        await cliente.IniciarSesionAsync(FabricaAplicacionPruebas.CorreoAdmin);

        using var respuesta = await cliente.CerrarSesionAsync();

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/"));
        using var protegida = await cliente.GetAsync("/perfil");
        Assert.True(ClientePruebas.RedirigeA(protegida, "/cuenta/iniciar-sesion"));
    }

    [Fact]
    public async Task Login_ContrasenaIncorrecta_MuestraMensajeGenerico()
    {
        using var cliente = _fabrica.CrearCliente();

        using var respuesta = await cliente.IniciarSesionAsync(FabricaAplicacionPruebas.CorreoAdmin, "Incorrecta1");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(ServicioCuenta.MensajeCredencialesInvalidas, await respuesta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_CorreoInexistente_MuestraElMismoMensaje()
    {
        using var cliente = _fabrica.CrearCliente();

        using var respuesta = await cliente.IniciarSesionAsync("nadie@pruebas.test");

        Assert.Contains(ServicioCuenta.MensajeCredencialesInvalidas, await respuesta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_UsuarioDesactivadoConContrasenaCorrecta_IndicaCuentaDesactivada()
    {
        var correo = $"inactivo-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo, activo: false);
        using var cliente = _fabrica.CrearCliente();

        using var respuesta = await cliente.IniciarSesionAsync(correo);

        Assert.Contains(ServicioCuenta.MensajeDesactivada, await respuesta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_ConReturnUrlExterno_IgnoraYVaAlInicio()
    {
        using var cliente = _fabrica.CrearCliente();
        var html = await cliente.GetHtmlAsync("/cuenta/iniciar-sesion");
        using var contenido = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Correo"] = FabricaAplicacionPruebas.CorreoAdmin,
            ["Contrasena"] = FabricaAplicacionPruebas.ContrasenaPrueba,
            ["__RequestVerificationToken"] = ClientePruebas.ExtraerToken(html),
        });

        using var respuesta = await cliente.Http.PostAsync(new Uri("/cuenta/iniciar-sesion?returnUrl=https%3A%2F%2Fejemplo.com", UriKind.Relative), contenido, TestContext.Current.CancellationToken);

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/"));
    }

    [Fact]
    public async Task Login_ConReturnUrlLocal_VuelveAEsaPagina()
    {
        using var cliente = _fabrica.CrearCliente();
        var html = await cliente.GetHtmlAsync("/cuenta/iniciar-sesion");
        using var contenido = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Correo"] = FabricaAplicacionPruebas.CorreoAdmin,
            ["Contrasena"] = FabricaAplicacionPruebas.ContrasenaPrueba,
            ["__RequestVerificationToken"] = ClientePruebas.ExtraerToken(html),
        });

        using var respuesta = await cliente.Http.PostAsync(new Uri("/cuenta/iniciar-sesion?returnUrl=%2Fperfil", UriKind.Relative), contenido, TestContext.Current.CancellationToken);

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/perfil"));
    }

    [Fact]
    public async Task ConSesion_AbrirLogin_RedirigeAlInicio()
    {
        using var cliente = _fabrica.CrearCliente();
        await cliente.IniciarSesionAsync(FabricaAplicacionPruebas.CorreoAdmin);

        using var respuesta = await cliente.GetAsync("/cuenta/iniciar-sesion");

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/"));
    }
}
