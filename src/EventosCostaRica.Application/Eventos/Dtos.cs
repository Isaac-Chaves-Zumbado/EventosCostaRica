using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.Eventos;

/// <summary>Filtro del listado administrativo de eventos.</summary>
public sealed class FiltroEventosAdminDto
{
    /// <summary>Tamaño de página.</summary>
    public const int TamanoPagina = 10;

    /// <summary>Texto en nombre o lugar (≤100).</summary>
    public string? Texto { get; set; }

    /// <summary>Estado (incluye <see cref="EstadoEvento.Eliminado"/> para ver eliminados).</summary>
    public EstadoEvento? Estado { get; set; }

    /// <summary>Categoría.</summary>
    public int? CategoriaId { get; set; }

    /// <summary>Página (≥1).</summary>
    public int Pagina { get; set; } = 1;
}

/// <summary>Fila del listado administrativo.</summary>
public sealed class EventoAdminListadoDto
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

    /// <summary>Estado administrado (para calcular el efectivo).</summary>
    public EstadoAdministradoEvento EstadoAdministrado { get; set; }

    /// <summary>Borrado lógico.</summary>
    public bool Eliminado { get; set; }

    /// <summary>Estado efectivo.</summary>
    public EstadoEvento Estado { get; set; }

    /// <summary>Vendidos.</summary>
    public int Vendidos { get; set; }

    /// <summary>Capacidad.</summary>
    public int Capacidad { get; set; }
}

/// <summary>Zona en el detalle administrativo.</summary>
public sealed class ZonaDetalleDto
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

    /// <summary>Capacidad de la zona.</summary>
    public int Capacidad { get; set; }

    /// <summary>Vendidos en la zona.</summary>
    public int Vendidos { get; set; }

    /// <summary>Filas en texto ("A–B").</summary>
    public string FilasTexto => FilaInicial == FilaFinal
        ? FilaHelper.ALetra(FilaInicial).ToString()
        : $"{FilaHelper.ALetra(FilaInicial)}–{FilaHelper.ALetra(FilaFinal)}";
}

/// <summary>Detalle administrativo de un evento.</summary>
public sealed class EventoAdminDetalleDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Fecha de inicio.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Lugar.</summary>
    public string Lugar { get; set; } = string.Empty;

    /// <summary>Categoría.</summary>
    public string Categoria { get; set; } = string.Empty;

    /// <summary>Banner.</summary>
    public string? RutaBanner { get; set; }

    /// <summary>Filas.</summary>
    public int Filas { get; set; }

    /// <summary>Asientos por fila.</summary>
    public int AsientosPorFila { get; set; }

    /// <summary>Estado administrado.</summary>
    public EstadoAdministradoEvento EstadoAdministrado { get; set; }

    /// <summary>Borrado lógico.</summary>
    public bool Eliminado { get; set; }

    /// <summary>Estado efectivo.</summary>
    public EstadoEvento Estado { get; set; }

    /// <summary>Reprogramado.</summary>
    public bool Reprogramado { get; set; }

    /// <summary>Fecha original.</summary>
    public DateTime? FechaOriginal { get; set; }

    /// <summary>Lugar original.</summary>
    public string? LugarOriginal { get; set; }

    /// <summary>Vendidos.</summary>
    public int Vendidos { get; set; }

    /// <summary>Capacidad.</summary>
    public int Capacidad => Filas * AsientosPorFila;

    /// <summary>Zonas.</summary>
    public List<ZonaDetalleDto> Zonas { get; set; } = [];
}

/// <summary>Zona en el formulario.</summary>
public sealed class ZonaFormularioDto
{
    /// <summary>Id de una zona existente (al editar).</summary>
    public int? Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Primera fila (1–10).</summary>
    public int FilaInicial { get; set; } = 1;

    /// <summary>Última fila (1–10).</summary>
    public int FilaFinal { get; set; } = 1;

    /// <summary>Precio en colones.</summary>
    public int Precio { get; set; }
}

/// <summary>Formulario de creación o edición de un evento.</summary>
public sealed class EventoFormularioDto
{
    /// <summary>Nombre (3–150).</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Descripción (≤2.000).</summary>
    public string? Descripcion { get; set; }

    /// <summary>Fecha y hora de inicio (Costa Rica).</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Lugar (3–200).</summary>
    public string Lugar { get; set; } = string.Empty;

    /// <summary>Categoría.</summary>
    public int CategoriaId { get; set; }

    /// <summary>Filas (1–10).</summary>
    public int Filas { get; set; } = 10;

    /// <summary>Asientos por fila (1–10).</summary>
    public int AsientosPorFila { get; set; } = 10;

    /// <summary>Zonas (1–4).</summary>
    public List<ZonaFormularioDto> Zonas { get; set; } = [];
}

/// <summary>Formulario de edición con el contexto de bloqueos.</summary>
public sealed class EventoEdicionDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Datos del formulario.</summary>
    public EventoFormularioDto Formulario { get; set; } = new();

    /// <summary>Banner actual.</summary>
    public string? RutaBanner { get; set; }

    /// <summary>Indica si tiene boletos vendidos (distribución bloqueada).</summary>
    public bool TieneVentas { get; set; }

    /// <summary>Finalizado o cancelado: solo lectura.</summary>
    public bool SoloLectura { get; set; }

    /// <summary>Estado efectivo.</summary>
    public EstadoEvento Estado { get; set; }

    /// <summary>Categorías ofrecidas (activas + la actual).</summary>
    public IReadOnlyList<CategoriaDto> CategoriasDisponibles { get; set; } = [];
}

/// <summary>Acción que produce "Eliminar" según el estado del evento.</summary>
public enum AccionEliminacion
{
    /// <summary>El borrador se elimina (borrado lógico).</summary>
    EliminarBorrador = 1,

    /// <summary>El evento publicado se cancela.</summary>
    Cancelar = 2,

    /// <summary>No se permite (finalizado, ya cancelado o eliminado).</summary>
    NoPermitida = 3,
}

/// <summary>Impacto de eliminar un evento (para la confirmación).</summary>
/// <param name="EventoId">Evento.</param>
/// <param name="Nombre">Nombre.</param>
/// <param name="Accion">Acción resultante.</param>
/// <param name="BoletosAfectados">Boletos que quedarán como "Evento cancelado".</param>
public sealed record ImpactoAccionDto(int EventoId, string Nombre, AccionEliminacion Accion, int BoletosAfectados);

/// <summary>Categoría con su cantidad de eventos.</summary>
public sealed class CategoriaDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Activa.</summary>
    public bool Activa { get; set; }

    /// <summary>Eventos que la usan (incluidos eliminados).</summary>
    public int CantidadEventos { get; set; }
}

/// <summary>Formulario de categoría.</summary>
public sealed class CategoriaFormularioDto
{
    /// <summary>Nombre (2–50).</summary>
    public string Nombre { get; set; } = string.Empty;
}
