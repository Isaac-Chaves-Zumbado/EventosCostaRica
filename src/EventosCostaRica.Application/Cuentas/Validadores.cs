using EventosCostaRica.Domain.Usuarios;
using System.Text.RegularExpressions;
using FluentValidation;

namespace EventosCostaRica.Application.Cuentas;

/// <summary>Reglas comunes de formato (política de contraseñas, nombres y correo).</summary>
public static partial class ReglasContrasena
{
    /// <summary>Longitud mínima de la contraseña.</summary>
    public const int LongitudMinima = 8;

    /// <summary>Aplica la política de contraseñas (FR-008 de la spec 001).</summary>
    /// <typeparam name="T">Tipo del objeto validado.</typeparam>
    /// <param name="regla">Regla sobre la contraseña.</param>
    /// <returns>La regla con la política aplicada.</returns>
    public static IRuleBuilderOptions<T, string> PoliticaContrasena<T>(this IRuleBuilder<T, string> regla) =>
        regla
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(LongitudMinima).WithMessage("La contraseña debe tener al menos 8 caracteres.")
            .Matches("[A-Z]").WithMessage("La contraseña debe incluir una letra mayúscula.")
            .Matches("[a-z]").WithMessage("La contraseña debe incluir una letra minúscula.")
            .Matches("[0-9]").WithMessage("La contraseña debe incluir un número.");

    /// <summary>Nombre o apellidos: obligatorio, 1–100 caracteres no vacíos.</summary>
    /// <typeparam name="T">Tipo del objeto validado.</typeparam>
    /// <param name="regla">Regla sobre el texto.</param>
    /// <param name="campo">Nombre del campo para el mensaje.</param>
    /// <returns>La regla configurada.</returns>
    public static IRuleBuilderOptions<T, string> TextoNombre<T>(this IRuleBuilder<T, string> regla, string campo) =>
        regla
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage($"{campo} es obligatorio.")
            .Must(t => (t ?? string.Empty).Trim().Length <= Usuario.LongitudMaximaNombre)
            .WithMessage($"{campo} no puede superar los 100 caracteres.");

    /// <summary>Correo: obligatorio, formato válido y máximo 150 caracteres.</summary>
    /// <typeparam name="T">Tipo del objeto validado.</typeparam>
    /// <param name="regla">Regla sobre el correo.</param>
    /// <returns>La regla configurada.</returns>
    public static IRuleBuilderOptions<T, string> CorreoValido<T>(this IRuleBuilder<T, string> regla) =>
        regla
            .Must(c => !string.IsNullOrWhiteSpace(c)).WithMessage("El correo es obligatorio.")
            .Must(c => Usuario.NormalizarCorreo(c).Length <= Usuario.LongitudMaximaCorreo)
            .WithMessage("El correo no puede superar los 150 caracteres.")
            .Must(c => string.IsNullOrWhiteSpace(c) || FormatoCorreo.IsMatch(Usuario.NormalizarCorreo(c)))
            .WithMessage("El correo no tiene un formato válido.");

    private static Regex FormatoCorreo => ExpresionCorreo();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex ExpresionCorreo();
}

/// <summary>Valida el formulario de inicio de sesión.</summary>
public sealed class IniciarSesionDtoValidador : AbstractValidator<IniciarSesionDto>
{
    /// <summary>Configura las reglas.</summary>
    public IniciarSesionDtoValidador()
    {
        RuleFor(x => x.Correo).CorreoValido();
        RuleFor(x => x.Contrasena).NotEmpty().WithMessage("La contraseña es obligatoria.");
    }
}

/// <summary>Valida el registro público.</summary>
public sealed class RegistroClienteDtoValidador : AbstractValidator<RegistroClienteDto>
{
    /// <summary>Configura las reglas.</summary>
    public RegistroClienteDtoValidador()
    {
        RuleFor(x => x.Nombre).TextoNombre("El nombre");
        RuleFor(x => x.Apellidos).TextoNombre("Los apellidos");
        RuleFor(x => x.Correo).CorreoValido();
        RuleFor(x => x.Contrasena).PoliticaContrasena();
        RuleFor(x => x.ConfirmacionContrasena)
            .Equal(x => x.Contrasena).WithMessage("Las contraseñas no coinciden.");
    }
}

/// <summary>Valida la actualización del perfil.</summary>
public sealed class ActualizarPerfilDtoValidador : AbstractValidator<ActualizarPerfilDto>
{
    /// <summary>Configura las reglas.</summary>
    public ActualizarPerfilDtoValidador()
    {
        RuleFor(x => x.Nombre).TextoNombre("El nombre");
        RuleFor(x => x.Apellidos).TextoNombre("Los apellidos");
    }
}

/// <summary>Valida el cambio de contraseña.</summary>
public sealed class CambiarContrasenaDtoValidador : AbstractValidator<CambiarContrasenaDto>
{
    /// <summary>Configura las reglas.</summary>
    public CambiarContrasenaDtoValidador()
    {
        RuleFor(x => x.ContrasenaActual).NotEmpty().WithMessage("La contraseña actual es obligatoria.");
        RuleFor(x => x.NuevaContrasena).PoliticaContrasena();
        RuleFor(x => x.ConfirmacionContrasena)
            .Equal(x => x.NuevaContrasena).WithMessage("Las contraseñas no coinciden.");
    }
}
