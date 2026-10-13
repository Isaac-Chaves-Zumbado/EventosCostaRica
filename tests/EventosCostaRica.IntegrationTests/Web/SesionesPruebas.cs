using EventosCostaRica.IntegrationTests.Infraestructura;

namespace EventosCostaRica.IntegrationTests.Web;

public sealed class SesionesPruebas : IClassFixture<FabricaAplicacionPruebas>
{
    private readonly FabricaAplicacionPruebas _fabrica;

    public SesionesPruebas(FabricaAplicacionPruebas fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task CambiarContrasena_CierraLasOtrasSesionesYConservaLaActual()
    {
        var correo = $"ses-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo);
        using var navegadorA = _fabrica.CrearCliente();
        using var navegadorB = _fabrica.CrearCliente();
        await navegadorA.IniciarSesionAsync(correo);
        await navegadorB.IniciarSesionAsync(correo);

        using var cambio = await navegadorA.PostFormAsync("/perfil", "/perfil/contrasena", new Dictionary<string, string>
        {
            ["Contrasena.ContrasenaActual"] = FabricaAplicacionPruebas.ContrasenaPrueba,
            ["Contrasena.NuevaContrasena"] = "NuevaClave456",
            ["Contrasena.ConfirmacionContrasena"] = "NuevaClave456",
        });

        Assert.True(ClientePruebas.RedirigeA(cambio, "/perfil"), $"{(int)cambio.StatusCode} {cambio.Headers.Location} {await cambio.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)}");
        using var actual = await navegadorA.GetAsync("/perfil");
        Assert.Equal(System.Net.HttpStatusCode.OK, actual.StatusCode);
        using var otra = await navegadorB.GetAsync("/perfil");
        Assert.True(ClientePruebas.RedirigeA(otra, "/cuenta/iniciar-sesion"));
    }

    [Fact]
    public async Task UsuarioConCambioObligatorio_SoloPuedeCambiarContrasenaOSalir()
    {
        var correo = $"oblig-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo, debeCambiarContrasena: true);
        using var cliente = _fabrica.CrearCliente();

        using var login = await cliente.IniciarSesionAsync(correo);
        Assert.True(ClientePruebas.RedirigeA(login, "/cuenta/cambiar-contrasena-obligatoria"));

        using var perfil = await cliente.GetAsync("/perfil");
        Assert.True(ClientePruebas.RedirigeA(perfil, "/cuenta/cambiar-contrasena-obligatoria"));

        using var cambio = await cliente.PostFormAsync(
            "/cuenta/cambiar-contrasena-obligatoria",
            "/cuenta/cambiar-contrasena-obligatoria",
            new Dictionary<string, string>
            {
                ["ContrasenaActual"] = FabricaAplicacionPruebas.ContrasenaPrueba,
                ["NuevaContrasena"] = "Distinta789",
                ["ConfirmacionContrasena"] = "Distinta789",
            });
        Assert.True(ClientePruebas.RedirigeA(cambio, "/"));

        using var despues = await cliente.GetAsync("/perfil");
        Assert.Equal(System.Net.HttpStatusCode.OK, despues.StatusCode);
    }

    [Fact]
    public async Task SesionInactivaMasDe30Minutos_Expira()
    {
        var correo = $"exp-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo);
        using var cliente = _fabrica.CrearCliente();
        await cliente.IniciarSesionAsync(correo);

        _fabrica.Tiempo.Advance(TimeSpan.FromMinutes(31));

        using var respuesta = await cliente.GetAsync("/perfil");
        Assert.True(ClientePruebas.RedirigeA(respuesta, "/cuenta/iniciar-sesion"));
    }
}
