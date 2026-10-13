using System.Globalization;

namespace EventosCostaRica.Application.Comun;

/// <summary>
/// Formatos de Costa Rica deterministas (spec 004, research R3): fechas "sáb 14/11/2026, 8:00 p. m."
/// y montos "₡25.000", independientemente de la cultura del equipo.
/// </summary>
public static class FormatoCostaRica
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CR");

    private static readonly NumberFormatInfo NumerosColones = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ",",
        NumberGroupSizes = [3],
        NumberDecimalDigits = 0,
    };

    private static readonly NumberFormatInfo NumerosPorcentaje = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ",",
        NumberGroupSizes = [3],
        NumberDecimalDigits = 1,
    };

    /// <summary>Fecha y hora: "sáb 14/11/2026, 8:00 p. m.".</summary>
    /// <param name="fecha">Fecha en hora de Costa Rica.</param>
    /// <returns>Texto formateado.</returns>
    public static string Fecha(DateTime fecha)
    {
        var dia = Cultura.DateTimeFormat.GetAbbreviatedDayName(fecha.DayOfWeek).TrimEnd('.');
        var hora = fecha.Hour % 12 == 0 ? 12 : fecha.Hour % 12;
        var periodo = fecha.Hour < 12 ? "a. m." : "p. m.";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{dia} {fecha:dd/MM/yyyy}, {hora}:{fecha:mm} {periodo}");
    }

    /// <summary>Solo la fecha: "14/11/2026".</summary>
    /// <param name="fecha">Fecha.</param>
    /// <returns>Texto formateado.</returns>
    public static string FechaCorta(DateTime fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Monto en colones: "₡25.000".</summary>
    /// <param name="monto">Monto entero en colones.</param>
    /// <returns>Texto formateado.</returns>
    public static string Colones(long monto) => "₡" + monto.ToString("N0", NumerosColones);

    /// <summary>Porcentaje con un decimal: "45,5 %".</summary>
    /// <param name="valor">Porcentaje (0–100).</param>
    /// <returns>Texto formateado.</returns>
    public static string Porcentaje(decimal valor) => valor.ToString("N1", NumerosPorcentaje) + " %";
}
