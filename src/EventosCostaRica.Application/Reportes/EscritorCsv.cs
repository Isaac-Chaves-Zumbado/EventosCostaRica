using System.Globalization;
using System.Text;

namespace EventosCostaRica.Application.Reportes;

/// <summary>
/// Builder de CSV compatible con Excel en español (spec 007, research R5): separador ";", fin de línea
/// CRLF, UTF-8 con BOM, comillas cuando hace falta y protección contra inyección de fórmulas.
/// </summary>
public sealed class EscritorCsv
{
    /// <summary>Tipo de contenido de la descarga.</summary>
    public const string TipoContenido = "text/csv; charset=utf-8";

    private const char Separador = ';';
    private const string FinDeLinea = "\r\n";

    private static readonly NumberFormatInfo Decimales = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = string.Empty };
    private static readonly char[] CaracteresConComillas = [Separador, '"', '\r', '\n'];
    private static readonly char[] InicioDeFormula = ['=', '+', '-', '@', '\t', '\r'];

    private readonly StringBuilder _texto = new();

    /// <summary>Escribe la fila de encabezados.</summary>
    /// <param name="columnas">Nombres de columna.</param>
    /// <returns>El mismo escritor.</returns>
    public EscritorCsv Encabezados(params string[] columnas) => Fila(columnas);

    /// <summary>Escribe una fila aplicando formato y escape a cada valor.</summary>
    /// <param name="valores">Valores (texto, enteros, decimales, fechas, booleanos o null).</param>
    /// <returns>El mismo escritor.</returns>
    public EscritorCsv Fila(params object?[] valores)
    {
        ArgumentNullException.ThrowIfNull(valores);
        _texto.AppendJoin(Separador, valores.Select(Formatear)).Append(FinDeLinea);
        return this;
    }

    /// <summary>Contenido en UTF-8 con BOM.</summary>
    /// <returns>Bytes del archivo.</returns>
    public byte[] ObtenerBytes()
    {
        var codificacion = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        return [.. codificacion.GetPreamble(), .. codificacion.GetBytes(_texto.ToString())];
    }

    private static string Formatear(object? valor) => valor switch
    {
        null => string.Empty,
        string texto => Escapar(ProtegerFormula(texto)),
        bool booleano => booleano ? "Sí" : "No",
        int or long => Convert.ToString(valor, CultureInfo.InvariantCulture)!,
        decimal numero => numero.ToString("0.0", Decimales),
        DateOnly fecha => fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime fecha => fecha.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        _ => Escapar(ProtegerFormula(Convert.ToString(valor, CultureInfo.InvariantCulture) ?? string.Empty)),
    };

    /// <summary>Un texto que Excel interpretaría como fórmula se prefija con apóstrofo.</summary>
    private static string ProtegerFormula(string texto) =>
        texto.Length > 0 && InicioDeFormula.Contains(texto[0]) ? "'" + texto : texto;

    private static string Escapar(string texto) =>
        texto.IndexOfAny(CaracteresConComillas) >= 0
            ? "\"" + texto.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : texto;
}
