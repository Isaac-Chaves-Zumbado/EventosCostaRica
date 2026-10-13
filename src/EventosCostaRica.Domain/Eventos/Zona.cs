using EventosCostaRica.Domain.Comun;

namespace EventosCostaRica.Domain.Eventos;

/// <summary>Zona de precio de un evento: un rango contiguo de filas con un precio vigente.</summary>
public sealed class Zona : Entidad<int>
{
    /// <summary>Precio máximo por asiento en colones.</summary>
    public const int PrecioMaximo = 5_000_000;

    private Zona()
    {
    }

    /// <summary>Evento al que pertenece.</summary>
    public int EventoId { get; private set; }

    /// <summary>Nombre (1–50; único en el evento).</summary>
    public string Nombre { get; private set; } = string.Empty;

    /// <summary>Primera fila (1–10).</summary>
    public int FilaInicial { get; private set; }

    /// <summary>Última fila (1–10, ≥ inicial).</summary>
    public int FilaFinal { get; private set; }

    /// <summary>Precio vigente en colones (1–5.000.000).</summary>
    public int Precio { get; private set; }

    /// <summary>Indica si la fila pertenece a la zona.</summary>
    /// <param name="fila">Fila.</param>
    /// <returns>Verdadero si está en el rango.</returns>
    public bool ContieneFila(int fila) => fila >= FilaInicial && fila <= FilaFinal;

    /// <summary>Cantidad de filas de la zona.</summary>
    public int CantidadFilas => FilaFinal - FilaInicial + 1;

    /// <summary>Cambia el precio vigente (los boletos vendidos conservan el precio pagado).</summary>
    /// <param name="nuevoPrecio">Precio en colones.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado CambiarPrecio(int nuevoPrecio)
    {
        if (nuevoPrecio is < 1 or > PrecioMaximo)
        {
            return Resultado.Error($"El precio de la zona {Nombre} debe estar entre ₡1 y ₡5.000.000.");
        }

        Precio = nuevoPrecio;
        return Resultado.Exito();
    }

    /// <summary>Crea una zona ya validada por el evento.</summary>
    /// <param name="definicion">Definición.</param>
    /// <returns>Zona.</returns>
    internal static Zona Crear(DefinicionZona definicion) => new()
    {
        Nombre = definicion.Nombre.Trim(),
        FilaInicial = definicion.FilaInicial,
        FilaFinal = definicion.FilaFinal,
        Precio = definicion.Precio,
    };
}

/// <summary>Datos de una zona enviados al crear o editar un evento.</summary>
/// <param name="Id">Id de la zona existente (al editar) o null.</param>
/// <param name="Nombre">Nombre.</param>
/// <param name="FilaInicial">Primera fila (1–10).</param>
/// <param name="FilaFinal">Última fila (1–10).</param>
/// <param name="Precio">Precio en colones.</param>
public sealed record DefinicionZona(int? Id, string Nombre, int FilaInicial, int FilaFinal, int Precio);

/// <summary>Distribución de asientos de un evento.</summary>
/// <param name="Filas">Filas (1–10).</param>
/// <param name="AsientosPorFila">Asientos por fila (1–10).</param>
/// <param name="Zonas">Zonas (1–4) que cubren todas las filas.</param>
public sealed record DistribucionEvento(int Filas, int AsientosPorFila, IReadOnlyList<DefinicionZona> Zonas);

/// <summary>Datos descriptivos de un evento.</summary>
/// <param name="Nombre">Nombre (3–150).</param>
/// <param name="Descripcion">Descripción (≤2.000).</param>
/// <param name="FechaInicio">Hora de inicio en Costa Rica.</param>
/// <param name="Lugar">Lugar (3–200).</param>
public sealed record DatosEvento(string Nombre, string? Descripcion, DateTime FechaInicio, string Lugar);
