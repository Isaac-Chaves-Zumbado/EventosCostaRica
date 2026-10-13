using FluentValidation;

namespace EventosCostaRica.Application.Reportes;

/// <summary>Rango de fechas resuelto para consultar.</summary>
/// <param name="Desde">Primer día incluido.</param>
/// <param name="Hasta">Último día incluido.</param>
/// <param name="Inicio">Desde a las 00:00.</param>
/// <param name="FinExclusivo">Día siguiente a Hasta a las 00:00.</param>
/// <param name="Aviso">Aviso si el rango supera 366 días.</param>
public sealed record RangoResuelto(DateOnly Desde, DateOnly Hasta, DateTime Inicio, DateTime FinExclusivo, string? Aviso)
{
    /// <summary>Indica si el rango es válido (Desde ≤ Hasta).</summary>
    public bool EsValido => Desde <= Hasta;

    /// <summary>Filtro con los valores efectivos (para mostrarlos en el formulario).</summary>
    public FiltroRangoFechasDto ComoFiltro() => new() { Desde = Desde, Hasta = Hasta };
}

/// <summary>Rango de fechas de compra (spec 007, research R2).</summary>
public static class RangoFechas
{
    /// <summary>Días por defecto (contando hoy).</summary>
    public const int DiasPorDefecto = 30;

    /// <summary>Días a partir de los cuales se avisa que el reporte puede tardar.</summary>
    public const int DiasAviso = 366;

    /// <summary>Mensaje de rango invertido.</summary>
    public const string MensajeInvertido = "La fecha inicial no puede ser posterior a la final";

    /// <summary>Aviso de rango largo.</summary>
    public const string MensajeRangoLargo = "El reporte puede tardar más";

    /// <summary>Resuelve el rango: por defecto los últimos 30 días; ambas fechas inclusivas.</summary>
    /// <param name="filtro">Filtro de la URL.</param>
    /// <param name="hoy">Hoy en Costa Rica.</param>
    /// <returns>Rango resuelto.</returns>
    public static RangoResuelto Resolver(FiltroRangoFechasDto filtro, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        var hasta = filtro.Hasta ?? hoy;
        var desde = filtro.Desde ?? hasta.AddDays(-(DiasPorDefecto - 1));
        var dias = hasta.DayNumber - desde.DayNumber + 1;
        return new RangoResuelto(
            desde,
            hasta,
            desde.ToDateTime(TimeOnly.MinValue),
            hasta.AddDays(1).ToDateTime(TimeOnly.MinValue),
            dias > DiasAviso ? MensajeRangoLargo : null);
    }
}

/// <summary>Porcentajes con un decimal y redondeo comercial (research R6).</summary>
public static class Porcentajes
{
    /// <summary>Calcula parte/total × 100; si el total es 0 devuelve 0.</summary>
    /// <param name="parte">Parte.</param>
    /// <param name="total">Total.</param>
    /// <returns>Porcentaje con 1 decimal.</returns>
    public static decimal Calcular(long parte, long total) =>
        total == 0 ? 0m : Math.Round(parte * 100m / total, 1, MidpointRounding.AwayFromZero);
}

/// <summary>Validador del rango de fechas.</summary>
public sealed class FiltroRangoFechasDtoValidador : AbstractValidator<FiltroRangoFechasDto>
{
    /// <summary>Configura las reglas.</summary>
    public FiltroRangoFechasDtoValidador()
    {
        RuleFor(f => f.Desde)
            .LessThanOrEqualTo(f => f.Hasta)
            .When(f => f.Desde is not null && f.Hasta is not null)
            .WithMessage(RangoFechas.MensajeInvertido);
    }
}

/// <summary>Validador del filtro de ocupación.</summary>
public sealed class FiltroOcupacionDtoValidador : AbstractValidator<FiltroOcupacionDto>
{
    /// <summary>Configura las reglas.</summary>
    public FiltroOcupacionDtoValidador()
    {
        RuleFor(f => f.Estado).IsInEnum().WithMessage("El estado no es válido");
        RuleFor(f => f.CategoriaId).GreaterThan(0).When(f => f.CategoriaId is not null).WithMessage("La categoría no es válida");
    }
}
