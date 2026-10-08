using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Usuarios;
using NSubstitute;

namespace EventosCostaRica.UnitTests.Application;

public sealed class ServicioPerfilPruebas
{
    private readonly IRepositorioUsuarios _usuarios = Substitute.For<IRepositorioUsuarios>();
    private readonly IServicioIdentidad _identidad = Substitute.For<IServicioIdentidad>();
    private readonly ServicioPerfil _servicio;
    private readonly Usuario _usuario = Usuario.Reconstituir(Guid.NewGuid(), "Ana", "Pérez", "a@b.cr", RolUsuario.Cliente, true, false, Utilidades.AhoraCostaRica);

    public ServicioPerfilPruebas()
    {
        _servicio = new ServicioPerfil(
            _usuarios,
            _identidad,
            new ActualizarPerfilDtoValidador(),
            new CambiarContrasenaDtoValidador(),
            Utilidades.CrearMapper(new PerfilMapeoCuentas()));
        _usuarios.ObtenerPorIdAsync(_usuario.Id, Arg.Any<CancellationToken>()).Returns(_usuario);
    }

    [Fact]
    public async Task ObtenerPerfil_Inexistente_Devuelve404()
    {
        var respuesta = await _servicio.ObtenerPerfilAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        Assert.Equal(404, respuesta.Codigo);
    }

    [Fact]
    public async Task ObtenerPerfil_Existente_DevuelveDatos()
    {
        var respuesta = await _servicio.ObtenerPerfilAsync(_usuario.Id, TestContext.Current.CancellationToken);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("a@b.cr", respuesta.Dato!.Correo);
    }

    [Fact]
    public async Task ActualizarPerfil_Valido_Devuelve200YPerfilActualizado()
    {
        _identidad.ActualizarDatosAsync(_usuario, Arg.Any<CancellationToken>()).Returns(Resultado.Exito());

        var respuesta = await _servicio.ActualizarPerfilAsync(_usuario.Id, new ActualizarPerfilDto { Nombre = "Luisa", Apellidos = "Mora" }, TestContext.Current.CancellationToken);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("Perfil actualizado", respuesta.Mensaje);
        Assert.Equal("Luisa", respuesta.Dato!.Nombre);
    }

    [Fact]
    public async Task ActualizarPerfil_Invalido_Devuelve400()
    {
        var respuesta = await _servicio.ActualizarPerfilAsync(_usuario.Id, new ActualizarPerfilDto { Nombre = " ", Apellidos = "Mora" }, TestContext.Current.CancellationToken);

        Assert.Equal(400, respuesta.Codigo);
    }

    [Fact]
    public async Task CambiarContrasena_ActualIncorrecta_Devuelve400ConMensaje()
    {
        _identidad.CambiarContrasenaAsync(_usuario.Id, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Resultado.Error("La contraseña actual no es correcta"));
        var dto = new CambiarContrasenaDto { ContrasenaActual = "Mala1234", NuevaContrasena = "Nueva1234", ConfirmacionContrasena = "Nueva1234" };

        var respuesta = await _servicio.CambiarContrasenaAsync(_usuario.Id, dto, TestContext.Current.CancellationToken);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal("La contraseña actual no es correcta", respuesta.Mensaje);
    }

    [Fact]
    public async Task CambiarContrasena_Inexistente_Devuelve404()
    {
        var dto = new CambiarContrasenaDto { ContrasenaActual = "Actual123", NuevaContrasena = "Nueva1234", ConfirmacionContrasena = "Nueva1234" };

        var respuesta = await _servicio.CambiarContrasenaAsync(Guid.NewGuid(), dto, TestContext.Current.CancellationToken);

        Assert.Equal(404, respuesta.Codigo);
    }

    [Fact]
    public async Task CambiarContrasena_Valida_Devuelve200()
    {
        _identidad.CambiarContrasenaAsync(_usuario.Id, "Actual123", "Nueva1234", Arg.Any<CancellationToken>()).Returns(Resultado.Exito());
        var dto = new CambiarContrasenaDto { ContrasenaActual = "Actual123", NuevaContrasena = "Nueva1234", ConfirmacionContrasena = "Nueva1234" };

        var respuesta = await _servicio.CambiarContrasenaAsync(_usuario.Id, dto, TestContext.Current.CancellationToken);

        Assert.Equal(200, respuesta.Codigo);
    }
}
