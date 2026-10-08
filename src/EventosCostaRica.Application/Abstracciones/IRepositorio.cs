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
