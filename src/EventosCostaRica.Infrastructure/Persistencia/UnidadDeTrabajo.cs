using EventosCostaRica.Application.Abstracciones;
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
    public Task<int> GuardarCambiosAsync(CancellationToken ct) => _contexto.SaveChangesAsync(ct);

    /// <inheritdoc />
    public async Task<ITransaccion> IniciarTransaccionAsync(CancellationToken ct)
    {
        // Microsoft.Data.Sqlite inicia transacciones no diferidas (BEGIN IMMEDIATE): serializan escrituras.
        var transaccion = await _contexto.Database.BeginTransactionAsync(ct);
        return new Transaccion(transaccion);
    }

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
