using EventosCostaRica.Application.Abstracciones;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EventosCostaRica.Infrastructure.Persistencia;

/// <summary>Repositorio genérico sobre <see cref="AppDbContext"/>.</summary>
/// <typeparam name="T">Tipo de la entidad.</typeparam>
internal class Repositorio<T> : IRepositorio<T>
    where T : class
{
    /// <summary>Crea el repositorio.</summary>
    /// <param name="contexto">Contexto de datos.</param>
    public Repositorio(AppDbContext contexto)
    {
        Contexto = contexto;
    }

    /// <summary>Contexto de datos compartido con la unidad de trabajo.</summary>
    protected AppDbContext Contexto { get; }

    /// <inheritdoc />
    public async Task<T?> ObtenerPorIdAsync(object id, CancellationToken ct) =>
        await Contexto.Set<T>().FindAsync([id], ct);

    /// <inheritdoc />
    public async Task AgregarAsync(T entidad, CancellationToken ct) =>
        await Contexto.Set<T>().AddAsync(entidad, ct);

    /// <inheritdoc />
    public void Actualizar(T entidad) => Contexto.Set<T>().Update(entidad);

    /// <inheritdoc />
    public void Eliminar(T entidad) => Contexto.Set<T>().Remove(entidad);
}

/// <summary>Unidad de trabajo sobre <see cref="AppDbContext"/>.</summary>
internal sealed class UnidadDeTrabajo : IUnidadDeTrabajo
{
    private readonly AppDbContext _contexto;

    /// <summary>Crea la unidad de trabajo.</summary>
    /// <param name="contexto">Contexto de datos.</param>
    public UnidadDeTrabajo(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <inheritdoc />
    public async Task<int> GuardarCambiosAsync(CancellationToken ct)
    {
        try
        {
            return await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsBaseOcupada(ex.InnerException))
        {
            throw new BaseDatosOcupadaException("La base de datos está ocupada.", ex);
        }
        catch (DbUpdateException ex) when (EsViolacionUnica(ex.InnerException))
        {
            throw new ConflictoUnicidadException("Se violó una restricción de unicidad.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ITransaccion> IniciarTransaccionAsync(CancellationToken ct)
    {
        try
        {
            // Microsoft.Data.Sqlite inicia transacciones no diferidas (BEGIN IMMEDIATE): serializan escrituras.
            var transaccion = await _contexto.Database.BeginTransactionAsync(ct);
            return new Transaccion(transaccion);
        }
        catch (SqliteException ex) when (EsBaseOcupada(ex))
        {
            throw new BaseDatosOcupadaException("La base de datos está ocupada.", ex);
        }
    }

    /// <summary>Indica si el error es SQLITE_BUSY o SQLITE_LOCKED.</summary>
    /// <param name="error">Error.</param>
    /// <returns>Verdadero si la base estaba ocupada.</returns>
    internal static bool EsBaseOcupada(Exception? error) =>
        error is SqliteException { SqliteErrorCode: 5 or 6 };

    /// <summary>Indica si el error es una violación de UNIQUE o PRIMARY KEY (SQLITE_CONSTRAINT).</summary>
    /// <param name="error">Error.</param>
    /// <returns>Verdadero si se violó una restricción de unicidad.</returns>
    internal static bool EsViolacionUnica(Exception? error) =>
        error is SqliteException { SqliteErrorCode: 19, SqliteExtendedErrorCode: 2067 or 1555 };

    /// <summary>Adaptador de <see cref="IDbContextTransaction"/>.</summary>
    private sealed class Transaccion : ITransaccion
    {
        private readonly IDbContextTransaction _transaccion;

        public Transaccion(IDbContextTransaction transaccion)
        {
            _transaccion = transaccion;
        }

        public Task ConfirmarAsync(CancellationToken ct) => _transaccion.CommitAsync(ct);

        public ValueTask DisposeAsync() => _transaccion.DisposeAsync();
    }
}
