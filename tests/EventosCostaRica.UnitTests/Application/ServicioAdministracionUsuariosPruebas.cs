using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Application.Usuarios;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Usuarios;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace EventosCostaRica.UnitTests.Application;

public sealed class ServicioAdministracionUsuariosPruebas
{
    private static readonly Guid Actor = Guid.NewGuid();
    private readonly IRepositorioUsuarios _usuarios = Substitute.For<IRepositorioUsuarios>();
    private readonly IServicioIdentidad _identidad = Substitute.For<IServicioIdentidad>();
    private readonly IUnidadDeTrabajo _unidad = Substitute.For<IUnidadDeTrabajo>();
    private readonly ITransaccion _transaccion = Substitute.For<ITransaccion>();
    private readonly ServicioAdministracionUsuarios _servicio;

    public ServicioAdministracionUsuariosPruebas()
    {
        var (reloj, _) = Utilidades.CrearReloj();
        _unidad.IniciarTransaccionAsync(Arg.Any<CancellationToken>()).Returns(_transaccion);
        _identidad.ActualizarDatosAsync(Arg.Any<Usuario>(), Arg.Any<CancellationToken>()).Returns(Resultado.Exito());
        _servicio = new ServicioAdministracionUsuarios(
            _usuarios,
            _identidad,
            _unidad,
            Utilidades.CrearMapper(new PerfilMapeoUsuarios()),
            reloj,
            new FiltroUsuariosDtoValidador(),
            new CrearUsuarioDtoValidador(),
            new EditarUsuarioDtoValidador(),
            new RestablecerContrasenaDtoValidador());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---- Listar (US1)

    [Fact]
    public async Task Listar_ListaVacia_Devuelve200()
    {
        _usuarios.ListarAsync(Arg.Any<FiltroUsuariosDto>(), Arg.Any<CancellationToken>())
            .Returns(new ResultadoPaginado<UsuarioListadoDto>([], 1, 10, 0));

        var respuesta = await _servicio.ListarAsync(new FiltroUsuariosDto(), Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Empty(respuesta.Dato!.Elementos);
    }

    [Fact]
    public async Task Listar_BusquedaMayorA100_Devuelve400()
    {
        var respuesta = await _servicio.ListarAsync(new FiltroUsuariosDto { Busqueda = new string('a', 101) }, Ct);

        Assert.Equal(400, respuesta.Codigo);
    }

    [Fact]
    public async Task Obtener_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.ObtenerAsync(Guid.NewGuid(), Ct)).Codigo);

    // ---- Crear (US2)

    [Fact]
    public async Task Crear_CorreoExistente_Devuelve409()
    {
        _usuarios.ExisteCorreoAsync("ana@b.cr", null, Arg.Any<CancellationToken>()).Returns(true);

        var respuesta = await _servicio.CrearAsync(Creacion(), Ct);

        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal(ServicioCuenta.MensajeCorreoDuplicado, respuesta.Mensaje);
    }

    [Fact]
    public async Task Crear_ConfirmacionDistinta_Devuelve400()
    {
        var dto = Creacion();
        dto.ConfirmacionContrasena = "Otra12345";

        Assert.Equal(400, (await _servicio.CrearAsync(dto, Ct)).Codigo);
    }

