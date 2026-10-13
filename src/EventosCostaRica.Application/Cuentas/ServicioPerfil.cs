using AutoMapper;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using FluentValidation;

namespace EventosCostaRica.Application.Cuentas;

/// <summary>Consulta y edición del perfil propio y cambio de contraseña.</summary>
public interface IServicioPerfil
{
    /// <summary>Obtiene el perfil del usuario.</summary>
    /// <param name="usuarioId">Usuario de la sesión.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con el perfil o 404.</returns>
    Task<Respuesta<PerfilDto>> ObtenerPerfilAsync(Guid usuarioId, CancellationToken ct);

    /// <summary>Actualiza nombre y apellidos.</summary>
    /// <param name="usuarioId">Usuario de la sesión.</param>
    /// <param name="dto">Nuevos datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 "Perfil actualizado"; 400; 404.</returns>
    Task<Respuesta<PerfilDto>> ActualizarPerfilAsync(Guid usuarioId, ActualizarPerfilDto dto, CancellationToken ct);

    /// <summary>Cambia la contraseña indicando la actual; cierra las demás sesiones.</summary>
    /// <param name="usuarioId">Usuario de la sesión.</param>
    /// <param name="dto">Contraseñas.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 actual incorrecta o política; 404.</returns>
    Task<Respuesta<bool>> CambiarContrasenaAsync(Guid usuarioId, CambiarContrasenaDto dto, CancellationToken ct);
}

/// <summary>Implementación de <see cref="IServicioPerfil"/>.</summary>
public sealed class ServicioPerfil : IServicioPerfil
{
    private const string MensajeNoEncontrado = "Usuario no encontrado";

    private readonly IRepositorioUsuarios _usuarios;
    private readonly IServicioIdentidad _identidad;
    private readonly IValidator<ActualizarPerfilDto> _validadorPerfil;
    private readonly IValidator<CambiarContrasenaDto> _validadorContrasena;
    private readonly IMapper _mapper;

    /// <summary>Crea el servicio.</summary>
    /// <param name="usuarios">Consultas de usuarios.</param>
    /// <param name="identidad">Operaciones de identidad.</param>
    /// <param name="validadorPerfil">Validador del perfil.</param>
    /// <param name="validadorContrasena">Validador del cambio de contraseña.</param>
    /// <param name="mapper">AutoMapper.</param>
    public ServicioPerfil(
        IRepositorioUsuarios usuarios,
        IServicioIdentidad identidad,
        IValidator<ActualizarPerfilDto> validadorPerfil,
        IValidator<CambiarContrasenaDto> validadorContrasena,
        IMapper mapper)
    {
        _usuarios = usuarios;
        _identidad = identidad;
        _validadorPerfil = validadorPerfil;
        _validadorContrasena = validadorContrasena;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<Respuesta<PerfilDto>> ObtenerPerfilAsync(Guid usuarioId, CancellationToken ct)
    {
        var usuario = await _usuarios.ObtenerPorIdAsync(usuarioId, ct);
        return usuario is null
            ? Respuesta<PerfilDto>.NoEncontrado(MensajeNoEncontrado)
            : Respuesta<PerfilDto>.Exito(_mapper.Map<PerfilDto>(usuario));
    }

    /// <inheritdoc />
    public async Task<Respuesta<PerfilDto>> ActualizarPerfilAsync(Guid usuarioId, ActualizarPerfilDto dto, CancellationToken ct)
    {
        var validacion = await _validadorPerfil.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<PerfilDto>();
        }

        var usuario = await _usuarios.ObtenerPorIdAsync(usuarioId, ct);
        if (usuario is null)
        {
            return Respuesta<PerfilDto>.NoEncontrado(MensajeNoEncontrado);
        }

        var regla = usuario.ActualizarPerfil(dto.Nombre, dto.Apellidos);
        if (!regla.EsCorrecto)
        {
            return Respuesta<PerfilDto>.Validacion(regla.Mensaje);
        }

        var guardado = await _identidad.ActualizarDatosAsync(usuario, ct);
        if (!guardado.EsCorrecto)
        {
            return Respuesta<PerfilDto>.Validacion(guardado.Mensaje);
        }

        await _identidad.RefrescarSesionAsync(usuarioId, ct);
        return Respuesta<PerfilDto>.Exito(_mapper.Map<PerfilDto>(usuario), "Perfil actualizado");
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> CambiarContrasenaAsync(Guid usuarioId, CambiarContrasenaDto dto, CancellationToken ct)
    {
        var validacion = await _validadorContrasena.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<bool>();
        }

        var usuario = await _usuarios.ObtenerPorIdAsync(usuarioId, ct);
        if (usuario is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrado);
        }

        var cambio = await _identidad.CambiarContrasenaAsync(usuarioId, dto.ContrasenaActual, dto.NuevaContrasena, ct);
        return cambio.EsCorrecto
            ? Respuesta<bool>.Exito(true, "Contraseña actualizada")
            : Respuesta<bool>.Validacion(cambio.Mensaje);
    }
}
