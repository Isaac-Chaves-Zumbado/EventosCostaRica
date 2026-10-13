using EventosCostaRica.Application.Cuentas;
using FluentValidation;

namespace EventosCostaRica.Application.Usuarios;

/// <summary>Valida el filtro del listado.</summary>
public sealed class FiltroUsuariosDtoValidador : AbstractValidator<FiltroUsuariosDto>
{
    /// <summary>Configura las reglas.</summary>
    public FiltroUsuariosDtoValidador()
    {
        RuleFor(x => x.Busqueda).MaximumLength(100).WithMessage("La búsqueda no puede superar los 100 caracteres.");
        RuleFor(x => x.Pagina).GreaterThanOrEqualTo(1);
        RuleFor(x => x.Rol).IsInEnum();
        RuleFor(x => x.Estado).IsInEnum();
    }
}

/// <summary>Valida la creación de un usuario.</summary>
public sealed class CrearUsuarioDtoValidador : AbstractValidator<CrearUsuarioDto>
{
    /// <summary>Configura las reglas.</summary>
    public CrearUsuarioDtoValidador()
    {
        RuleFor(x => x.Nombre).TextoNombre("El nombre");
        RuleFor(x => x.Apellidos).TextoNombre("Los apellidos");
        RuleFor(x => x.Correo).CorreoValido();
        RuleFor(x => x.Rol).IsInEnum().WithMessage("Selecciona un rol válido.");
        RuleFor(x => x.Contrasena).PoliticaContrasena();
        RuleFor(x => x.ConfirmacionContrasena).Equal(x => x.Contrasena).WithMessage("Las contraseñas no coinciden.");
    }
}

/// <summary>Valida la edición de un usuario.</summary>
public sealed class EditarUsuarioDtoValidador : AbstractValidator<EditarUsuarioDto>
{
    /// <summary>Configura las reglas.</summary>
    public EditarUsuarioDtoValidador()
    {
        RuleFor(x => x.Nombre).TextoNombre("El nombre");
        RuleFor(x => x.Apellidos).TextoNombre("Los apellidos");
        RuleFor(x => x.Correo).CorreoValido();
        RuleFor(x => x.Rol).IsInEnum().WithMessage("Selecciona un rol válido.");
    }
}

/// <summary>Valida el restablecimiento de contraseña.</summary>
public sealed class RestablecerContrasenaDtoValidador : AbstractValidator<RestablecerContrasenaDto>
{
    /// <summary>Configura las reglas.</summary>
    public RestablecerContrasenaDtoValidador()
    {
        RuleFor(x => x.NuevaContrasena).PoliticaContrasena();
        RuleFor(x => x.ConfirmacionContrasena).Equal(x => x.NuevaContrasena).WithMessage("Las contraseñas no coinciden.");
    }
}
