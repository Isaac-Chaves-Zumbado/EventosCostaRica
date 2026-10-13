using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Web.Models.Eventos;

/// <summary>Pantalla compuesta del formulario de evento: datos, categorías y bloqueos según ventas.</summary>
public sealed class EventoFormularioViewModel
{
    /// <summary>Evento (null al crear).</summary>
    public int? Id { get; set; }

    /// <summary>Datos del formulario.</summary>
    public EventoFormularioDto Formulario { get; set; } = new();

    /// <summary>Banner actual.</summary>
    public string? RutaBanner { get; set; }

    /// <summary>Distribución bloqueada por ventas.</summary>
    public bool TieneVentas { get; set; }

    /// <summary>Finalizado o cancelado.</summary>
    public bool SoloLectura { get; set; }

    /// <summary>Categorías ofrecidas.</summary>
    public IReadOnlyList<CategoriaDto> Categorias { get; set; } = [];

    /// <summary>Indica si es creación.</summary>
    public bool EsNuevo => Id is null;
}

/// <summary>Pantalla compuesta del listado: filtro, categorías y resultados.</summary>
public sealed class ListadoEventosAdminViewModel
{
    /// <summary>Filtro.</summary>
    public FiltroEventosAdminDto Filtro { get; set; } = new();

    /// <summary>Categorías para el filtro.</summary>
    public IReadOnlyList<CategoriaDto> Categorias { get; set; } = [];

    /// <summary>Resultados.</summary>
    public ResultadoPaginado<EventoAdminListadoDto> Resultado { get; set; } = new([], 1, FiltroEventosAdminDto.TamanoPagina, 0);

    /// <summary>Indica si hay filtros aplicados.</summary>
    public bool HayFiltros => !string.IsNullOrWhiteSpace(Filtro.Texto) || Filtro.Estado is not null || Filtro.CategoriaId is not null;
}

/// <summary>Textos y estilos de los estados de evento.</summary>
public static class PresentacionEstado
{
    /// <summary>Texto del estado.</summary>
    /// <param name="estado">Estado.</param>
    /// <returns>Texto en español.</returns>
    public static string Texto(EstadoEvento estado) => estado switch
    {
        EstadoEvento.Borrador => "Borrador",
        EstadoEvento.Publicado => "Publicado",
        EstadoEvento.Agotado => "Agotado",
        EstadoEvento.Finalizado => "Finalizado",
        EstadoEvento.Cancelado => "Cancelado",
        _ => "Eliminado",
    };

    /// <summary>Clase de daisyUI del badge.</summary>
    /// <param name="estado">Estado.</param>
    /// <returns>Clase CSS.</returns>
    public static string Clase(EstadoEvento estado) => estado switch
    {
        EstadoEvento.Borrador => "badge-ghost",
        EstadoEvento.Publicado => "badge-success",
        EstadoEvento.Agotado => "badge-warning",
        EstadoEvento.Finalizado => "badge-neutral",
        EstadoEvento.Cancelado => "badge-error",
        _ => "badge-outline",
    };
}
