using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Eventos;
using FluentValidation;

namespace EventosCostaRica.Application.Cartelera;

/// <summary>Cartelera pública y detalle de eventos (spec 004).</summary>
public interface IServicioCartelera
{
    /// <summary>Página de inicio con los eventos próximos.</summary>
    /// <param name="filtro">Filtro de la URL.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 (lista vacía incluida); 400 con la cartelera sin filtros si el filtro es inválido.</returns>
    Task<Respuesta<CarteleraDto>> ObtenerCarteleraAsync(FiltroCarteleraDto filtro, CancellationToken ct);

    /// <summary>Detalle público de un evento.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="esAdministrador">El usuario actual es administrador (ve borradores como vista previa).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 404 si no existe, está eliminado o es un borrador visto por el público.</returns>
    Task<Respuesta<EventoDetallePublicoDto>> ObtenerDetalleAsync(int id, bool esAdministrador, CancellationToken ct);
}

/// <summary>Implementación de <see cref="IServicioCartelera"/>.</summary>
public sealed class ServicioCartelera : IServicioCartelera
{
    /// <summary>Mensaje del detalle no visible.</summary>
    public const string MensajeNoDisponible = "Evento no disponible";

    /// <summary>Aviso cuando el filtro de la URL no es válido.</summary>
    public const string MensajeFiltroInvalido = "El filtro no es válido; se muestran todos los eventos";

    private readonly IRepositorioCartelera _cartelera;
    private readonly RelojCostaRica _reloj;
    private readonly IValidator<FiltroCarteleraDto> _validador;

    /// <summary>Crea el servicio.</summary>
    /// <param name="cartelera">Repositorio de lectura.</param>
    /// <param name="reloj">Reloj de Costa Rica.</param>
    /// <param name="validador">Validador del filtro.</param>
    public ServicioCartelera(IRepositorioCartelera cartelera, RelojCostaRica reloj, IValidator<FiltroCarteleraDto> validador)
    {
        _cartelera = cartelera;
        _reloj = reloj;
        _validador = validador;
    }

    /// <inheritdoc />
    public async Task<Respuesta<CarteleraDto>> ObtenerCarteleraAsync(FiltroCarteleraDto filtro, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        var ahora = _reloj.AhoraCostaRica();
        var validacion = await _validador.ValidateAsync(filtro, ct);
        var aplicado = validacion.IsValid ? Limpiar(filtro) : new FiltroCarteleraDto();

        var eventos = await _cartelera.ListarProximosAsync(aplicado, ahora, ct);
        var categorias = await _cartelera.ListarCategoriasConEventosProximosAsync(ahora, ct);
        var cartelera = new CarteleraDto(eventos, categorias, aplicado);

        return validacion.IsValid
            ? Respuesta<CarteleraDto>.Exito(cartelera)
            : Respuesta<CarteleraDto>.Validacion(MensajeFiltroInvalido, validacion.AErrores(), cartelera);
    }

    /// <inheritdoc />
    public async Task<Respuesta<EventoDetallePublicoDto>> ObtenerDetalleAsync(int id, bool esAdministrador, CancellationToken ct)
    {
        var detalle = await _cartelera.ObtenerDetalleAsync(id, _reloj.AhoraCostaRica(), ct);
        if (detalle is null || (detalle.Estado == EstadoEvento.Borrador && !esAdministrador))
        {
            return Respuesta<EventoDetallePublicoDto>.NoEncontrado(MensajeNoDisponible);
        }

        return Respuesta<EventoDetallePublicoDto>.Exito(detalle);
    }

    /// <summary>Recorta el texto a 100 caracteres (sin espacios sobrantes) y normaliza la página.</summary>
    private static FiltroCarteleraDto Limpiar(FiltroCarteleraDto filtro)
    {
        var texto = filtro.Texto?.Trim();
        if (texto?.Length > FiltroCarteleraDto.LongitudMaximaTexto)
        {
            texto = texto[..FiltroCarteleraDto.LongitudMaximaTexto].TrimEnd();
        }

        return new FiltroCarteleraDto
        {
            Texto = string.IsNullOrEmpty(texto) ? null : texto,
            CategoriaId = filtro.CategoriaId,
            Pagina = filtro.Pagina,
        };
    }
}

/// <summary>Validador del filtro de la cartelera.</summary>
public sealed class FiltroCarteleraDtoValidador : AbstractValidator<FiltroCarteleraDto>
{
    /// <summary>Configura las reglas.</summary>
    public FiltroCarteleraDtoValidador()
    {
        RuleFor(f => f.Pagina).GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o mayor");
        RuleFor(f => f.CategoriaId).GreaterThan(0).When(f => f.CategoriaId is not null).WithMessage("La categoría no es válida");
    }
}
