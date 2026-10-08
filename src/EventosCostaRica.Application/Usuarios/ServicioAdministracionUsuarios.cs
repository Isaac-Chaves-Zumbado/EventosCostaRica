using AutoMapper;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Usuarios;
using FluentValidation;

namespace EventosCostaRica.Application.Usuarios;

/// <summary>Administración de usuarios (spec 002), exclusiva de administradores.</summary>
public interface IServicioAdministracionUsuarios
{
    /// <summary>Lista usuarios con búsqueda, filtros y paginación de 10.</summary>
    /// <param name="filtro">Filtro.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con la página (puede estar vacía); 400 filtro inválido.</returns>
    Task<Respuesta<ResultadoPaginado<UsuarioListadoDto>>> ListarAsync(FiltroUsuariosDto filtro, CancellationToken ct);

    /// <summary>Obtiene el detalle de un usuario.</summary>
    /// <param name="id">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 o 404.</returns>
    Task<Respuesta<UsuarioDetalleDto>> ObtenerAsync(Guid id, CancellationToken ct);

    /// <summary>Crea un usuario de cualquier rol con contraseña temporal.</summary>
    /// <param name="dto">Datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con el id; 400; 409 correo duplicado.</returns>
    Task<Respuesta<Guid>> CrearAsync(CrearUsuarioDto dto, CancellationToken ct);

    /// <summary>Edita datos y rol.</summary>
    /// <param name="actorId">Administrador que edita.</param>
    /// <param name="id">Usuario editado.</param>
    /// <param name="dto">Datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 validación o regla; 404; 409 correo o base ocupada.</returns>
    Task<Respuesta<UsuarioDetalleDto>> EditarAsync(Guid actorId, Guid id, EditarUsuarioDto dto, CancellationToken ct);

    /// <summary>Desactiva un usuario; su sesión cae en la siguiente acción.</summary>
    /// <param name="actorId">Administrador.</param>
    /// <param name="id">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 propia cuenta o último admin; 404; 409 base ocupada.</returns>
    Task<Respuesta<bool>> DesactivarAsync(Guid actorId, Guid id, CancellationToken ct);

    /// <summary>Reactiva un usuario desactivado.</summary>
    /// <param name="actorId">Administrador.</param>
    /// <param name="id">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 ya activo; 404.</returns>
    Task<Respuesta<bool>> ReactivarAsync(Guid actorId, Guid id, CancellationToken ct);

    /// <summary>Restablece la contraseña de otro usuario (temporal, cambio obligatorio).</summary>
    /// <param name="actorId">Administrador.</param>
    /// <param name="id">Usuario.</param>
    /// <param name="dto">Nueva contraseña.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 política o propia cuenta; 404.</returns>
    Task<Respuesta<bool>> RestablecerContrasenaAsync(Guid actorId, Guid id, RestablecerContrasenaDto dto, CancellationToken ct);
}

/// <summary>Implementación de <see cref="IServicioAdministracionUsuarios"/>.</summary>
public sealed class ServicioAdministracionUsuarios : IServicioAdministracionUsuarios
{
    /// <summary>Mensaje de usuario inexistente.</summary>
    public const string MensajeNoEncontrado = "Usuario no encontrado";

    /// <summary>Mensaje cuando la base está ocupada por otra operación.</summary>
    public const string MensajeOcupado = "Otra operación está en curso. Intenta de nuevo.";

    private readonly IRepositorioUsuarios _usuarios;
    private readonly IServicioIdentidad _identidad;
    private readonly IUnidadDeTrabajo _unidad;
    private readonly IMapper _mapper;
    private readonly RelojCostaRica _reloj;
    private readonly IValidator<FiltroUsuariosDto> _validadorFiltro;
    private readonly IValidator<CrearUsuarioDto> _validadorCrear;
    private readonly IValidator<EditarUsuarioDto> _validadorEditar;
    private readonly IValidator<RestablecerContrasenaDto> _validadorRestablecer;

