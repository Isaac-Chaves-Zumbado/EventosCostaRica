namespace EventosCostaRica.Domain.Eventos;

/// <summary>Estado que asigna el administrador a un evento (se persiste).</summary>
public enum EstadoAdministradoEvento
{
    /// <summary>En preparación; no visible al público.</summary>
    Borrador = 1,

    /// <summary>Visible en la cartelera y a la venta.</summary>
    Publicado = 2,

    /// <summary>Cancelado tras haber sido publicado.</summary>
    Cancelado = 3,
}

/// <summary>Estado efectivo de un evento (incluye los calculados Agotado y Finalizado).</summary>
public enum EstadoEvento
{
    /// <summary>Borrador.</summary>
    Borrador = 1,

    /// <summary>Publicado con venta abierta.</summary>
    Publicado = 2,

    /// <summary>Publicado sin asientos disponibles.</summary>
    Agotado = 3,

    /// <summary>Alcanzó su hora de inicio.</summary>
    Finalizado = 4,

    /// <summary>Cancelado.</summary>
    Cancelado = 5,

    /// <summary>Borrador eliminado (borrado lógico).</summary>
    Eliminado = 6,
}

/// <summary>Conversión entre número de fila (1–10) y letra (A–J).</summary>
public static class FilaHelper
{
    /// <summary>Cantidad máxima de filas.</summary>
    public const int MaximoFilas = 10;

    /// <summary>Cantidad máxima de asientos por fila.</summary>
    public const int MaximoAsientosPorFila = 10;

    /// <summary>Convierte un número de fila a su letra.</summary>
    /// <param name="fila">Fila de 1 a 10.</param>
    /// <returns>Letra de A a J.</returns>
    public static char ALetra(int fila) =>
        fila is >= 1 and <= MaximoFilas
            ? (char)('A' + fila - 1)
            : throw new ArgumentOutOfRangeException(nameof(fila), fila, "La fila debe estar entre 1 y 10.");

    /// <summary>Convierte una letra (A–J, sin distinguir mayúsculas) a número de fila.</summary>
    /// <param name="letra">Letra.</param>
    /// <returns>Número de fila o null si la letra no es válida.</returns>
    public static int? DesdeLetra(char letra)
    {
        var mayuscula = char.ToUpperInvariant(letra);
        return mayuscula is >= 'A' and <= 'J' ? mayuscula - 'A' + 1 : null;
    }
}

/// <summary>Calcula el estado efectivo de un evento (spec 003 research R1).</summary>
public static class CalculadoraEstadoEvento
{
    /// <summary>
    /// Precedencia: Eliminado → Cancelado → Borrador → Finalizado → Agotado → Publicado.
    /// </summary>
    /// <param name="estadoAdministrado">Estado persistido.</param>
    /// <param name="eliminado">Borrado lógico.</param>
    /// <param name="fechaInicio">Hora de inicio (Costa Rica).</param>
    /// <param name="capacidad">Asientos totales.</param>
    /// <param name="vendidos">Boletos vendidos.</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <returns>Estado efectivo.</returns>
    public static EstadoEvento Calcular(
        EstadoAdministradoEvento estadoAdministrado,
        bool eliminado,
        DateTime fechaInicio,
        int capacidad,
        int vendidos,
        DateTime ahora)
    {
        if (eliminado)
        {
            return EstadoEvento.Eliminado;
        }

        return estadoAdministrado switch
        {
            EstadoAdministradoEvento.Cancelado => EstadoEvento.Cancelado,
            EstadoAdministradoEvento.Borrador => EstadoEvento.Borrador,
            _ when fechaInicio <= ahora => EstadoEvento.Finalizado,
            _ when vendidos >= capacidad => EstadoEvento.Agotado,
            _ => EstadoEvento.Publicado,
        };
    }
}
