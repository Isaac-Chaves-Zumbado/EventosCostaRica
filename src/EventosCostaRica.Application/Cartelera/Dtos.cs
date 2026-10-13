using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.Cartelera;

/// <summary>Filtro de la cartelera pública (viaja en la URL).</summary>
public sealed class FiltroCarteleraDto
{
    /// <summary>Tamaño de página.</summary>
    public const int TamanoPagina = 12;

    /// <summary>Longitud máxima del texto de búsqueda (el resto se descarta).</summary>
    public const int LongitudMaximaTexto = 100;

    /// <summary>Texto en nombre o lugar.</summary>
    public string? Texto { get; set; }

    /// <summary>Categoría.</summary>
    public int? CategoriaId { get; set; }

    /// <summary>Página (≥1).</summary>
    public int Pagina { get; set; } = 1;

    /// <summary>Indica si hay algún filtro aplicado.</summary>
    public bool TieneFiltros => !string.IsNullOrWhiteSpace(Texto) || CategoriaId is not null;
}

/// <summary>Tarjeta de un evento en la cartelera.</summary>
public sealed class EventoTarjetaDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Fecha de inicio.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Lugar.</summary>
    public string Lugar { get; set; } = string.Empty;

    /// <summary>Categoría.</summary>
    public string Categoria { get; set; } = string.Empty;

    /// <summary>Banner.</summary>
    public string? RutaBanner { get; set; }

    /// <summary>Precio más bajo entre las zonas.</summary>
    public int PrecioDesde { get; set; }

    /// <summary>Asientos totales.</summary>
    public int Capacidad { get; set; }

    /// <summary>Sin asientos disponibles.</summary>
    public bool Agotado { get; set; }

    /// <summary>Cambió de fecha o lugar.</summary>
    public bool Reprogramado { get; set; }
}

/// <summary>Opción del selector de categorías.</summary>
public sealed class CategoriaOpcionDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>Página de inicio: eventos, categorías con eventos próximos y filtro aplicado.</summary>
/// <param name="Eventos">Página de eventos.</param>
/// <param name="Categorias">Categorías con eventos próximos.</param>
/// <param name="Filtro">Filtro efectivamente aplicado.</param>
public sealed record CarteleraDto(
    ResultadoPaginado<EventoTarjetaDto> Eventos,
    IReadOnlyList<CategoriaOpcionDto> Categorias,
    FiltroCarteleraDto Filtro);

/// <summary>Disponibilidad de una zona en el detalle público.</summary>
public sealed class ZonaDisponibilidadDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Primera fila.</summary>
    public int FilaInicial { get; set; }

    /// <summary>Última fila.</summary>
    public int FilaFinal { get; set; }

    /// <summary>Precio vigente.</summary>
    public int Precio { get; set; }

    /// <summary>Asientos disponibles.</summary>
    public int Disponibles { get; set; }

    /// <summary>Asientos totales de la zona.</summary>
    public int Capacidad { get; set; }

    /// <summary>Filas en texto ("A–B").</summary>
    public string FilasTexto => FilaInicial == FilaFinal
        ? FilaHelper.ALetra(FilaInicial).ToString()
        : $"{FilaHelper.ALetra(FilaInicial)}–{FilaHelper.ALetra(FilaFinal)}";
}

/// <summary>Detalle público de un evento.</summary>
public sealed class EventoDetallePublicoDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Categoría.</summary>
    public string Categoria { get; set; } = string.Empty;

    /// <summary>Fecha de inicio.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Lugar.</summary>
    public string Lugar { get; set; } = string.Empty;

    /// <summary>Banner.</summary>
    public string? RutaBanner { get; set; }

    /// <summary>Asientos por fila (para la capacidad de cada zona).</summary>
    public int AsientosPorFila { get; set; }

    /// <summary>Estado administrado (para calcular el efectivo).</summary>
    public EstadoAdministradoEvento EstadoAdministrado { get; set; }

    /// <summary>Estado efectivo.</summary>
    public EstadoEvento Estado { get; set; }

    /// <summary>Cambió de fecha o lugar.</summary>
    public bool Reprogramado { get; set; }

    /// <summary>Fecha original.</summary>
    public DateTime? FechaOriginal { get; set; }

    /// <summary>Lugar original.</summary>
    public string? LugarOriginal { get; set; }

    /// <summary>Zonas con su disponibilidad.</summary>
    public List<ZonaDisponibilidadDto> Zonas { get; set; } = [];

    /// <summary>Asientos disponibles en total.</summary>
    public int Disponibles { get; set; }

    /// <summary>Asientos totales.</summary>
    public int Capacidad { get; set; }

    /// <summary>Indica si se pueden comprar boletos (publicado, futuro y con asientos).</summary>
    public bool AdmiteVentas => Estado == EstadoEvento.Publicado;

    /// <summary>Borrador visto por un administrador.</summary>
    public bool EsVistaPrevia => Estado == EstadoEvento.Borrador;
}