    /// <summary>Crea el servicio.</summary>
    /// <param name="usuarios">Consultas de usuarios.</param>
    /// <param name="identidad">Operaciones de identidad.</param>
    /// <param name="unidad">Unidad de trabajo (transacciones).</param>
    /// <param name="mapper">AutoMapper.</param>
    /// <param name="reloj">Hora de Costa Rica.</param>
    /// <param name="validadorFiltro">Validador del filtro.</param>
    /// <param name="validadorCrear">Validador de creación.</param>
    /// <param name="validadorEditar">Validador de edición.</param>
    /// <param name="validadorRestablecer">Validador de restablecimiento.</param>
    public ServicioAdministracionUsuarios(
        IRepositorioUsuarios usuarios,
        IServicioIdentidad identidad,
        IUnidadDeTrabajo unidad,
        IMapper mapper,
        RelojCostaRica reloj,
        IValidator<FiltroUsuariosDto> validadorFiltro,
        IValidator<CrearUsuarioDto> validadorCrear,
        IValidator<EditarUsuarioDto> validadorEditar,
        IValidator<RestablecerContrasenaDto> validadorRestablecer)
    {
        _usuarios = usuarios;
        _identidad = identidad;
        _unidad = unidad;
        _mapper = mapper;
        _reloj = reloj;
        _validadorFiltro = validadorFiltro;
        _validadorCrear = validadorCrear;
        _validadorEditar = validadorEditar;
        _validadorRestablecer = validadorRestablecer;
    }

    /// <inheritdoc />
    public async Task<Respuesta<ResultadoPaginado<UsuarioListadoDto>>> ListarAsync(FiltroUsuariosDto filtro, CancellationToken ct)
    {
        var validacion = await _validadorFiltro.ValidateAsync(filtro, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<ResultadoPaginado<UsuarioListadoDto>>();
        }

        var pagina = await _usuarios.ListarAsync(filtro, ct);
        return Respuesta<ResultadoPaginado<UsuarioListadoDto>>.Exito(pagina);
    }

    /// <inheritdoc />
    public async Task<Respuesta<UsuarioDetalleDto>> ObtenerAsync(Guid id, CancellationToken ct)
    {
        var usuario = await _usuarios.ObtenerPorIdAsync(id, ct);
        return usuario is null
            ? Respuesta<UsuarioDetalleDto>.NoEncontrado(MensajeNoEncontrado)
            : Respuesta<UsuarioDetalleDto>.Exito(_mapper.Map<UsuarioDetalleDto>(usuario));
    }

    /// <inheritdoc />
    public async Task<Respuesta<Guid>> CrearAsync(CrearUsuarioDto dto, CancellationToken ct)
    {
        var validacion = await _validadorCrear.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<Guid>();
        }

        if (await _usuarios.ExisteCorreoAsync(dto.Correo, null, ct))
        {
            return Respuesta<Guid>.Conflicto(Cuentas.ServicioCuenta.MensajeCorreoDuplicado);
        }

        var creacion = Usuario.CrearPorAdministrador(dto.Nombre, dto.Apellidos, dto.Correo, dto.Rol, _reloj.AhoraCostaRica());
        if (!creacion.EsCorrecto || creacion.Valor is null)
        {
            return Respuesta<Guid>.Validacion(creacion.Mensaje);
        }

