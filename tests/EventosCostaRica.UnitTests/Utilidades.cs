using AutoMapper;
using EventosCostaRica.Application.Comun;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace EventosCostaRica.UnitTests;

/// <summary>Utilidades compartidas por las pruebas unitarias.</summary>
internal static class Utilidades
{
    /// <summary>Fecha fija de referencia: 2026-10-07 12:00 hora de Costa Rica (18:00 UTC).</summary>
    public static readonly DateTimeOffset AhoraUtc = new(2026, 10, 7, 18, 0, 0, TimeSpan.Zero);

    /// <summary>Hora local de Costa Rica equivalente a <see cref="AhoraUtc"/>.</summary>
    public static readonly DateTime AhoraCostaRica = new(2026, 10, 7, 12, 0, 0);

    /// <summary>Crea un reloj de Costa Rica con tiempo simulado.</summary>
    /// <param name="utc">Instante UTC (por defecto <see cref="AhoraUtc"/>).</param>
    /// <returns>Reloj y proveedor de tiempo simulado.</returns>
    public static (RelojCostaRica Reloj, FakeTimeProvider Tiempo) CrearReloj(DateTimeOffset? utc = null)
    {
        var tiempo = new FakeTimeProvider(utc ?? AhoraUtc);
        return (new RelojCostaRica(tiempo), tiempo);
    }

    /// <summary>Crea un mapper con los perfiles indicados.</summary>
    /// <param name="perfiles">Perfiles de AutoMapper.</param>
    /// <returns>Mapper configurado.</returns>
    public static IMapper CrearMapper(params Profile[] perfiles)
    {
        var configuracion = new MapperConfiguration(
            cfg =>
            {
                foreach (var perfil in perfiles)
                {
                    cfg.AddProfile(perfil);
                }
            },
            NullLoggerFactory.Instance);
        configuracion.AssertConfigurationIsValid();
        return configuracion.CreateMapper();
    }
}
