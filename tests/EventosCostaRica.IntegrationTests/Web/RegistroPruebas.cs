using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.IntegrationTests.Infraestructura;

namespace EventosCostaRica.IntegrationTests.Web;

public sealed class RegistroPruebas : IClassFixture<FabricaAplicacionPruebas>
{
    private readonly FabricaAplicacionPruebas _fabrica;

    public RegistroPruebas(FabricaAplicacionPruebas fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task Registro_Valido_IniciaSesionComoClienteSinOpcionesDeAdmin()
    {
        using var cliente = _fabrica.CrearCliente();

        using var respuesta = await Registrar(cliente, $"nuevo-{Guid.NewGuid():N}@pruebas.test");

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/"));
        var html = await cliente.GetHtmlAsync("/");
        Assert.Contains("Mis boletos", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Administración", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Registro_ConReturnUrl_VuelveALaPaginaPedida()
    {
        using var cliente = _fabrica.CrearCliente();

        using var respuesta = await Registrar(cliente, $"retorno-{Guid.NewGuid():N}@pruebas.test", "/perfil");

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/perfil"));
    }

    [Fact]
    public async Task Registro_CorreoExistenteConMayusculasYEspacios_Rechazado()
    {
        using var cliente = _fabrica.CrearCliente();

        using var respuesta = await Registrar(cliente, "  ADMIN@pruebas.test ");

        var html = await respuesta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains(ServicioCuenta.MensajeCorreoDuplicado, html, StringComparison.Ordinal);
    }

    private static Task<HttpResponseMessage> Registrar(ClientePruebas cliente, string correo, string? returnUrl = null)
    {
        var accion = returnUrl is null ? "/cuenta/registrarse" : $"/cuenta/registrarse?returnUrl={Uri.EscapeDataString(returnUrl)}";
        return cliente.PostFormAsync("/cuenta/registrarse", accion, new Dictionary<string, string>
        {
            ["Nombre"] = "Nueva",
            ["Apellidos"] = "Persona",
            ["Correo"] = correo,
            ["Contrasena"] = FabricaAplicacionPruebas.ContrasenaPrueba,
            ["ConfirmacionContrasena"] = FabricaAplicacionPruebas.ContrasenaPrueba,
        });
    }
}
