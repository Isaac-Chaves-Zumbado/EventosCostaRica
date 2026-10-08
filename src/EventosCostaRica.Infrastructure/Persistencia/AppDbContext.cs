using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.Infrastructure.Identidad;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventosCostaRica.Infrastructure.Persistencia;

/// <summary>
/// Contexto de EF Core del sistema (SQLite, Code-First) que incluye las tablas de Identity.
/// </summary>
public sealed class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    /// <summary>Crea el contexto.</summary>
    /// <param name="options">Opciones de EF Core.</param>
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    /// <summary>Categorías de eventos.</summary>
    public DbSet<Categoria> Categorias => Set<Categoria>();

    /// <summary>Eventos.</summary>
    public DbSet<Evento> Eventos => Set<Evento>();

    /// <summary>Zonas de precio.</summary>
    public DbSet<Zona> Zonas => Set<Zona>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
