using EventosCostaRica.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Infraestructura;

/// <summary>
/// Variante con SQLite en un archivo temporal: cada DbContext abre su propia conexión, lo que
/// permite probar concurrencia real (transacciones inmediatas compitiendo por el bloqueo).
/// </summary>
public sealed class FabricaArchivoPruebas : FabricaAplicacionPruebas
{
    private readonly string _archivo = Path.Combine(Path.GetTempPath(), $"eventoscr-pruebas-{Guid.NewGuid():N}.db");

    /// <inheritdoc />
    protected override void ConfigurarBaseDatos(IServiceCollection services) =>
        services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={_archivo};Pooling=False;Default Timeout=30"));

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            SqliteConnection.ClearAllPools();
            try
            {
                File.Delete(_archivo);
            }
            catch (IOException)
            {
                // El archivo temporal se limpia en la siguiente ejecución del sistema.
            }
        }
    }
}
