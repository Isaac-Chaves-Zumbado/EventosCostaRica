using FluentValidation;

namespace EventosCostaRica.Application.Eventos;

/// <summary>Valida el formato de una zona (las reglas de cobertura viven en Domain).</summary>
public sealed class ZonaFormularioDtoValidador : AbstractValidator<ZonaFormularioDto>
{
    /// <summary>Configura las reglas.</summary>
    public ZonaFormularioDtoValidador()
    {
        RuleFor(x => x.Nombre).NotEmpty().WithMessage("Cada zona necesita un nombre.").MaximumLength(50);
        RuleFor(x => x.FilaInicial).InclusiveBetween(1, 10);
        RuleFor(x => x.FilaFinal).InclusiveBetween(1, 10);
        RuleFor(x => x.Precio).InclusiveBetween(1, 5_000_000).WithMessage("El precio debe estar entre ₡1 y ₡5.000.000.");
    }
}

/// <summary>Valida el formato del formulario de evento.</summary>
public sealed class EventoFormularioDtoValidador : AbstractValidator<EventoFormularioDto>
{
    /// <summary>Configura las reglas.</summary>
    public EventoFormularioDtoValidador()
    {
        RuleFor(x => x.Nombre).Must(n => (n ?? string.Empty).Trim().Length is >= 3 and <= 150)
            .WithMessage("El nombre debe tener entre 3 y 150 caracteres.");
        RuleFor(x => x.Descripcion).MaximumLength(2000).WithMessage("La descripción no puede superar los 2.000 caracteres.");
        RuleFor(x => x.Lugar).Must(l => (l ?? string.Empty).Trim().Length is >= 3 and <= 200)
            .WithMessage("El lugar debe tener entre 3 y 200 caracteres.");
        RuleFor(x => x.FechaInicio).NotEqual(default(DateTime)).WithMessage("La fecha es obligatoria.");
        RuleFor(x => x.CategoriaId).GreaterThan(0).WithMessage("Selecciona una categoría.");
        RuleFor(x => x.Filas).InclusiveBetween(1, 10).WithMessage("La cantidad de filas debe estar entre 1 y 10.");
        RuleFor(x => x.AsientosPorFila).InclusiveBetween(1, 10).WithMessage("Los asientos por fila deben estar entre 1 y 10.");
        RuleFor(x => x.Zonas).Must(z => z.Count is >= 1 and <= 4).WithMessage("El evento debe tener entre 1 y 4 zonas.");
        RuleForEach(x => x.Zonas).SetValidator(new ZonaFormularioDtoValidador());
    }
}

/// <summary>Valida el filtro del listado administrativo.</summary>
public sealed class FiltroEventosAdminDtoValidador : AbstractValidator<FiltroEventosAdminDto>
{
    /// <summary>Configura las reglas.</summary>
    public FiltroEventosAdminDtoValidador()
    {
        RuleFor(x => x.Texto).MaximumLength(100);
        RuleFor(x => x.Estado).IsInEnum();
        RuleFor(x => x.Pagina).GreaterThanOrEqualTo(1);
    }
}

/// <summary>Valida el formulario de categoría.</summary>
public sealed class CategoriaFormularioDtoValidador : AbstractValidator<CategoriaFormularioDto>
{
    /// <summary>Configura las reglas.</summary>
    public CategoriaFormularioDtoValidador()
    {
        RuleFor(x => x.Nombre).Must(n => (n ?? string.Empty).Trim().Length is >= 2 and <= 50)
            .WithMessage("El nombre de la categoría debe tener entre 2 y 50 caracteres.");
    }
}
