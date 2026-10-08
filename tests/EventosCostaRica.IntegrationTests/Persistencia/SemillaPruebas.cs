using EventosCostaRica.Application.Comun;
using EventosCostaRica.Infrastructure.Semilla;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EventosCostaRica.IntegrationTests.Persistencia;

public sealed class SemillaPruebas
{
    [Fact]
    public async Task SinDemo_SoloExistenRolesYAdministrador()
    {
        await using var fabrica = new FabricaAplicacionPruebas();

        var correos = await fabrica.ConContextoAsync(c => c.Users.Select(u => u.Email).ToListAsync(TestContext.Current.CancellationToken));

        Assert.Equal([FabricaAplicacionPruebas.CorreoAdmin], correos);
    }

    [Fact]
    public async Task ConDemo_CreaDosClientesYEsIdempotente()
    {
        await using var fabrica = new FabricaAplicacionPruebas();
        fabrica.Configuracion["DatosDemo:Habilitado"] = "true";
        fabrica.Configuracion["DatosDemo:ContrasenaClientes"] = FabricaAplicacionPruebas.ContrasenaPrueba;
        _ = fabrica.Server;

        await using (var scope = fabrica.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<InicializadorBaseDatos>().InicializarAsync(TestContext.Current.CancellationToken);
        }

        var clientes = await fabrica.ConContextoAsync(c =>
            (from u in c.Users
             join ur in c.UserRoles on u.Id equals ur.UserId
             join r in c.Roles on ur.RoleId equals r.Id
             where r.Name == Roles.Cliente
             select u.Email).CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(2, clientes);
    }

    [Fact]
    public async Task SinCredencialesDeAdmin_ElArranqueFallaConMensajeClaro()
    {
        await using var fabrica = new FabricaAplicacionPruebas();
        fabrica.Configuracion["AdministradorInicial:Correo"] = string.Empty;
        fabrica.Configuracion["AdministradorInicial:Contrasena"] = string.Empty;

        var error = Assert.Throws<InvalidOperationException>(() => fabrica.Server);

        Assert.Contains("AdministradorInicial", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DemoSinContrasenaDeClientes_ElArranqueFalla()
    {
        await using var fabrica = new FabricaAplicacionPruebas();
        fabrica.Configuracion["DatosDemo:Habilitado"] = "true";

        var error = Assert.ThrowsAny<Exception>(() => fabrica.Server);

        Assert.Contains("ContrasenaClientes", ObtenerMensajes(error), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ContrasenaGuardada_NuncaEsTextoPlano()
    {
        await using var fabrica = new FabricaAplicacionPruebas();

        var hash = await fabrica.ConContextoAsync(c => c.Users.Select(u => u.PasswordHash).SingleAsync(TestContext.Current.CancellationToken));

        Assert.False(string.IsNullOrEmpty(hash));
        Assert.DoesNotContain(FabricaAplicacionPruebas.ContrasenaPrueba, hash, StringComparison.Ordinal);
    }

    private static string ObtenerMensajes(Exception error)
    {
        var mensajes = new List<string>();
        for (var actual = error; actual is not null; actual = actual.InnerException)
        {
            mensajes.Add(actual.Message);
            if (actual is OptionsValidationException validacion)
            {
                mensajes.AddRange(validacion.Failures);
            }
        }

        return string.Join(" | ", mensajes);
    }
}
