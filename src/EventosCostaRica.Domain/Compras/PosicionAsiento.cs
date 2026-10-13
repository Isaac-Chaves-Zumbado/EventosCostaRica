using System.Globalization;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.Domain.Compras;

/// <summary>Asiento identificado por fila (1–10, letra A–J) y número (1–10); se escribe "B-4".</summary>
/// <param name="Fila">Fila de 1 a 10.</param>
/// <param name="Numero">Número de asiento de 1 a 10.</param>
public readonly record struct PosicionAsiento(int Fila, int Numero)
{
    /// <summary>Texto "B-4".</summary>
    /// <returns>Fila como letra, guion y número (una fila fuera de A–J se muestra con su número).</returns>
    public override string ToString() => Fila is >= 1 and <= FilaHelper.MaximoFilas
        ? string.Create(CultureInfo.InvariantCulture, $"{FilaHelper.ALetra(Fila)}-{Numero}")
        : string.Create(CultureInfo.InvariantCulture, $"{Fila}-{Numero}");

    /// <summary>Interpreta un texto "B-4" (sin distinguir mayúsculas ni espacios alrededor).</summary>
    /// <param name="texto">Texto.</param>
    /// <returns>La posición o un error si el formato o el rango no son válidos.</returns>
    public static Resultado<PosicionAsiento> Parsear(string? texto)
    {
        var limpio = texto?.Trim() ?? string.Empty;
        var partes = limpio.Split('-');
        if (partes.Length == 2
            && partes[0].Length == 1
            && FilaHelper.DesdeLetra(partes[0][0]) is { } fila
            && int.TryParse(partes[1], NumberStyles.None, CultureInfo.InvariantCulture, out var numero)
            && numero is >= 1 and <= FilaHelper.MaximoAsientosPorFila)
        {
            return Resultado<PosicionAsiento>.Exito(new PosicionAsiento(fila, numero));
        }

        return Resultado<PosicionAsiento>.Error(MensajeNoExiste(limpio));
    }

    /// <summary>Mensaje para un asiento fuera de la distribución.</summary>
    /// <param name="asiento">Asiento como texto.</param>
    /// <returns>"El asiento K-11 no existe en este evento".</returns>
    public static string MensajeNoExiste(string asiento) => $"El asiento {asiento} no existe en este evento";
}