    [Fact]
    public async Task Crear_Valido_CreaConCambioObligatorio()
    {
        _identidad.CrearUsuarioAsync(Arg.Any<Usuario>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Resultado.Exito());

        var respuesta = await _servicio.CrearAsync(Creacion(), Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("Usuario creado", respuesta.Mensaje);
        await _identidad.Received(1).CrearUsuarioAsync(
            Arg.Is<Usuario>(u => u.DebeCambiarContrasena && u.Rol == RolUsuario.Administrador), "Temporal123", Arg.Any<CancellationToken>());
    }

    // ---- Editar (US3)

    [Fact]
    public async Task Editar_Inexistente_Devuelve404SinConfirmar()
    {
        var respuesta = await _servicio.EditarAsync(Actor, Guid.NewGuid(), Edicion(RolUsuario.Cliente), Ct);

        Assert.Equal(404, respuesta.Codigo);
        await _transaccion.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Editar_CorreoDeOtraCuenta_Devuelve409()
    {
        var usuario = Registrar(Cliente());
        _usuarios.ExisteCorreoAsync(Arg.Any<string>(), usuario.Id, Arg.Any<CancellationToken>()).Returns(true);

        var respuesta = await _servicio.EditarAsync(Actor, usuario.Id, Edicion(RolUsuario.Cliente), Ct);

        Assert.Equal(409, respuesta.Codigo);
        await _transaccion.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Editar_QuitarsePropioRol_Devuelve400SinConfirmar()
    {
        var admin = Registrar(Administrador(Actor));
        _usuarios.ContarAdministradoresActivosAsync(Arg.Any<CancellationToken>()).Returns(2);

        var respuesta = await _servicio.EditarAsync(Actor, admin.Id, Edicion(RolUsuario.Cliente), Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(Usuario.MensajeQuitarsePropioRol, respuesta.Mensaje);
        await _transaccion.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Editar_Valido_ConfirmaYDevuelve200()
    {
        var usuario = Registrar(Cliente());

        var respuesta = await _servicio.EditarAsync(Actor, usuario.Id, Edicion(RolUsuario.Administrador), Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("Usuario actualizado", respuesta.Mensaje);
        await _transaccion.Received(1).ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    // ---- Desactivar y reactivar (US4)

    [Fact]
    public async Task Desactivar_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.DesactivarAsync(Actor, Guid.NewGuid(), Ct)).Codigo);

    [Fact]
    public async Task Desactivar_UltimoAdmin_Devuelve400SinConfirmar()
    {
        var admin = Registrar(Administrador(Guid.NewGuid()));
        _usuarios.ContarAdministradoresActivosAsync(Arg.Any<CancellationToken>()).Returns(1);

        var respuesta = await _servicio.DesactivarAsync(Actor, admin.Id, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(Usuario.MensajeUltimoAdministrador, respuesta.Mensaje);
        await _transaccion.DidNotReceive().ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Desactivar_BaseOcupada_Devuelve409()
    {
        _unidad.IniciarTransaccionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new BaseDatosOcupadaException());

        var respuesta = await _servicio.DesactivarAsync(Actor, Guid.NewGuid(), Ct);

        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal(ServicioAdministracionUsuarios.MensajeOcupado, respuesta.Mensaje);
    }

    [Fact]
    public async Task Desactivar_Valido_InvalidaSesionesYConfirma()
    {
        var usuario = Registrar(Cliente());

        var respuesta = await _servicio.DesactivarAsync(Actor, usuario.Id, Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("Usuario desactivado", respuesta.Mensaje);
        await _identidad.Received(1).InvalidarSesionesAsync(usuario.Id, Arg.Any<CancellationToken>());
        await _transaccion.Received(1).ConfirmarAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reactivar_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.ReactivarAsync(Actor, Guid.NewGuid(), Ct)).Codigo);

    [Fact]
    public async Task Reactivar_YaActivo_Devuelve400()
    {
        var usuario = Registrar(Cliente());

        var respuesta = await _servicio.ReactivarAsync(Actor, usuario.Id, Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal("El usuario ya está activo", respuesta.Mensaje);
    }

    [Fact]
    public async Task Reactivar_Desactivado_Devuelve200()
    {
        var usuario = Registrar(Usuario.Reconstituir(Guid.NewGuid(), "Ana", "Pérez", "ana@b.cr", RolUsuario.Cliente, false, false, Utilidades.AhoraCostaRica));

        var respuesta = await _servicio.ReactivarAsync(Actor, usuario.Id, Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("Usuario reactivado", respuesta.Mensaje);
    }

    // ---- Restablecer (US5)

    [Fact]
    public async Task Restablecer_PropiaCuenta_Devuelve400()
    {
        var admin = Registrar(Administrador(Actor));

        var respuesta = await _servicio.RestablecerContrasenaAsync(Actor, admin.Id, Restablecimiento(), Ct);

        Assert.Equal(400, respuesta.Codigo);
        Assert.Equal(Usuario.MensajeRestablecerPropia, respuesta.Mensaje);
    }

    [Fact]
    public async Task Restablecer_PoliticaIncumplida_Devuelve400()
    {
        var dto = new RestablecerContrasenaDto { NuevaContrasena = "corta", ConfirmacionContrasena = "corta" };

        Assert.Equal(400, (await _servicio.RestablecerContrasenaAsync(Actor, Guid.NewGuid(), dto, Ct)).Codigo);
    }

    [Fact]
    public async Task Restablecer_Inexistente_Devuelve404() =>
        Assert.Equal(404, (await _servicio.RestablecerContrasenaAsync(Actor, Guid.NewGuid(), Restablecimiento(), Ct)).Codigo);

    [Fact]
    public async Task Restablecer_Valido_MarcaCambioObligatorio()
    {
        var usuario = Registrar(Cliente());
        _identidad.RestablecerContrasenaAsync(usuario.Id, "Temporal123", Arg.Any<CancellationToken>()).Returns(Resultado.Exito());

        var respuesta = await _servicio.RestablecerContrasenaAsync(Actor, usuario.Id, Restablecimiento(), Ct);

        Assert.Equal(200, respuesta.Codigo);
        Assert.Equal("Contraseña restablecida", respuesta.Mensaje);
        Assert.True(usuario.DebeCambiarContrasena);
        await _identidad.Received(1).ActualizarDatosAsync(usuario, Arg.Any<CancellationToken>());
    }

    private Usuario Registrar(Usuario usuario)
    {
        _usuarios.ObtenerPorIdAsync(usuario.Id, Arg.Any<CancellationToken>()).Returns(usuario);
        return usuario;
    }

    private static Usuario Cliente() =>
        Usuario.Reconstituir(Guid.NewGuid(), "Ana", "Pérez", "ana@b.cr", RolUsuario.Cliente, true, false, Utilidades.AhoraCostaRica);

    private static Usuario Administrador(Guid id) =>
        Usuario.Reconstituir(id, "Admin", "Uno", "admin@b.cr", RolUsuario.Administrador, true, false, Utilidades.AhoraCostaRica);

    private static CrearUsuarioDto Creacion() => new()
    {
        Nombre = "Ana",
        Apellidos = "Pérez",
        Correo = "ana@b.cr",
        Rol = RolUsuario.Administrador,
        Contrasena = "Temporal123",
        ConfirmacionContrasena = "Temporal123",
    };

    private static EditarUsuarioDto Edicion(RolUsuario rol) => new()
    {
        Nombre = "Ana",
        Apellidos = "Pérez",
        Correo = "ana@b.cr",
        Rol = rol,
    };

    private static RestablecerContrasenaDto Restablecimiento() =>
        new() { NuevaContrasena = "Temporal123", ConfirmacionContrasena = "Temporal123" };
}
