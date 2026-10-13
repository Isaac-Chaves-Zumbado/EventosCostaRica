using EventosCostaRica.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.IntegrationTests.Infraestructura;

/// <summary>Base SQLite en memoria con las migraciones aplicadas (sin servidor web).</summary>
public sealed class BaseDatosSqliteEnMemoria : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    /// <summary>Abre la conexión y aplica las migraciones.</summary>
    public BaseDatosSqliteEnMemoria()
    {
        _conexion.Open();
        using var contexto = CrearContexto();
        contexto.Database.Migrate();
    }

    /// <summary>Crea un contexto nuevo sobre la misma base.</summary>
    /// <returns>Contexto de datos.</returns>
    public AppDbContext CrearContexto() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexion).Options);

    /// <inheritdoc />
    public void Dispose() => _conexion.Dispose();
}
