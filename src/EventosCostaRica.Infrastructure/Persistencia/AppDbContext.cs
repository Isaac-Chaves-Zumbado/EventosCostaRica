using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.Infrastructure.Identidad;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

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

    /// <summary>Compras.</summary>
    public DbSet<Compra> Compras => Set<Compra>();

    /// <summary>Boletos.</summary>
    public DbSet<Boleto> Boletos => Set<Boleto>();

    /// <summary>
    /// <c>Compra.Evento</c> es obligatoria aunque <see cref="Evento"/> tenga filtro de borrado lógico: solo se
    /// eliminan borradores, que nunca tienen compras, así que el aviso de EF no aplica.
    /// </summary>
    /// <param name="optionsBuilder">Opciones.</param>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        optionsBuilder.ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
