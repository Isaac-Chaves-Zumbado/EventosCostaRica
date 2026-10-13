using EventosCostaRica.Domain.Usuarios;

namespace EventosCostaRica.UnitTests.Domain;

public sealed class UsuarioAdministracionPruebas
{
    private static readonly Guid Actor = Guid.NewGuid();

    [Fact]
    public void CrearPorAdministrador_QuedaActivoConRolYCambioObligatorio()
    {
        var usuario = Usuario.CrearPorAdministrador("Ana", "Pérez", "ana@b.cr", RolUsuario.Administrador, Utilidades.AhoraCostaRica).Valor!;

        Assert.True(usuario.Activo);
        Assert.Equal(RolUsuario.Administrador, usuario.Rol);
        Assert.True(usuario.DebeCambiarContrasena);
    }

    [Fact]
    public void ActualizarDatos_Valido_CambiaNombreYCorreo()
    {
        var usuario = Cliente();

        var resultado = usuario.ActualizarDatos("Luis", "Mora", " luis@b.cr ");

        Assert.True(resultado.EsCorrecto);
        Assert.Equal("luis@b.cr", usuario.Correo);
    }

    [Fact]
    public void ActualizarDatos_CorreoInvalido_Falla() =>
        Assert.False(Cliente().ActualizarDatos("Luis", "Mora", "sin-arroba").EsCorrecto);

    [Fact]
    public void CambiarRol_ClienteAAdministrador_Permitido()
    {
        var usuario = Cliente();

        Assert.True(usuario.CambiarRol(RolUsuario.Administrador, Actor, 1).EsCorrecto);
        Assert.Equal(RolUsuario.Administrador, usuario.Rol);
    }

    [Fact]
    public void CambiarRol_QuitarsePropioRol_Falla()
    {
        var admin = Administrador(Actor);

        var resultado = admin.CambiarRol(RolUsuario.Cliente, Actor, 3);

        Assert.Equal(Usuario.MensajeQuitarsePropioRol, resultado.Mensaje);
        Assert.Equal(RolUsuario.Administrador, admin.Rol);
    }

    [Fact]
    public void CambiarRol_UltimoAdministrador_Falla()
    {
        var admin = Administrador(Guid.NewGuid());

        Assert.Equal(Usuario.MensajeUltimoAdministrador, admin.CambiarRol(RolUsuario.Cliente, Actor, 1).Mensaje);
    }

    [Fact]
    public void CambiarRol_PropiaCuentaTienePrecedenciaSobreUltimoAdmin() =>
        Assert.Equal(Usuario.MensajeQuitarsePropioRol, Administrador(Actor).CambiarRol(RolUsuario.Cliente, Actor, 1).Mensaje);

    [Fact]
    public void CambiarRol_ConOtroAdminActivo_Permitido() =>
        Assert.True(Administrador(Guid.NewGuid()).CambiarRol(RolUsuario.Cliente, Actor, 2).EsCorrecto);

    [Fact]
    public void Desactivar_PropiaCuenta_Falla() =>
        Assert.Equal(Usuario.MensajeDesactivarsePropiaCuenta, Administrador(Actor).Desactivar(Actor, 5).Mensaje);

    [Fact]
    public void Desactivar_UltimoAdministrador_Falla() =>
        Assert.Equal(Usuario.MensajeUltimoAdministrador, Administrador(Guid.NewGuid()).Desactivar(Actor, 1).Mensaje);

    [Fact]
    public void Desactivar_Cliente_Permitido()
    {
        var usuario = Cliente();

        Assert.True(usuario.Desactivar(Actor, 1).EsCorrecto);
        Assert.False(usuario.Activo);
    }

    [Fact]
    public void Reactivar_Activo_Falla() =>
        Assert.Equal("El usuario ya está activo", Cliente().Reactivar().Mensaje);

    [Fact]
    public void Reactivar_Desactivado_Permitido()
    {
        var usuario = Cliente();
        usuario.Desactivar(Actor, 1);

        Assert.True(usuario.Reactivar().EsCorrecto);
        Assert.True(usuario.Activo);
    }

    [Fact]
    public void ValidarRestablecimiento_PropiaCuenta_Falla() =>
        Assert.Equal(Usuario.MensajeRestablecerPropia, Administrador(Actor).ValidarRestablecimiento(Actor).Mensaje);

    [Fact]
    public void ValidarRestablecimiento_OtraCuenta_Permitido() =>
        Assert.True(Cliente().ValidarRestablecimiento(Actor).EsCorrecto);

    [Fact]
    public void MarcarCambioObligatorio_PoneLaMarca()
    {
        var usuario = Cliente();

        usuario.MarcarCambioObligatorio();

        Assert.True(usuario.DebeCambiarContrasena);
    }

    private static Usuario Cliente() =>
        Usuario.Reconstituir(Guid.NewGuid(), "Ana", "Pérez", "ana@b.cr", RolUsuario.Cliente, true, false, Utilidades.AhoraCostaRica);

    private static Usuario Administrador(Guid id) =>
        Usuario.Reconstituir(id, "Admin", "Uno", "admin@b.cr", RolUsuario.Administrador, true, false, Utilidades.AhoraCostaRica);
}
