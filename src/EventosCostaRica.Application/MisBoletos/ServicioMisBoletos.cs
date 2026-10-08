using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Eventos;
using FluentValidation;

namespace EventosCostaRica.Application.MisBoletos;

/// <summary>Boletos comprados por el usuario de la sesión (spec 006).</summary>
public interface IServicioMisBoletos
{
    /// <summary>Eventos con los boletos del usuario en una pestaña.</summary>
    /// <param name="usuarioId">Usuario de la sesión (nunca de la URL).</param>
    /// <param name="filtro">Pestaña y página.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 (listas vacías incluidas); 400 con la pestaña por defecto si el filtro es inválido.</returns>
    Task<Respuesta<MisBoletosDto>> ObtenerAsync(Guid usuarioId, FiltroMisBoletosDto filtro, CancellationToken ct);
}

/// <summary>Implementación de <see cref="IServicioMisBoletos"/>.</summary>
public sealed class ServicioMisBoletos : IServicioMisBoletos
{
    /// <summary>Aviso cuando el filtro de la URL no es válido.</summary>
    public const string MensajeFiltroInvalido = "El filtro no es válido; se muestran tus próximos eventos";

    private readonly IRepositorioMisBoletos _repositorio;
    private readonly RelojCostaRica _reloj;
    private readonly IValidator<FiltroMisBoletosDto> _validador;

    /// <summary>Crea el servicio.</summary>
    /// <param name="repositorio">Repositorio de lectura.</param>
    /// <param name="reloj">Reloj de Costa Rica.</param>
    /// <param name="validador">Validador del filtro.</param>
    public ServicioMisBoletos(IRepositorioMisBoletos repositorio, RelojCostaRica reloj, IValidator<FiltroMisBoletosDto> validador)
    {
        _repositorio = repositorio;
        _reloj = reloj;
        _validador = validador;
    }

    /// <summary>
    /// Estado mostrado con la precedencia Evento cancelado → Finalizado → Reprogramado → Vigente
    /// (un evento reprogramado y luego cancelado se ve como cancelado).
    /// </summary>
    /// <param name="estadoAdministrado">Estado administrado.</param>
    /// <param name="fechaInicio">Fecha vigente.</param>
    /// <param name="reprogramado">Cambió de fecha o lugar.</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <returns>Estado.</returns>
    public static EstadoEventoComprado CalcularEstado(EstadoAdministradoEvento estadoAdministrado, DateTime fechaInicio, bool reprogramado, DateTime ahora) =>
        estadoAdministrado == EstadoAdministradoEvento.Cancelado ? EstadoEventoComprado.EventoCancelado
        : fechaInicio <= ahora ? EstadoEventoComprado.Finalizado
        : reprogramado ? EstadoEventoComprado.Reprogramado
        : EstadoEventoComprado.Vigente;

    /// <inheritdoc />
    public async Task<Respuesta<MisBoletosDto>> ObtenerAsync(Guid usuarioId, FiltroMisBoletosDto filtro, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        var validacion = await _validador.ValidateAsync(filtro, ct);
        var aplicado = validacion.IsValid ? filtro : new FiltroMisBoletosDto();
        var ahora = _reloj.AhoraCostaRica();

        var eventos = await _repositorio.ListarAsync(usuarioId, aplicado.Pestana, aplicado.Pagina, ahora, ct);
        foreach (var evento in eventos.Elementos)
        {
            evento.Estado = CalcularEstado(evento.EstadoAdministrado, evento.FechaInicio, evento.Reprogramado, ahora);
        }

        var tieneCompras = eventos.TotalElementos > 0 || await _repositorio.TieneComprasAsync(usuarioId, ct);
        var dto = new MisBoletosDto(aplicado.Pestana, eventos, tieneCompras);
        return validacion.IsValid
            ? Respuesta<MisBoletosDto>.Exito(dto)
            : Respuesta<MisBoletosDto>.Validacion(MensajeFiltroInvalido, validacion.AErrores(), dto);
    }
}

/// <summary>Validador del filtro de Mis boletos.</summary>
public sealed class FiltroMisBoletosDtoValidador : AbstractValidator<FiltroMisBoletosDto>
{
    /// <summary>Configura las reglas.</summary>
    public FiltroMisBoletosDtoValidador()
    {
        RuleFor(f => f.Pestana).IsInEnum().WithMessage("La pestaña no es válida");
        RuleFor(f => f.Pagina).GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o mayor");
    }
}
