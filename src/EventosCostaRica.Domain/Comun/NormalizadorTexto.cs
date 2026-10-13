using System.Globalization;
using System.Text;

namespace EventosCostaRica.Domain.Comun;

/// <summary>
/// Normaliza textos para búsquedas y unicidad sin distinguir mayúsculas ni tildes
/// (SQLite no pliega acentos en <c>LIKE</c> ni en <c>lower()</c>).
/// </summary>
public static class NormalizadorTexto
{
    /// <summary>Recorta, pasa a minúsculas invariantes y elimina las marcas diacríticas.</summary>
    /// <param name="texto">Texto original (puede ser nulo).</param>
    /// <returns>Texto normalizado; vacío si el original es nulo.</returns>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        var descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);
        foreach (var caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(caracter);
            }
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Convierte un término de búsqueda en un patrón <c>LIKE %término%</c> con los comodines escapados.
    /// </summary>
    /// <param name="termino">Término escrito por el usuario.</param>
    /// <returns>Patrón para <c>LIKE</c> con <c>\</c> como carácter de escape.</returns>
    public static string PatronContiene(string? termino)
    {
        var normalizado = Normalizar(termino)
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
        return $"%{normalizado}%";
    }
}
