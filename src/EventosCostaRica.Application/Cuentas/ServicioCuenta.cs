using AutoMapper;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Usuarios;
using FluentValidation;

namespace EventosCostaRica.Application.Cuentas;

/// <summary>Inicio y cierre de sesión, registro y cambio obligatorio de contraseña.</summary>
public interface IServicioCuenta
{
    /// <summary>Inicia sesión con correo y contraseña.</summary>
    /// <param name="dto">Credenciales.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con la sesión; 400 campos; 401 credenciales; 403 bloqueada o desactivada.</returns>
    Task<Respuesta<SesionDto>> IniciarSesionAsync(IniciarSesionDto dto, CancellationToken ct);

    /// <summary>Cierra la sesión actual.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200.</returns>
    Task<Respuesta<bool>> CerrarSesionAsync(CancellationToken ct);

    /// <summary>Registra un cliente e inicia su sesión.</summary>
    /// <param name="dto">Datos del registro.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con la sesión; 400 validación; 409 correo duplicado.</returns>
    Task<Respuesta<SesionDto>> RegistrarClienteAsync(RegistroClienteDto dto, CancellationToken ct);

    /// <summary>Completa el cambio obligatorio de una contraseña asignada por un administrador.</summary>
    /// <param name="usuarioId">Usuario de la sesión.</param>
    /// <param name="dto">Contraseña actual, nueva y confirmación.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 validación, actual incorrecta o nueva igual; 404.</returns>
    Task<Respuesta<bool>> CambiarContrasenaObligatoriaAsync(Guid usuarioId, CambiarContrasenaDto dto, CancellationToken ct);
}

/// <summary>Implementación de <see cref="IServicioCuenta"/>.</summary>
public sealed class ServicioCuenta : IServicioCuenta
{
    /// <summary>Mensaje genérico ante credenciales inválidas (no revela qué dato falló).</summary>
    public const string MensajeCredencialesInvalidas = "Correo o contraseña incorrectos";

    /// <summary>Mensaje de cuenta bloqueada.</summary>
    public const string MensajeBloqueada = "Cuenta bloqueada temporalmente por intentos fallidos. Intenta de nuevo más tarde";

    /// <summary>Mensaje de cuenta desactivada.</summary>
    public const string MensajeDesactivada = "Tu cuenta está desactivada. Contacta a un administrador";

    /// <summary>Mensaje de correo duplicado.</summary>
    public const string MensajeCorreoDuplicado = "Ya existe una cuenta con este correo";

    private readonly IServicioIdentidad _identidad;
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IValidator<IniciarSesionDto> _validadorInicio;
    private readonly IValidator<RegistroClienteDto> _validadorRegistro;
    private readonly IValidator<CambiarContrasenaDto> _validadorCambio;
    private readonly IMapper _mapper;
    private readonly RelojCostaRica _reloj;

    /// <summary>Crea el servicio.</summary>
    /// <param name="identidad">Operaciones de identidad.</param>
    /// <param name="usuarios">Consultas de usuarios.</param>
    /// <param name="validadorInicio">Validador del inicio de sesión.</param>
    /// <param name="validadorRegistro">Validador del registro.</param>
    /// <param name="validadorCambio">Validador del cambio de contraseña.</param>
    /// <param name="mapper">AutoMapper.</param>
    /// <param name="reloj">Hora de Costa Rica.</param>
    public ServicioCuenta(
        IServicioIdentidad identidad,
        IRepositorioUsuarios usuarios,
        IValidator<IniciarSesionDto> validadorInicio,
        IValidator<RegistroClienteDto> validadorRegistro,
        IValidator<CambiarContrasenaDto> validadorCambio,
        IMapper mapper,
        RelojCostaRica reloj)
    {
        _identidad = identidad;
        _usuarios = usuarios;
        _validadorInicio = validadorInicio;
        _validadorRegistro = validadorRegistro;
        _validadorCambio = validadorCambio;
        _mapper = mapper;
        _reloj = reloj;
    }

    /// <inheritdoc />
    public async Task<Respuesta<SesionDto>> IniciarSesionAsync(IniciarSesionDto dto, CancellationToken ct)
    {
        var validacion = await _validadorInicio.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<SesionDto>();
        }

        var resultado = await _identidad.IniciarSesionAsync(Usuario.NormalizarCorreo(dto.Correo), dto.Contrasena, ct);
        return resultado.Estado switch
        {
            EstadoInicioSesion.Exitoso when resultado.Sesion is not null => Respuesta<SesionDto>.Exito(resultado.Sesion),
            EstadoInicioSesion.Bloqueado => Respuesta<SesionDto>.Prohibido(MensajeBloqueada),
            EstadoInicioSesion.Desactivado => Respuesta<SesionDto>.Prohibido(MensajeDesactivada),
            _ => Respuesta<SesionDto>.NoAutorizado(MensajeCredencialesInvalidas),
        };
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> CerrarSesionAsync(CancellationToken ct)
    {
        await _identidad.CerrarSesionAsync(ct);
        return Respuesta<bool>.Exito(true);
    }

    /// <inheritdoc />
    public async Task<Respuesta<SesionDto>> RegistrarClienteAsync(RegistroClienteDto dto, CancellationToken ct)
    {
        var validacion = await _validadorRegistro.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<SesionDto>();
        }

        if (await _usuarios.ExisteCorreoAsync(dto.Correo, null, ct))
        {
            return Respuesta<SesionDto>.Conflicto(MensajeCorreoDuplicado);
        }

        var registro = Usuario.RegistrarCliente(dto.Nombre, dto.Apellidos, dto.Correo, _reloj.AhoraCostaRica());
        if (!registro.EsCorrecto || registro.Valor is null)
        {
            return Respuesta<SesionDto>.Validacion(registro.Mensaje);
        }

        var creacion = await _identidad.CrearUsuarioAsync(registro.Valor, dto.Contrasena, ct);
        if (!creacion.EsCorrecto)
        {
            return Respuesta<SesionDto>.Conflicto(creacion.Mensaje);
        }

        await _identidad.IniciarSesionDirectaAsync(registro.Valor.Id, ct);
        return Respuesta<SesionDto>.Exito(_mapper.Map<SesionDto>(registro.Valor), "¡Bienvenido! Tu cuenta fue creada.");
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> CambiarContrasenaObligatoriaAsync(Guid usuarioId, CambiarContrasenaDto dto, CancellationToken ct)
    {
        var validacion = await _validadorCambio.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<bool>();
        }

        if (string.Equals(dto.ContrasenaActual, dto.NuevaContrasena, StringComparison.Ordinal))
        {
            return Respuesta<bool>.Validacion(
                "La nueva contraseña debe ser distinta de la asignada.",
                new Dictionary<string, string[]>
                {
                    [nameof(CambiarContrasenaDto.NuevaContrasena)] = ["La nueva contraseña debe ser distinta de la asignada."],
                });
        }

        var usuario = await _usuarios.ObtenerPorIdAsync(usuarioId, ct);
        if (usuario is null)
        {
            return Respuesta<bool>.NoEncontrado("Usuario no encontrado");
        }

        var cambio = await _identidad.CambiarContrasenaAsync(usuarioId, dto.ContrasenaActual, dto.NuevaContrasena, ct);
        if (!cambio.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(cambio.Mensaje);
        }

        usuario.MarcarContrasenaCambiada();
        await _identidad.ActualizarDatosAsync(usuario, ct);
        await _identidad.RefrescarSesionAsync(usuarioId, ct);
        return Respuesta<bool>.Exito(true, "Contraseña actualizada");
    }
}
