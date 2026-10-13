using EventosCostaRica.Infrastructure.Semilla;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Persistencia;

public sealed class MigracionesPruebas
{
    [Fact]
    public void Migraciones_SeAplicanSobreSqliteEnMemoria()
    {
        using var baseDatos = new BaseDatosSqliteEnMemoria();
        using var contexto = baseDatos.CrearContexto();

        Assert.Empty(contexto.Database.GetPendingMigrations());
        Assert.NotEmpty(contexto.Database.GetAppliedMigrations());
    }

    [Fact]
    public async Task Inicializador_CreaRolesYAdminUnaSolaVez()
    {
        await using var fabrica = new FabricaAplicacionPruebas();
        _ = fabrica.Server;

        await using (var scope = fabrica.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<InicializadorBaseDatos>().InicializarAsync(TestContext.Current.CancellationToken);
        }

        var roles = await fabrica.ConContextoAsync(c => c.Roles.CountAsync(TestContext.Current.CancellationToken));
        var usuarios = await fabrica.ConContextoAsync(c => c.Users.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(2, roles);
        Assert.Equal(1, usuarios);
    }
}
