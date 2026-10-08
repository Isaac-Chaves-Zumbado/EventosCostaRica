using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Usuarios;
using NSubstitute;

namespace EventosCostaRica.UnitTests.Application;

public sealed class ServicioCuentaPruebas
{
    private readonly IServicioIdentidad _identidad = Substitute.For<IServicioIdentidad>();
    private readonly IRepositorioUsuarios _usuarios = Substitute.For<IRepositorioUsuarios>();
    private readonly ServicioCuenta _servicio;

    public ServicioCuentaPruebas()
    {
        var (reloj, _) = Utilidades.CrearReloj();
        _servicio = new ServicioCuenta(
            _identidad,
            _usuarios,
            new IniciarSesionDtoValidador(),
            new RegistroClienteDtoValidador(),
            new CambiarContrasenaDtoValidador(),
            Utilidades.CrearMapper(new PerfilMapeoCuentas()),
            reloj);
    }

    [Theory]
    [InlineData(EstadoInicioSesion.CredencialesInvalidas, 401, ServicioCuenta.MensajeCredencialesInvalidas)]
    [InlineData(EstadoInicioSesion.Bloqueado, 403, ServicioCuenta.MensajeBloqueada)]
    [InlineData(EstadoInicioSesion.Desactivado, 403, ServicioCuenta.MensajeDesactivada)]
    public async Task IniciarSesion_TraduceElResultadoDeIdentidad(EstadoInicioSesion estado, int codigo, string mensaje)
    {
        _identidad.IniciarSesionAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ResultadoInicioSesion(estado));

        var respuesta = await _servicio.IniciarSesionAsync(Credenciales(), TestContext.Current.CancellationToken);

        Assert.Equal(codigo, respuesta.Codigo);
        Assert.Equal(mensaje, respuesta.Mensaje);
    }

    [Fact]
    public async Task IniciarSesion_Exitoso_DevuelveLaSesion()
    {
        var sesion = new SesionDto(Guid.NewGuid(), "Ana Pérez", RolUsuario.Cliente, false);
        _identidad.IniciarSesionAsync("ana@correo.cr", "Segura123", Arg.Any<CancellationToken>())
            .Returns(new ResultadoInicioSesion(EstadoInicioSesion.Exitoso, sesion));

        var respuesta = await _servicio.IniciarSesionAsync(Credenciales(" ana@correo.cr "), TestContext.Current.CancellationToken);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal(sesion, respuesta.Dato);
    }

    [Fact]
    public async Task IniciarSesion_SinDatos_Devuelve400SinLlamarAIdentidad()
    {
        var respuesta = await _servicio.IniciarSesionAsync(new IniciarSesionDto(), TestContext.Current.CancellationToken);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Contains(nameof(IniciarSesionDto.Correo), respuesta.Errores.Keys);
        await _identidad.DidNotReceiveWithAnyArgs().IniciarSesionAsync(default!, default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task CerrarSesion_Devuelve200()
    {
        var respuesta = await _servicio.CerrarSesionAsync(TestContext.Current.CancellationToken);

        Assert.Equal(200, respuesta.Codigo);
        await _identidad.Received(1).CerrarSesionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Registrar_CorreoExistente_Devuelve409()
    {
        _usuarios.ExisteCorreoAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>()).Returns(true);

        var respuesta = await _servicio.RegistrarClienteAsync(Registro(" ANA@correo.cr "), TestContext.Current.CancellationToken);

        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal(ServicioCuenta.MensajeCorreoDuplicado, respuesta.Mensaje);
        await _identidad.DidNotReceiveWithAnyArgs().CrearUsuarioAsync(default!, default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Registrar_Valido_CreaClienteEIniciaSesion()
    {
        _identidad.CrearUsuarioAsync(Arg.Any<Usuario>(), "Segura123", Arg.Any<CancellationToken>()).Returns(Resultado.Exito());

        var respuesta = await _servicio.RegistrarClienteAsync(Registro("ana@correo.cr"), TestContext.Current.CancellationToken);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal(RolUsuario.Cliente, respuesta.Dato!.Rol);
        await _identidad.Received(1).CrearUsuarioAsync(Arg.Is<Usuario>(u => u.Rol == RolUsuario.Cliente), "Segura123", Arg.Any<CancellationToken>());
        await _identidad.Received(1).IniciarSesionDirectaAsync(respuesta.Dato.UsuarioId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Registrar_ChoqueEnLaBase_Devuelve409()
    {
        _identidad.CrearUsuarioAsync(Arg.Any<Usuario>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Resultado.Error(ServicioCuenta.MensajeCorreoDuplicado));

        var respuesta = await _servicio.RegistrarClienteAsync(Registro("ana@correo.cr"), TestContext.Current.CancellationToken);

        Assert.Equal(409, respuesta.Codigo);
    }

    [Fact]
    public async Task Registrar_ContrasenaDebil_Devuelve400()
    {
        var dto = Registro("ana@correo.cr");
        dto.Contrasena = "debil";
        dto.ConfirmacionContrasena = "debil";

        var respuesta = await _servicio.RegistrarClienteAsync(dto, TestContext.Current.CancellationToken);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Contains(nameof(RegistroClienteDto.Contrasena), respuesta.Errores.Keys);
    }

    [Fact]
    public async Task CambioObligatorio_NuevaIgualALaActual_Devuelve400()
    {
        var dto = new CambiarContrasenaDto { ContrasenaActual = "Segura123", NuevaContrasena = "Segura123", ConfirmacionContrasena = "Segura123" };

        var respuesta = await _servicio.CambiarContrasenaObligatoriaAsync(Guid.NewGuid(), dto, TestContext.Current.CancellationToken);

        Assert.Equal(400, respuesta.Codigo);
    }

    [Fact]
    public async Task CambioObligatorio_Valido_QuitaLaMarcaYRefrescaLaSesion()
    {
        var usuario = Usuario.Reconstituir(Guid.NewGuid(), "Ana", "Pérez", "a@b.cr", RolUsuario.Cliente, true, true, Utilidades.AhoraCostaRica);
        _usuarios.ObtenerPorIdAsync(usuario.Id, Arg.Any<CancellationToken>()).Returns(usuario);
        _identidad.CambiarContrasenaAsync(usuario.Id, "Asignada123", "Nueva12345", Arg.Any<CancellationToken>()).Returns(Resultado.Exito());
        _identidad.ActualizarDatosAsync(usuario, Arg.Any<CancellationToken>()).Returns(Resultado.Exito());
        var dto = new CambiarContrasenaDto { ContrasenaActual = "Asignada123", NuevaContrasena = "Nueva12345", ConfirmacionContrasena = "Nueva12345" };

        var respuesta = await _servicio.CambiarContrasenaObligatoriaAsync(usuario.Id, dto, TestContext.Current.CancellationToken);

        Assert.Equal(200, respuesta.Codigo);
        Assert.False(usuario.DebeCambiarContrasena);
        await _identidad.Received(1).RefrescarSesionAsync(usuario.Id, Arg.Any<CancellationToken>());
    }

    private static IniciarSesionDto Credenciales(string correo = "ana@correo.cr") =>
        new() { Correo = correo, Contrasena = "Segura123" };

    private static RegistroClienteDto Registro(string correo) => new()
    {
        Nombre = "Ana",
        Apellidos = "Pérez",
        Correo = correo,
        Contrasena = "Segura123",
        ConfirmacionContrasena = "Segura123",
    };
}
