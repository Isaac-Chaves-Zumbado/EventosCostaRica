using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.IntegrationTests.Web;

public sealed class BloqueoPruebas : IClassFixture<FabricaAplicacionPruebas>
{
    private readonly FabricaAplicacionPruebas _fabrica;

    public BloqueoPruebas(FabricaAplicacionPruebas fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task CincoFallos_BloqueanYElSextoIntentoCorrectoEsRechazado()
    {
        var correo = $"bloq-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo);
        using var cliente = _fabrica.CrearCliente();

        for (var i = 0; i < 5; i++)
        {
            using var _ = await cliente.IniciarSesionAsync(correo, "Incorrecta1");
        }

        using var sexto = await cliente.IniciarSesionAsync(correo);
        Assert.Contains(ServicioCuenta.MensajeBloqueada, await sexto.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task BloqueoVencido_PermiteEntrar()
    {
        var correo = $"venc-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo);
        using var cliente = _fabrica.CrearCliente();
        for (var i = 0; i < 5; i++)
        {
            using var _ = await cliente.IniciarSesionAsync(correo, "Incorrecta1");
        }

        await _fabrica.ConContextoAsync(async c =>
        {
            var cuenta = await c.Users.SingleAsync(u => u.Email == correo, TestContext.Current.CancellationToken);
            cuenta.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(-1);
            return await c.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        using var respuesta = await cliente.IniciarSesionAsync(correo);
        Assert.True(ClientePruebas.RedirigeA(respuesta, "/"));
    }

    [Fact]
    public async Task CuatroFallosYUnExito_ReinicianElContador()
    {
        var correo = $"reini-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo);
        using var cliente = _fabrica.CrearCliente();
        for (var i = 0; i < 4; i++)
        {
            using var _ = await cliente.IniciarSesionAsync(correo, "Incorrecta1");
        }

        using var exito = await cliente.IniciarSesionAsync(correo);

        Assert.True(ClientePruebas.RedirigeA(exito, "/"));
        var intentos = await _fabrica.ConContextoAsync(c =>
            c.Users.Where(u => u.Email == correo).Select(u => u.AccessFailedCount).SingleAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, intentos);
    }
}
