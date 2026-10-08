using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Application.Usuarios;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Usuarios;

namespace EventosCostaRica.Application.Abstracciones;

/// <summary>
/// Consultas de usuarios. Se implementa sobre Identity, por eso no hereda de <see cref="IRepositorio{T}"/>
/// (justificado en Complexity Tracking de la spec 001).
/// </summary>
public interface IRepositorioUsuarios
{
    /// <summary>Obtiene un usuario por id.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>El usuario o null.</returns>
    Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct);

    /// <summary>Obtiene un usuario por correo (sin distinguir mayúsculas ni espacios al borde).</summary>
    /// <param name="correo">Correo.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>El usuario o null.</returns>
    Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken ct);

    /// <summary>Indica si existe una cuenta con el correo (incluidas las desactivadas).</summary>
    /// <param name="correo">Correo.</param>
    /// <param name="excluirId">Usuario a excluir (en ediciones).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Verdadero si el correo ya está en uso.</returns>
    Task<bool> ExisteCorreoAsync(string correo, Guid? excluirId, CancellationToken ct);

    /// <summary>Lista usuarios con búsqueda sin tildes, filtros y paginación de 10 (spec 002).</summary>
    /// <param name="filtro">Filtro (el término ya viene normalizado o se normaliza en la consulta).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Página de usuarios ordenada por nombre y apellidos.</returns>
    Task<ResultadoPaginado<UsuarioListadoDto>> ListarAsync(FiltroUsuariosDto filtro, CancellationToken ct);

    /// <summary>Cuenta los administradores activos (usar dentro de una transacción).</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Cantidad de administradores activos.</returns>
    Task<int> ContarAdministradoresActivosAsync(CancellationToken ct);
}

/// <summary>Resultado de un intento de inicio de sesión.</summary>
public enum EstadoInicioSesion
{
    /// <summary>Credenciales correctas; sesión iniciada.</summary>
    Exitoso,

    /// <summary>Correo inexistente o contraseña incorrecta.</summary>
    CredencialesInvalidas,

    /// <summary>Cuenta bloqueada temporalmente por intentos fallidos.</summary>
    Bloqueado,

    /// <summary>Cuenta desactivada por un administrador.</summary>
    Desactivado,
}

/// <summary>Resultado del inicio de sesión con los datos de la sesión cuando es exitoso.</summary>
/// <param name="Estado">Estado del intento.</param>
/// <param name="Sesion">Datos de la sesión (solo si es exitoso).</param>
public sealed record ResultadoInicioSesion(EstadoInicioSesion Estado, SesionDto? Sesion = null);

/// <summary>
/// Operaciones de identidad (autenticación, contraseñas y sesiones) implementadas con ASP.NET Core Identity.
/// </summary>
public interface IServicioIdentidad
{
    /// <summary>Intenta iniciar sesión con cookie de sesión (sin "Recordarme").</summary>
    /// <param name="correo">Correo.</param>
    /// <param name="contrasena">Contraseña.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Resultado del intento.</returns>
    Task<ResultadoInicioSesion> IniciarSesionAsync(string correo, string contrasena, CancellationToken ct);

    /// <summary>Cierra la sesión actual.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Tarea asíncrona.</returns>
    Task CerrarSesionAsync(CancellationToken ct);

    /// <summary>Crea la cuenta de un usuario con su contraseña y rol.</summary>
    /// <param name="usuario">Usuario de dominio.</param>
    /// <param name="contrasena">Contraseña inicial.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Resultado; error si el correo ya existe o la contraseña no cumple la política.</returns>
    Task<Resultado> CrearUsuarioAsync(Usuario usuario, string contrasena, CancellationToken ct);

    /// <summary>Sincroniza datos, rol y estado del usuario de dominio con la cuenta persistida.</summary>
    /// <param name="usuario">Usuario de dominio.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Resultado de la actualización.</returns>
    Task<Resultado> ActualizarDatosAsync(Usuario usuario, CancellationToken ct);

    /// <summary>
    /// Cambia la contraseña verificando la actual; invalida las demás sesiones y conserva la actual.
    /// </summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="actual">Contraseña actual.</param>
    /// <param name="nueva">Nueva contraseña.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Resultado; error si la actual no es correcta.</returns>
    Task<Resultado> CambiarContrasenaAsync(Guid usuarioId, string actual, string nueva, CancellationToken ct);

    /// <summary>Inicia sesión directamente (tras el registro).</summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Tarea asíncrona.</returns>
    Task IniciarSesionDirectaAsync(Guid usuarioId, CancellationToken ct);

    /// <summary>
    /// Asigna una nueva contraseña sin conocer la anterior; quita el bloqueo y rota el security stamp
    /// (todas las sesiones del usuario caen en su siguiente acción).
    /// </summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="nueva">Nueva contraseña.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Resultado; error si la contraseña no cumple la política.</returns>
    Task<Resultado> RestablecerContrasenaAsync(Guid usuarioId, string nueva, CancellationToken ct);

    /// <summary>Rota el security stamp: todas las sesiones del usuario caen en su siguiente acción.</summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Tarea asíncrona.</returns>
    Task InvalidarSesionesAsync(Guid usuarioId, CancellationToken ct);

    /// <summary>Renueva la cookie de la sesión actual con los datos más recientes.</summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Tarea asíncrona.</returns>
    Task RefrescarSesionAsync(Guid usuarioId, CancellationToken ct);
}
