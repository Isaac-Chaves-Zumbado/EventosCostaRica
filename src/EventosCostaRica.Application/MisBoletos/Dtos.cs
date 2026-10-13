using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Application.MisBoletos;

/// <summary>Pestañas de Mis boletos.</summary>
public enum PestanaMisBoletos
{
    /// <summary>Eventos que todavía no empiezan (incluye cancelados futuros).</summary>
    Proximos = 1,

    /// <summary>Eventos cuya hora de inicio ya llegó.</summary>
    Pasados = 2,
}

/// <summary>Estado del evento visto desde los boletos comprados (spec 006, research R3).</summary>
public enum EstadoEventoComprado
{
    /// <summary>Sin cambios.</summary>
    Vigente = 1,

    /// <summary>Cambió de fecha o lugar.</summary>
    Reprogramado = 2,

    /// <summary>Ya se realizó.</summary>
    Finalizado = 3,

    /// <summary>Cancelado por el organizador.</summary>
    EventoCancelado = 4,
}

/// <summary>Filtro de Mis boletos (viaja en la URL).</summary>
public sealed class FiltroMisBoletosDto
{
    /// <summary>Eventos por página.</summary>
    public const int TamanoPagina = 10;

    /// <summary>Pestaña.</summary>
    public PestanaMisBoletos Pestana { get; set; } = PestanaMisBoletos.Proximos;

    /// <summary>Página (≥1).</summary>
    public int Pagina { get; set; } = 1;
}

/// <summary>Boleto comprado.</summary>
public sealed class BoletoDto
{
    /// <summary>Fila.</summary>
    public int Fila { get; set; }

    /// <summary>Número.</summary>
    public int Numero { get; set; }

    /// <summary>Zona.</summary>
    public string Zona { get; set; } = string.Empty;

    /// <summary>Precio pagado (nunca el vigente).</summary>
    public int PrecioPagado { get; set; }

    /// <summary>Asiento ("A-5").</summary>
    public string Asiento => new PosicionAsiento(Fila, Numero).ToString();
}

/// <summary>Una compra del usuario dentro de un evento.</summary>
public sealed class CompraResumenDto
{
    /// <summary>Evento.</summary>
    public int EventoId { get; set; }

    /// <summary>Código.</summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Fecha de compra.</summary>
    public DateTime FechaCompra { get; set; }

    /// <summary>Total.</summary>
    public int Total { get; set; }

    /// <summary>Boletos de la compra.</summary>
    public List<BoletoDto> Boletos { get; set; } = [];

    /// <summary>Asientos ("A-5").</summary>
    public IReadOnlyList<string> Asientos => Boletos.Select(b => b.Asiento).ToList();
}

/// <summary>Tarjeta de un evento con todos los boletos que el usuario compró para él.</summary>
public sealed class EventoConBoletosDto
{
    /// <summary>Evento.</summary>
    public int EventoId { get; set; }

    /// <summary>Nombre.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Banner.</summary>
    public string? RutaBanner { get; set; }

    /// <summary>Fecha vigente.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Lugar vigente.</summary>
    public string Lugar { get; set; } = string.Empty;

    /// <summary>Estado administrado (para calcular el estado mostrado).</summary>
    public EstadoAdministradoEvento EstadoAdministrado { get; set; }

    /// <summary>Cambió de fecha o lugar.</summary>
    public bool Reprogramado { get; set; }

    /// <summary>Fecha original.</summary>
    public DateTime? FechaOriginal { get; set; }

    /// <summary>Lugar original.</summary>
    public string? LugarOriginal { get; set; }

    /// <summary>Estado mostrado.</summary>
    public EstadoEventoComprado Estado { get; set; }

    /// <summary>Todos los boletos del usuario para el evento, por asiento.</summary>
    public List<BoletoDto> Boletos { get; set; } = [];

    /// <summary>Compras del usuario para el evento, por fecha.</summary>
    public List<CompraResumenDto> Compras { get; set; } = [];

    /// <summary>Cantidad de boletos.</summary>
    public int CantidadBoletos => Boletos.Count;
}

/// <summary>Pantalla Mis boletos.</summary>
/// <param name="Pestana">Pestaña mostrada.</param>
/// <param name="Eventos">Página de eventos.</param>
/// <param name="TieneCompras">El usuario tiene al menos una compra (en cualquier pestaña).</param>
public sealed record MisBoletosDto(PestanaMisBoletos Pestana, ResultadoPaginado<EventoConBoletosDto> Eventos, bool TieneCompras);
