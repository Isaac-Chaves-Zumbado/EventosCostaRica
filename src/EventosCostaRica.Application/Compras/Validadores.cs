using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;
using FluentValidation;

namespace EventosCostaRica.Application.Compras;

/// <summary>Reglas comunes de una lista de asientos ("A-1").</summary>
internal static class ReglasAsientos
{
    /// <summary>Máximo de asientos por compra (la sala más grande es 10 × 10).</summary>
    public const int Maximo = FilaHelper.MaximoFilas * FilaHelper.MaximoAsientosPorFila;

    /// <summary>Aplica las reglas: al menos uno, formato válido y sin repetidos.</summary>
    /// <typeparam name="T">DTO.</typeparam>
    /// <param name="regla">Regla sobre la lista.</param>
    public static void Asientos<T>(IRuleBuilder<T, List<string>> regla) =>
        regla
            .NotEmpty().WithMessage(Compra.MensajeSinAsientos)
            .Must(a => a.Count <= Maximo).WithMessage("Demasiados asientos seleccionados")
            .Custom((asientos, contexto) =>
            {
                var invalido = asientos.FirstOrDefault(a => !PosicionAsiento.Parsear(a).EsCorrecto);
                if (invalido is not null)
                {
                    contexto.AddFailure(PosicionAsiento.MensajeNoExiste(invalido.Trim()));
                    return;
                }

                var posiciones = asientos.Select(a => PosicionAsiento.Parsear(a).Valor).ToList();
                if (posiciones.Distinct().Count() != posiciones.Count)
                {
                    contexto.AddFailure(Compra.MensajeRepetido);
                }
            });
}

/// <summary>Validador de la selección enviada al resumen.</summary>
public sealed class SeleccionAsientosDtoValidador : AbstractValidator<SeleccionAsientosDto>
{
    /// <summary>Configura las reglas.</summary>
    public SeleccionAsientosDtoValidador()
    {
        ReglasAsientos.Asientos(RuleFor(s => s.Asientos));
    }
}

/// <summary>Validador de la confirmación.</summary>
public sealed class ConfirmarCompraDtoValidador : AbstractValidator<ConfirmarCompraDto>
{
    /// <summary>Mensaje cuando faltan el token o los precios del resumen.</summary>
    public const string MensajeResumenInvalido = "La confirmación no es válida; revisa el resumen de nuevo";

    /// <summary>Configura las reglas.</summary>
    public ConfirmarCompraDtoValidador()
    {
        ReglasAsientos.Asientos(RuleFor(c => c.Asientos));
        RuleFor(c => c.TokenCompra).NotEqual(Guid.Empty).WithMessage(MensajeResumenInvalido);
        RuleFor(c => c.PreciosZonaMostrados).NotEmpty().WithMessage(MensajeResumenInvalido);
    }
}
