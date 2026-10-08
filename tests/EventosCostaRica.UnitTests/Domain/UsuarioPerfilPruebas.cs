using EventosCostaRica.Domain.Usuarios;

namespace EventosCostaRica.UnitTests.Domain;

public sealed class UsuarioPerfilPruebas
{
    [Fact]
    public void ActualizarPerfil_ConDatosValidos_RecortaYActualiza()
    {
        var usuario = Crear();

        var resultado = usuario.ActualizarPerfil("  Luis ", " Rojas ");

        Assert.True(resultado.EsCorrecto);
        Assert.Equal("Luis", usuario.Nombre);
        Assert.Equal("Rojas", usuario.Apellidos);
    }

    [Theory]
    [InlineData("", "Rojas")]
    [InlineData("Luis", "  ")]
    public void ActualizarPerfil_ConVacios_FallaSinCambios(string nombre, string apellidos)
    {
        var usuario = Crear();

        var resultado = usuario.ActualizarPerfil(nombre, apellidos);

        Assert.False(resultado.EsCorrecto);
        Assert.Equal("Ana", usuario.Nombre);
    }

    [Fact]
    public void ActualizarPerfil_ConMasDe100Caracteres_Falla() =>
        Assert.False(Crear().ActualizarPerfil(new string('a', 101), "Rojas").EsCorrecto);

    [Fact]
    public void MarcarContrasenaCambiada_QuitaLaMarca()
    {
        var usuario = Usuario.Reconstituir(Guid.NewGuid(), "Ana", "Pérez", "a@b.cr", RolUsuario.Cliente, true, true, Utilidades.AhoraCostaRica);

        usuario.MarcarContrasenaCambiada();

        Assert.False(usuario.DebeCambiarContrasena);
    }

    private static Usuario Crear() =>
        Usuario.RegistrarCliente("Ana", "Pérez", "a@b.cr", Utilidades.AhoraCostaRica).Valor!;
}
