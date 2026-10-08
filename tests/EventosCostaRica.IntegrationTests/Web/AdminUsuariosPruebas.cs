using System.Net;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.IntegrationTests.Web;

/// <summary>Cambio de rol, desactivación y restablecimiento de punta a punta (spec 002 US3-US5).</summary>
public sealed class AdminUsuariosPruebas : IClassFixture<FabricaAplicacionPruebas>
{
    private readonly FabricaAplicacionPruebas _fabrica;

    public AdminUsuariosPruebas(FabricaAplicacionPruebas fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task CambioDeRol_AplicaEnLaSiguienteAccionSinCerrarSesion()
    {
        var correo = $"rol-{Guid.NewGuid():N}@pruebas.test";
        var cuenta = await _fabrica.CrearUsuarioAsync(correo);
        using var usuario = _fabrica.CrearCliente();
        await usuario.IniciarSesionAsync(correo);
        using var antes = await usuario.GetAsync("/admin");
        Assert.True(ClientePruebas.RedirigeA(antes, "/cuenta/acceso-denegado"));

        using var admin = await AdminAsync();
        using var edicion = await admin.PostFormAsync($"/admin/usuarios/{cuenta.Id}/editar", $"/admin/usuarios/{cuenta.Id}/editar", new Dictionary<string, string>
        {
            ["Nombre"] = "Persona",
            ["Apellidos"] = "De Prueba",
            ["Correo"] = correo,
            ["Rol"] = "Administrador",
        });
        Assert.True(ClientePruebas.RedirigeA(edicion, "/admin/usuarios"));

        // El principal se reconstruye cuando pasa el intervalo de validación (cero): basta que avance el reloj.
        _fabrica.Tiempo.Advance(TimeSpan.FromSeconds(1));
        using var despues = await usuario.GetAsync("/admin");
        Assert.Equal(HttpStatusCode.OK, despues.StatusCode);
    }

    [Fact]
    public async Task Desactivar_CierraLaSesionAbiertaYReactivarPermiteEntrar()
    {
        var correo = $"des-{Guid.NewGuid():N}@pruebas.test";
        var cuenta = await _fabrica.CrearUsuarioAsync(correo);
        using var usuario = _fabrica.CrearCliente();
        await usuario.IniciarSesionAsync(correo);

        using var admin = await AdminAsync();
        using var desactivacion = await admin.PostFormAsync("/admin/usuarios", $"/admin/usuarios/{cuenta.Id}/desactivar", []);
        Assert.True(ClientePruebas.RedirigeA(desactivacion, "/admin/usuarios"));

        using var expulsado = await usuario.GetAsync("/perfil");
        Assert.True(ClientePruebas.RedirigeA(expulsado, "/cuenta/iniciar-sesion"));
        Assert.Contains("motivo=desactivada", expulsado.Headers.Location!.OriginalString, StringComparison.Ordinal);
        using var login = await usuario.IniciarSesionAsync(correo);
        Assert.Contains(ServicioCuenta.MensajeDesactivada, await login.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);

        using var reactivacion = await admin.PostFormAsync("/admin/usuarios", $"/admin/usuarios/{cuenta.Id}/reactivar", []);
        using var reingreso = await usuario.IniciarSesionAsync(correo);
        Assert.True(ClientePruebas.RedirigeA(reingreso, "/"));
    }

    [Fact]
    public async Task Restablecer_DesbloqueaCierraSesionesYExigeCambio()
    {
        var correo = $"rest-{Guid.NewGuid():N}@pruebas.test";
        var cuenta = await _fabrica.CrearUsuarioAsync(correo);
        using var sesionAbierta = _fabrica.CrearCliente();
        await sesionAbierta.IniciarSesionAsync(correo);
        using var atacante = _fabrica.CrearCliente();
        for (var i = 0; i < 5; i++)
        {
            using var _ = await atacante.IniciarSesionAsync(correo, "Incorrecta1");
        }

        using var admin = await AdminAsync();
        using var restablecer = await admin.PostFormAsync(
            $"/admin/usuarios/{cuenta.Id}/restablecer-contrasena",
            $"/admin/usuarios/{cuenta.Id}/restablecer-contrasena",
            new Dictionary<string, string>
            {
                ["Formulario.NuevaContrasena"] = "Temporal789",
                ["Formulario.ConfirmacionContrasena"] = "Temporal789",
            });
        Assert.True(ClientePruebas.RedirigeA(restablecer, "/admin/usuarios"));

        using var cerrada = await sesionAbierta.GetAsync("/perfil");
        Assert.True(ClientePruebas.RedirigeA(cerrada, "/cuenta/iniciar-sesion"));
        var bloqueo = await _fabrica.ConContextoAsync(c => c.Users.Where(u => u.Id == cuenta.Id).Select(u => u.LockoutEnd).SingleAsync(TestContext.Current.CancellationToken));
        Assert.Null(bloqueo);

        using var nuevo = _fabrica.CrearCliente();
        using var login = await nuevo.IniciarSesionAsync(correo, "Temporal789");
        Assert.True(ClientePruebas.RedirigeA(login, "/cuenta/cambiar-contrasena-obligatoria"));
    }

    [Fact]
    public async Task CrearAdministrador_DebeCambiarContrasenaYLuegoVeAdministracion()
    {
        var correo = $"nuevoadmin-{Guid.NewGuid():N}@pruebas.test";
        using var admin = await AdminAsync();
        using var creacion = await admin.PostFormAsync("/admin/usuarios/crear", "/admin/usuarios/crear", new Dictionary<string, string>
        {
            ["Nombre"] = "Nuevo",
            ["Apellidos"] = "Admin",
            ["Correo"] = correo,
            ["Rol"] = "Administrador",
            ["Contrasena"] = "Temporal123",
            ["ConfirmacionContrasena"] = "Temporal123",
        });
        Assert.True(ClientePruebas.RedirigeA(creacion, "/admin/usuarios"));

        using var nuevo = _fabrica.CrearCliente();
        using var login = await nuevo.IniciarSesionAsync(correo, "Temporal123");
        Assert.True(ClientePruebas.RedirigeA(login, "/cuenta/cambiar-contrasena-obligatoria"));
        using var cambio = await nuevo.PostFormAsync("/cuenta/cambiar-contrasena-obligatoria", "/cuenta/cambiar-contrasena-obligatoria", new Dictionary<string, string>
        {
            ["ContrasenaActual"] = "Temporal123",
            ["NuevaContrasena"] = "Definitiva456",
            ["ConfirmacionContrasena"] = "Definitiva456",
        });
        Assert.True(ClientePruebas.RedirigeA(cambio, "/"));
        Assert.Contains("Administración", await nuevo.GetHtmlAsync("/"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestablecerPropiaContrasena_RedirigeConAviso()
    {
        var adminId = await _fabrica.ConContextoAsync(c => c.Users.Where(u => u.Email == FabricaAplicacionPruebas.CorreoAdmin).Select(u => u.Id).SingleAsync(TestContext.Current.CancellationToken));
        using var admin = await AdminAsync();

        using var respuesta = await admin.GetAsync($"/admin/usuarios/{adminId}/restablecer-contrasena");

        Assert.True(ClientePruebas.RedirigeA(respuesta, "/admin/usuarios"));
    }

    [Fact]
    public async Task CorreoDeUsuarioDesactivado_NoSePuedeReutilizar()
    {
        var correo = $"inact-{Guid.NewGuid():N}@pruebas.test";
        await _fabrica.CrearUsuarioAsync(correo, activo: false);
        using var admin = await AdminAsync();

        using var creacion = await admin.PostFormAsync("/admin/usuarios/crear", "/admin/usuarios/crear", new Dictionary<string, string>
        {
            ["Nombre"] = "Otro",
            ["Apellidos"] = "Usuario",
            ["Correo"] = correo,
            ["Rol"] = "Cliente",
            ["Contrasena"] = "Temporal123",
            ["ConfirmacionContrasena"] = "Temporal123",
        });

        Assert.Contains(ServicioCuenta.MensajeCorreoDuplicado, await creacion.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    private async Task<ClientePruebas> AdminAsync()
    {
        var cliente = _fabrica.CrearCliente();
        await cliente.IniciarSesionAsync(FabricaAplicacionPruebas.CorreoAdmin);
        return cliente;
    }
}
