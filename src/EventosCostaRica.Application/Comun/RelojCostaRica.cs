namespace EventosCostaRica.Application.Comun;

/// <summary>
/// Proporciona la hora actual de Costa Rica a partir de un <see cref="TimeProvider"/> inyectado
/// (constitución, principio III: nunca <c>DateTime.Now</c>).
/// </summary>
public sealed class RelojCostaRica
{
    private static readonly TimeZoneInfo ZonaCostaRica = TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");

    private readonly TimeProvider _timeProvider;

    /// <summary>Crea el reloj.</summary>
    /// <param name="timeProvider">Proveedor de tiempo (real o simulado en pruebas).</param>
    public RelojCostaRica(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <summary>Fecha y hora actual en Costa Rica (UTC−6, sin horario de verano).</summary>
    /// <returns>Fecha y hora local de Costa Rica.</returns>
    public DateTime AhoraCostaRica() =>
        TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), ZonaCostaRica).DateTime;

    /// <summary>Fecha actual en Costa Rica.</summary>
    /// <returns>Fecha local de Costa Rica.</returns>
    public DateOnly HoyCostaRica() => DateOnly.FromDateTime(AhoraCostaRica());
}
