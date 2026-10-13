using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Usuarios;
using EventosCostaRica.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.Infrastructure.Identidad;

/// <summary>Consultas de usuarios sobre las tablas de Identity.</summary>
internal sealed class RepositorioUsuarios : IRepositorioUsuarios
{
    private readonly AppDbContext _contexto;
    private readonly ILookupNormalizer _normalizador;

    /// <summary>Crea el repositorio.</summary>
    /// <param name="contexto">Contexto de datos.</param>
    /// <param name="normalizador">Normalizador de Identity (correos en mayúsculas invariantes).</param>
    public RepositorioUsuarios(AppDbContext contexto, ILookupNormalizer normalizador)
    {
        _contexto = contexto;
        _normalizador = normalizador;
    }

    /// <inheritdoc />
    public async Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct)
    {
        var fila = await ConsultaConRol().FirstOrDefaultAsync(f => f.Usuario.Id == id, ct);
        return fila is null ? null : AUsuario(fila);
    }

    /// <inheritdoc />
    public async Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken ct)
    {
        var normalizado = Normalizar(correo);
        var fila = await ConsultaConRol().FirstOrDefaultAsync(f => f.Usuario.NormalizedEmail == normalizado, ct);
        return fila is null ? null : AUsuario(fila);
    }

    /// <inheritdoc />
    public Task<bool> ExisteCorreoAsync(string correo, Guid? excluirId, CancellationToken ct)
    {
        var normalizado = Normalizar(correo);
        return _contexto.Users
            .AsNoTracking()
            .AnyAsync(u => u.NormalizedEmail == normalizado && (excluirId == null || u.Id != excluirId), ct);
    }

    /// <summary>Usuarios unidos con el nombre de su rol.</summary>
    /// <returns>Consulta sin seguimiento.</returns>
    internal IQueryable<UsuarioConRol> ConsultaConRol() =>
        from u in _contexto.Users.AsNoTracking()
        select new UsuarioConRol
        {
            Usuario = u,
            Rol = (from ur in _contexto.UserRoles
                   join r in _contexto.Roles on ur.RoleId equals r.Id
                   where ur.UserId == u.Id
                   select r.Name).FirstOrDefault(),
        };

    private string Normalizar(string correo) =>
        _normalizador.NormalizeEmail(Usuario.NormalizarCorreo(correo));

    private static Usuario AUsuario(UsuarioConRol fila) =>
        Usuario.Reconstituir(
            fila.Usuario.Id,
            fila.Usuario.Nombre,
            fila.Usuario.Apellidos,
            fila.Usuario.Email ?? string.Empty,
            fila.Rol == Roles.Administrador ? RolUsuario.Administrador : RolUsuario.Cliente,
            fila.Usuario.Activo,
            fila.Usuario.DebeCambiarContrasena,
            fila.Usuario.FechaRegistro);
}

/// <summary>Usuario de Identity con el nombre de su rol (tipo intermedio para consultas y <c>ProjectTo</c>).</summary>
internal sealed class UsuarioConRol
{
    /// <summary>Cuenta.</summary>
    public ApplicationUser Usuario { get; init; } = null!;

    /// <summary>Nombre del rol.</summary>
    public string? Rol { get; init; }
}
