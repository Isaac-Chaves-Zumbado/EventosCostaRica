namespace EventosCostaRica.Domain.Comun;

/// <summary>
/// Resultado de aplicar una regla de negocio. Las reglas nunca lanzan excepciones
/// (constitución, principio II): devuelven un <see cref="Resultado"/> correcto o con error.
/// </summary>
public class Resultado
{
    /// <summary>Crea un resultado.</summary>
    /// <param name="esCorrecto">Indica si la regla se cumplió.</param>
    /// <param name="mensaje">Mensaje para el usuario; vacío cuando es correcto.</param>
    protected Resultado(bool esCorrecto, string mensaje)
    {
        EsCorrecto = esCorrecto;
        Mensaje = mensaje;
    }

    /// <summary>Indica si la regla se cumplió.</summary>
    public bool EsCorrecto { get; }

    /// <summary>Mensaje de error (o vacío cuando es correcto).</summary>
    public string Mensaje { get; }

    /// <summary>Crea un resultado correcto.</summary>
    /// <returns>Resultado correcto.</returns>
    public static Resultado Exito() => new(true, string.Empty);

    /// <summary>Crea un resultado con error.</summary>
    /// <param name="mensaje">Mensaje para el usuario.</param>
    /// <returns>Resultado con error.</returns>
    public static Resultado Error(string mensaje) => new(false, mensaje);
}

/// <summary>
/// Resultado de una regla de negocio que, si es correcta, produce un valor.
/// </summary>
/// <typeparam name="T">Tipo del valor producido.</typeparam>
public sealed class Resultado<T> : Resultado
{
    private Resultado(bool esCorrecto, string mensaje, T? valor)
        : base(esCorrecto, mensaje)
    {
        Valor = valor;
    }

    /// <summary>Valor producido; solo tiene sentido cuando <see cref="Resultado.EsCorrecto"/> es verdadero.</summary>
    public T? Valor { get; }

    /// <summary>Crea un resultado correcto con su valor.</summary>
    /// <param name="valor">Valor producido.</param>
    /// <returns>Resultado correcto.</returns>
    public static Resultado<T> Exito(T valor) => new(true, string.Empty, valor);

    /// <summary>Crea un resultado con error.</summary>
    /// <param name="mensaje">Mensaje para el usuario.</param>
    /// <returns>Resultado con error.</returns>
    public static new Resultado<T> Error(string mensaje) => new(false, mensaje, default);
}
