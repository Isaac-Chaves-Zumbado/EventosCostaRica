namespace EventosCostaRica.Application.Abstracciones;

/// <summary>
/// Repositorio base genérico para un agregado (constitución, principio I).
/// </summary>
/// <typeparam name="T">Tipo de la entidad raíz del agregado.</typeparam>
public interface IRepositorio<T>
    where T : class
{
    /// <summary>Obtiene una entidad por su identificador (con seguimiento de cambios).</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>La entidad o null si no existe.</returns>
    Task<T?> ObtenerPorIdAsync(object id, CancellationToken ct);

    /// <summary>Agrega una entidad nueva.</summary>
    /// <param name="entidad">Entidad a agregar.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Tarea asíncrona.</returns>
    Task AgregarAsync(T entidad, CancellationToken ct);

    /// <summary>Marca una entidad como modificada.</summary>
    /// <param name="entidad">Entidad modificada.</param>
    void Actualizar(T entidad);

    /// <summary>Marca una entidad para eliminar.</summary>
    /// <param name="entidad">Entidad a eliminar.</param>
    void Eliminar(T entidad);
}

/// <summary>
/// Unidad de trabajo: confirma cambios y maneja transacciones.
/// </summary>
public interface IUnidadDeTrabajo
{
    /// <summary>Guarda los cambios pendientes.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Cantidad de registros afectados.</returns>
    Task<int> GuardarCambiosAsync(CancellationToken ct);

    /// <summary>
    /// Inicia una transacción. En SQLite es inmediata (<c>BEGIN IMMEDIATE</c>): serializa las escrituras.
    /// </summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Transacción abierta; liberarla sin confirmar equivale a revertir.</returns>
    Task<ITransaccion> IniciarTransaccionAsync(CancellationToken ct);
}

/// <summary>
/// Transacción abierta. Si se libera sin llamar a <see cref="ConfirmarAsync"/>, se revierte.
/// </summary>
public interface ITransaccion : IAsyncDisposable
{
    /// <summary>Confirma la transacción.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Tarea asíncrona.</returns>
    Task ConfirmarAsync(CancellationToken ct);
}

/// <summary>
/// La base de datos estuvo ocupada por otra escritura más allá del tiempo de espera.
/// Los servicios la traducen a una respuesta 409 "Intenta de nuevo".
/// </summary>
public sealed class BaseDatosOcupadaException : Exception
{
    /// <summary>Crea la excepción.</summary>
    public BaseDatosOcupadaException()
        : base("La base de datos está ocupada.")
    {
    }

    /// <summary>Crea la excepción con un mensaje.</summary>
    /// <param name="message">Mensaje.</param>
    public BaseDatosOcupadaException(string message)
        : base(message)
    {
    }

    /// <summary>Crea la excepción con la causa original.</summary>
    /// <param name="message">Mensaje.</param>
    /// <param name="innerException">Causa.</param>
    public BaseDatosOcupadaException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Se violó una restricción de unicidad de la base de datos (por ejemplo, por una carrera entre dos
/// guardados). Los servicios la traducen a una respuesta 409.
/// </summary>
public sealed class ConflictoUnicidadException : Exception
{
    /// <summary>Crea la excepción.</summary>
    public ConflictoUnicidadException()
        : base("Se violó una restricción de unicidad.")
    {
    }

    /// <summary>Crea la excepción con un mensaje.</summary>
    /// <param name="message">Mensaje.</param>
    public ConflictoUnicidadException(string message)
        : base(message)
    {
    }

    /// <summary>Crea la excepción con la causa original.</summary>
    /// <param name="message">Mensaje.</param>
    /// <param name="innerException">Causa.</param>
    public ConflictoUnicidadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Indica si la restricción violada incluye la columna indicada.</summary>
    /// <param name="columna">Columna con el formato "Tabla.Columna" (por ejemplo "Compras.Codigo").</param>
    /// <returns>Verdadero si el mensaje de la base menciona la columna.</returns>
    public bool Afecta(string columna) => Message.Contains(columna, StringComparison.Ordinal);
}
