using FluentValidation.Results;

namespace EventosCostaRica.Application.Comun;

/// <summary>Conversión de resultados de FluentValidation a <see cref="Respuesta{T}"/>.</summary>
public static class ExtensionesValidacion
{
    /// <summary>Mensaje general de las respuestas de validación.</summary>
    public const string MensajeValidacion = "Revisa los datos ingresados.";

    /// <summary>Agrupa los errores por propiedad.</summary>
    /// <param name="resultado">Resultado de la validación.</param>
    /// <returns>Errores por campo.</returns>
    public static IReadOnlyDictionary<string, string[]> AErrores(this ValidationResult resultado) =>
        resultado.Errors
            .GroupBy(e => e.PropertyName, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct(StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);

    /// <summary>Crea una respuesta 400 a partir de una validación fallida.</summary>
    /// <typeparam name="T">Tipo de la respuesta.</typeparam>
    /// <param name="resultado">Resultado de la validación.</param>
    /// <returns>Respuesta 400 con los errores por campo.</returns>
    public static Respuesta<T> ARespuesta<T>(this ValidationResult resultado) =>
        Respuesta<T>.Validacion(MensajeValidacion, resultado.AErrores());
}
