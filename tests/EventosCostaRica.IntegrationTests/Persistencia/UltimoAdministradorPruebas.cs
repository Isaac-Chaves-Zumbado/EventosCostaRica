using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Usuarios;
using EventosCostaRica.Domain.Usuarios;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Persistencia;

public sealed class UltimoAdministradorPruebas
{
    [Fact]
    public async Task DesactivacionesMutuasConcurrentes_SiempreQuedaUnAdministradorActivo()
    {
        await using var fabrica = new FabricaArchivoPruebas();
        var adminA = await fabrica.ConContextoAsync(c => c.Users.SingleAsync(u => u.Email == FabricaAplicacionPruebas.CorreoAdmin, TestContext.Current.CancellationToken));
        var adminB = await fabrica.CrearUsuarioAsync("admin-b@pruebas.test", Roles.Administrador);

        var resultados = await Task.WhenAll(
            DesactivarAsync(fabrica, actor: adminA.Id, objetivo: adminB.Id),
            DesactivarAsync(fabrica, actor: adminB.Id, objetivo: adminA.Id));

        var activos = await fabrica.ConContextoAsync(c =>
            (from u in c.Users
             join ur in c.UserRoles on u.Id equals ur.UserId
             join r in c.Roles on ur.RoleId equals r.Id
             where r.Name == Roles.Administrador && u.Activo
             select u.Id).CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, activos);
        Assert.Single(resultados, r => r.EsCorrecto);
        Assert.Single(resultados, r => !r.EsCorrecto
            && (r.Mensaje == Usuario.MensajeUltimoAdministrador || r.Codigo == CodigosRespuesta.Conflicto));
    }

    private static async Task<Respuesta<bool>> DesactivarAsync(FabricaArchivoPruebas fabrica, Guid actor, Guid objetivo)
    {
        await using var scope = fabrica.Services.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<IServicioAdministracionUsuarios>();
        return await servicio.DesactivarAsync(actor, objetivo, TestContext.Current.CancellationToken);
    }
}
