namespace EventosCostaRica.Application.Comun;

/// <summary>
/// Contrato uniforme de respuesta de todos los servicios de Application (constitución, principio II).
/// </summary>
/// <typeparam name="T">Tipo del dato devuelto.</typeparam>
public sealed record Respuesta<T>
{
    private static readonly IReadOnlyDictionary<string, string[]> SinErrores =
        new Dictionary<string, string[]>();

    private Respuesta(bool esCorrecto, string mensaje, int codigo, T? dato, IReadOnlyDictionary<string, string[]>? errores)
    {
        EsCorrecto = esCorrecto;
        Mensaje = mensaje;
        Codigo = codigo;
        Dato = dato;
        Errores = errores ?? SinErrores;
    }

    /// <summary>Indica si la operación fue exitosa.</summary>
    public bool EsCorrecto { get; }

    /// <summary>Mensaje para el usuario.</summary>
    public string Mensaje { get; }

    /// <summary>Código estándar: 200, 400, 401, 403, 404, 409 o 500.</summary>
    public int Codigo { get; }

    /// <summary>Dato devuelto (en éxito o, en algunos conflictos, información del conflicto).</summary>
    public T? Dato { get; }

    /// <summary>Errores de validación por campo.</summary>
    public IReadOnlyDictionary<string, string[]> Errores { get; }

    /// <summary>Respuesta exitosa (200).</summary>
    /// <param name="dato">Dato devuelto.</param>
    /// <param name="mensaje">Mensaje opcional para el usuario.</param>
    /// <returns>Respuesta 200.</returns>
    public static Respuesta<T> Exito(T dato, string mensaje = "") =>
        new(true, mensaje, CodigosRespuesta.Exito, dato, null);

    /// <summary>Error de validación o regla de negocio (400).</summary>
    /// <param name="mensaje">Mensaje general.</param>
    /// <param name="errores">Errores por campo.</param>
    /// <param name="dato">Dato alternativo a mostrar pese al error (por ejemplo la cartelera sin filtros).</param>
    /// <returns>Respuesta 400.</returns>
    public static Respuesta<T> Validacion(string mensaje, IReadOnlyDictionary<string, string[]>? errores = null, T? dato = default) =>
        new(false, mensaje, CodigosRespuesta.Validacion, dato, errores);

    /// <summary>Credenciales inválidas o sin autenticar (401).</summary>
    /// <param name="mensaje">Mensaje para el usuario.</param>
    /// <returns>Respuesta 401.</returns>
    public static Respuesta<T> NoAutorizado(string mensaje) =>
        new(false, mensaje, CodigosRespuesta.NoAutorizado, default, null);

    /// <summary>Acceso prohibido (403).</summary>
    /// <param name="mensaje">Mensaje para el usuario.</param>
    /// <returns>Respuesta 403.</returns>
    public static Respuesta<T> Prohibido(string mensaje) =>
        new(false, mensaje, CodigosRespuesta.Prohibido, default, null);

    /// <summary>Recurso inexistente (404). Nunca se devuelve un objeto vacío ni null.</summary>
    /// <param name="mensaje">Mensaje para el usuario.</param>
    /// <returns>Respuesta 404.</returns>
    public static Respuesta<T> NoEncontrado(string mensaje) =>
        new(false, mensaje, CodigosRespuesta.NoEncontrado, default, null);

    /// <summary>Conflicto (409), opcionalmente con información del conflicto.</summary>
    /// <param name="mensaje">Mensaje para el usuario.</param>
    /// <param name="dato">Información del conflicto.</param>
    /// <returns>Respuesta 409.</returns>
    public static Respuesta<T> Conflicto(string mensaje, T? dato = default) =>
        new(false, mensaje, CodigosRespuesta.Conflicto, dato, null);

    /// <summary>Error inesperado (500), sin detalles internos.</summary>
    /// <param name="mensaje">Mensaje para el usuario.</param>
    /// <returns>Respuesta 500.</returns>
    public static Respuesta<T> Error(string mensaje) =>
        new(false, mensaje, CodigosRespuesta.Error, default, null);
}

/// <summary>Códigos estándar de <see cref="Respuesta{T}"/>.</summary>
public static class CodigosRespuesta
{
    /// <summary>Éxito.</summary>
    public const int Exito = 200;

    /// <summary>Validación o regla de negocio.</summary>
    public const int Validacion = 400;

    /// <summary>No autenticado o credenciales inválidas.</summary>
    public const int NoAutorizado = 401;

    /// <summary>Acceso prohibido.</summary>
    public const int Prohibido = 403;

    /// <summary>Recurso no encontrado.</summary>
    public const int NoEncontrado = 404;

    /// <summary>Conflicto.</summary>
    public const int Conflicto = 409;

    /// <summary>Error inesperado.</summary>
    public const int Error = 500;
}
