using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Domain.Compras;

/// <summary>Compra confirmada de uno o más boletos de un evento (raíz del agregado).</summary>
public sealed class Compra : Entidad<int>
{
    /// <summary>Longitud del código ("ECR-" + 8).</summary>
    public const int LongitudCodigo = 12;

    /// <summary>Selección vacía.</summary>
    public const string MensajeSinAsientos = "Selecciona al menos un asiento";

    /// <summary>Asiento repetido en la selección.</summary>
    public const string MensajeRepetido = "Asiento repetido";

    /// <summary>Evento inexistente, borrador, eliminado o cancelado.</summary>
    public const string MensajeNoDisponible = "El evento ya no está disponible";

    /// <summary>El evento ya empezó.</summary>
    public const string MensajeVentaCerrada = "La venta de este evento está cerrada";

    /// <summary>No quedan asientos.</summary>
    public const string MensajeAgotado = "Evento agotado";

    private readonly List<Boleto> _boletos = [];

    private Compra()
    {
    }

    /// <summary>Código "ECR-XXXXXXXX" (único).</summary>
    public string Codigo { get; private set; } = string.Empty;

    /// <summary>Usuario que compró.</summary>
    public Guid CompradorId { get; private set; }

    /// <summary>Evento.</summary>
    public int EventoId { get; private set; }

    /// <summary>Evento (navegación de solo lectura para proyecciones).</summary>
    public Evento? Evento { get; private set; }

    /// <summary>Fecha y hora de la compra (Costa Rica).</summary>
    public DateTime FechaCompra { get; private set; }

    /// <summary>Suma del precio pagado de los boletos.</summary>
    public int Total { get; private set; }

    /// <summary>Token del resumen que originó la compra (idempotencia).</summary>
    public Guid TokenIdempotencia { get; private set; }

    /// <summary>Boletos.</summary>
    public IReadOnlyCollection<Boleto> Boletos => _boletos;

    /// <summary>Mensaje que impide la venta según el estado efectivo del evento, o null si se puede vender.</summary>
    /// <param name="estado">Estado efectivo.</param>
    /// <returns>Mensaje o null.</returns>
    public static string? MensajeVenta(EstadoEvento estado) => estado switch
    {
        EstadoEvento.Publicado => null,
        EstadoEvento.Finalizado => MensajeVentaCerrada,
        EstadoEvento.Agotado => MensajeAgotado,
        _ => MensajeNoDisponible,
    };

    /// <summary>Mensaje de asientos ya vendidos.</summary>
    /// <param name="asientos">Asientos en conflicto.</param>
    /// <returns>"Estos asientos ya no están disponibles: B-4, B-5".</returns>
    public static string MensajeAsientosVendidos(IEnumerable<PosicionAsiento> asientos) =>
        "Estos asientos ya no están disponibles: " + string.Join(", ", Ordenar(asientos));

    /// <summary>Ordena asientos por fila y número.</summary>
    /// <param name="asientos">Asientos.</param>
    /// <returns>Asientos ordenados.</returns>
    public static IEnumerable<PosicionAsiento> Ordenar(IEnumerable<PosicionAsiento> asientos) =>
        asientos.OrderBy(a => a.Fila).ThenBy(a => a.Numero);

    /// <summary>Crea la compra aplicando las reglas de venta (spec 005 data-model).</summary>
    /// <param name="evento">Evento con sus zonas.</param>
    /// <param name="compradorId">Comprador.</param>
    /// <param name="asientos">Asientos seleccionados.</param>
    /// <param name="vendidos">Asientos ya vendidos del evento (leídos dentro de la transacción).</param>
    /// <param name="codigo">Código generado.</param>
    /// <param name="token">Token de idempotencia.</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <returns>La compra o el error de la primera regla incumplida.</returns>
    public static Resultado<Compra> Crear(
        Evento evento,
        Guid compradorId,
        IReadOnlyCollection<PosicionAsiento> asientos,
        IReadOnlySet<PosicionAsiento> vendidos,
        string codigo,
        Guid token,
        DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(evento);
        ArgumentNullException.ThrowIfNull(asientos);
        ArgumentNullException.ThrowIfNull(vendidos);

        if (asientos.Count == 0)
        {
            return Resultado<Compra>.Error(MensajeSinAsientos);
        }

        if (asientos.Distinct().Count() != asientos.Count)
        {
            return Resultado<Compra>.Error(MensajeRepetido);
        }

        if (MensajeVenta(evento.ObtenerEstado(ahora, vendidos.Count)) is { } mensajeVenta)
        {
            return Resultado<Compra>.Error(mensajeVenta);
        }

        var fuera = asientos
            .Where(a => a.Fila < 1 || a.Numero < 1 || a.Fila > evento.Filas || a.Numero > evento.AsientosPorFila || evento.ZonaDeFila(a.Fila) is null)
            .Select(a => (PosicionAsiento?)a)
            .FirstOrDefault();
        if (fuera is { } asientoFuera)
        {
            return Resultado<Compra>.Error(PosicionAsiento.MensajeNoExiste(asientoFuera.ToString()));
        }

        var ocupados = asientos.Where(vendidos.Contains).ToList();
        if (ocupados.Count > 0)
        {
            return Resultado<Compra>.Error(MensajeAsientosVendidos(ocupados));
        }

        var compra = new Compra
        {
            Codigo = codigo,
            CompradorId = compradorId,
            EventoId = evento.Id,
            FechaCompra = ahora,
            TokenIdempotencia = token,
        };
        foreach (var asiento in Ordenar(asientos))
        {
            var zona = evento.ZonaDeFila(asiento.Fila)!;
            compra._boletos.Add(new Boleto(evento.Id, zona.Id, asiento, zona.Precio));
        }

        compra.Total = compra._boletos.Sum(b => b.PrecioPagado);
        return Resultado<Compra>.Exito(compra);
    }

    /// <summary>Reemplaza el código antes de guardar (colisión con otro código existente).</summary>
    /// <param name="codigo">Código nuevo.</param>
    public void CambiarCodigo(string codigo) => Codigo = codigo;
}
