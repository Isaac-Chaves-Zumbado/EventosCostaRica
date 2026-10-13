using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Domain.Usuarios;

namespace EventosCostaRica.UnitTests.Domain;

public sealed class UsuarioRegistroPruebas
{
    private static readonly DateTime Ahora = Utilidades.AhoraCostaRica;

    [Fact]
    public void RegistrarCliente_ConDatosValidos_CreaClienteActivoSinCambioObligatorio()
    {
        var resultado = Usuario.RegistrarCliente("  Ana ", " Pérez ", "  ana@correo.cr ", Ahora);

        Assert.True(resultado.EsCorrecto);
        var usuario = resultado.Valor!;
        Assert.Equal("Ana", usuario.Nombre);
        Assert.Equal("Pérez", usuario.Apellidos);
        Assert.Equal("ana@correo.cr", usuario.Correo);
        Assert.Equal(RolUsuario.Cliente, usuario.Rol);
        Assert.True(usuario.Activo);
        Assert.False(usuario.DebeCambiarContrasena);
        Assert.Equal(Ahora, usuario.FechaRegistro);
    }

    [Theory]
    [InlineData("", "Pérez")]
    [InlineData("   ", "Pérez")]
    [InlineData("Ana", "")]
    [InlineData("Ana", "   ")]
    public void RegistrarCliente_ConNombreOApellidosVacios_Falla(string nombre, string apellidos) =>
        Assert.False(Usuario.RegistrarCliente(nombre, apellidos, "ana@correo.cr", Ahora).EsCorrecto);

    [Fact]
    public void RegistrarCliente_AceptaLimitesDeLongitud()
    {
        Assert.True(Usuario.RegistrarCliente("A", new string('b', 100), "a@b.cr", Ahora).EsCorrecto);
        Assert.False(Usuario.RegistrarCliente(new string('a', 101), "B", "a@b.cr", Ahora).EsCorrecto);
    }

    [Fact]
    public void RegistrarCliente_ConCorreoMayorA150_Falla()
    {
        var correo = new string('a', 145) + "@b.com";

        Assert.False(Usuario.RegistrarCliente("Ana", "Pérez", correo, Ahora).EsCorrecto);
    }

    [Theory]
    [InlineData("sinarroba.com")]
    [InlineData("a@b")]
    [InlineData("a b@c.com")]
    public void RegistrarCliente_ConCorreoInvalido_Falla(string correo) =>
        Assert.False(Usuario.RegistrarCliente("Ana", "Pérez", correo, Ahora).EsCorrecto);

    [Fact]
    public void Validador_RegistroValido_NoTieneErrores()
    {
        var resultado = new RegistroClienteDtoValidador().Validate(RegistroValido());

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData("Corta1", "8 caracteres")]
    [InlineData("sinmayuscula1", "mayúscula")]
    [InlineData("SINMINUSCULA1", "minúscula")]
    [InlineData("SinNumeroAqui", "número")]
    public void Validador_ContrasenaQueIncumplePolitica_IndicaLaRegla(string contrasena, string fragmento)
    {
        var dto = RegistroValido();
        dto.Contrasena = contrasena;
        dto.ConfirmacionContrasena = contrasena;

        var resultado = new RegistroClienteDtoValidador().Validate(dto);

        Assert.Contains(resultado.Errors, e => e.ErrorMessage.Contains(fragmento, StringComparison.Ordinal));
    }

    [Fact]
    public void Validador_ConfirmacionDistinta_DiceQueNoCoinciden()
    {
        var dto = RegistroValido();
        dto.ConfirmacionContrasena = "OtraClave123";

        var resultado = new RegistroClienteDtoValidador().Validate(dto);

        Assert.Contains(resultado.Errors, e => e.ErrorMessage == "Las contraseñas no coinciden.");
    }

    [Fact]
    public void Validador_NombreConSoloEspaciosOMasDe100_Falla()
    {
        var dto = RegistroValido();
        dto.Nombre = "   ";
        dto.Apellidos = new string('x', 101);

        var resultado = new RegistroClienteDtoValidador().Validate(dto);

        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(RegistroClienteDto.Nombre));
        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(RegistroClienteDto.Apellidos));
    }

    private static RegistroClienteDto RegistroValido() => new()
    {
        Nombre = "Ana",
        Apellidos = "Pérez",
        Correo = "ana@correo.cr",
        Contrasena = "Segura123",
        ConfirmacionContrasena = "Segura123",
    };
}
