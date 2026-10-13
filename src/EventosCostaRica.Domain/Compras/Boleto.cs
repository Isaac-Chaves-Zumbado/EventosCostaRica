using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Domain.Compras;

/// <summary>Boleto de un asiento dentro de una compra.</summary>
public sealed class Boleto : Entidad<int>
{
    /// <summary>Crea un boleto (solo desde <see cref="Compra.Crear"/>).</summary>
    /// <param name="eventoId">Evento.</param>
    /// <param name="zonaId">Zona a la que pertenece la fila.</param>
    /// <param name="asiento">Asiento.</param>
    /// <param name="precioPagado">Precio vigente de la zona al confirmar.</param>
    internal Boleto(int eventoId, int zonaId, PosicionAsiento asiento, int precioPagado)
    {
        EventoId = eventoId;
        ZonaId = zonaId;
        Fila = asiento.Fila;
        Numero = asiento.Numero;
        PrecioPagado = precioPagado;
    }

    private Boleto()
    {
    }

    /// <summary>Compra.</summary>
    public int CompraId { get; private set; }

    /// <summary>Evento (copia de la compra, para el índice único del asiento).</summary>
    public int EventoId { get; private set; }

    /// <summary>Zona.</summary>
    public int ZonaId { get; private set; }

    /// <summary>Zona (navegación de solo lectura para proyecciones).</summary>
    public Zona? Zona { get; private set; }

    /// <summary>Fila (1–10).</summary>
    public int Fila { get; private set; }

    /// <summary>Número (1–10).</summary>
    public int Numero { get; private set; }

    /// <summary>Precio pagado; nunca cambia.</summary>
    public int PrecioPagado { get; private set; }

    /// <summary>Posición del asiento.</summary>
    public PosicionAsiento Asiento => new(Fila, Numero);
}