        var guardado = await _identidad.CrearUsuarioAsync(creacion.Valor, dto.Contrasena, ct);
        return guardado.EsCorrecto
            ? Respuesta<Guid>.Exito(creacion.Valor.Id, "Usuario creado")
            : Respuesta<Guid>.Conflicto(guardado.Mensaje);
    }

    /// <inheritdoc />
    public async Task<Respuesta<UsuarioDetalleDto>> EditarAsync(Guid actorId, Guid id, EditarUsuarioDto dto, CancellationToken ct)
    {
        var validacion = await _validadorEditar.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<UsuarioDetalleDto>();
        }

        try
        {
            await using var transaccion = await _unidad.IniciarTransaccionAsync(ct);
            var usuario = await _usuarios.ObtenerPorIdAsync(id, ct);
            if (usuario is null)
            {
                return Respuesta<UsuarioDetalleDto>.NoEncontrado(MensajeNoEncontrado);
            }

            if (await _usuarios.ExisteCorreoAsync(dto.Correo, id, ct))
            {
                return Respuesta<UsuarioDetalleDto>.Conflicto(Cuentas.ServicioCuenta.MensajeCorreoDuplicado);
            }

            var administradores = await _usuarios.ContarAdministradoresActivosAsync(ct);
            var regla = usuario.ActualizarDatos(dto.Nombre, dto.Apellidos, dto.Correo);
            if (regla.EsCorrecto)
            {
                regla = usuario.CambiarRol(dto.Rol, actorId, administradores);
            }

            if (!regla.EsCorrecto)
            {
                return Respuesta<UsuarioDetalleDto>.Validacion(regla.Mensaje);
            }

            var guardado = await _identidad.ActualizarDatosAsync(usuario, ct);
            if (!guardado.EsCorrecto)
            {
                return Respuesta<UsuarioDetalleDto>.Conflicto(guardado.Mensaje);
            }

            await transaccion.ConfirmarAsync(ct);
            return Respuesta<UsuarioDetalleDto>.Exito(_mapper.Map<UsuarioDetalleDto>(usuario), "Usuario actualizado");
        }
        catch (BaseDatosOcupadaException)
        {
            return Respuesta<UsuarioDetalleDto>.Conflicto(MensajeOcupado);
        }
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> DesactivarAsync(Guid actorId, Guid id, CancellationToken ct)
    {
        try
        {
            await using var transaccion = await _unidad.IniciarTransaccionAsync(ct);
            var usuario = await _usuarios.ObtenerPorIdAsync(id, ct);
            if (usuario is null)
            {
                return Respuesta<bool>.NoEncontrado(MensajeNoEncontrado);
            }

            var administradores = await _usuarios.ContarAdministradoresActivosAsync(ct);
            var regla = usuario.Desactivar(actorId, administradores);
            if (!regla.EsCorrecto)
            {
                return Respuesta<bool>.Validacion(regla.Mensaje);
            }

            var guardado = await _identidad.ActualizarDatosAsync(usuario, ct);
            if (!guardado.EsCorrecto)
            {
                return Respuesta<bool>.Conflicto(guardado.Mensaje);
            }

            await _identidad.InvalidarSesionesAsync(id, ct);
            await transaccion.ConfirmarAsync(ct);
            return Respuesta<bool>.Exito(true, "Usuario desactivado");
        }
        catch (BaseDatosOcupadaException)
        {
            return Respuesta<bool>.Conflicto(MensajeOcupado);
        }
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> ReactivarAsync(Guid actorId, Guid id, CancellationToken ct)
    {
        var usuario = await _usuarios.ObtenerPorIdAsync(id, ct);
        if (usuario is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrado);
        }

        var regla = usuario.Reactivar();
        if (!regla.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(regla.Mensaje);
        }

        var guardado = await _identidad.ActualizarDatosAsync(usuario, ct);
        return guardado.EsCorrecto
            ? Respuesta<bool>.Exito(true, "Usuario reactivado")
            : Respuesta<bool>.Conflicto(guardado.Mensaje);
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> RestablecerContrasenaAsync(Guid actorId, Guid id, RestablecerContrasenaDto dto, CancellationToken ct)
    {
        var validacion = await _validadorRestablecer.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<bool>();
        }

        var usuario = await _usuarios.ObtenerPorIdAsync(id, ct);
        if (usuario is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrado);
        }

        var regla = usuario.ValidarRestablecimiento(actorId);
        if (!regla.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(regla.Mensaje);
        }

        var cambio = await _identidad.RestablecerContrasenaAsync(id, dto.NuevaContrasena, ct);
        if (!cambio.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(cambio.Mensaje);
        }

        usuario.MarcarCambioObligatorio();
        await _identidad.ActualizarDatosAsync(usuario, ct);
        return Respuesta<bool>.Exito(true, "Contraseña restablecida");
    }
}
