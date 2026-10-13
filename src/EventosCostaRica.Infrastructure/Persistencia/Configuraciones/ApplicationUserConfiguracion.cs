using EventosCostaRica.Infrastructure.Identidad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventosCostaRica.Infrastructure.Persistencia.Configuraciones;

/// <summary>Configuración de las columnas extra de <see cref="ApplicationUser"/>.</summary>
internal sealed class ApplicationUserConfiguracion : IEntityTypeConfiguration<ApplicationUser>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Apellidos).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(150);
        builder.Property(u => u.Activo).HasDefaultValue(true);
        builder.Property(u => u.DebeCambiarContrasena).HasDefaultValue(false);
        builder.Property(u => u.BusquedaNormalizada).HasMaxLength(400).IsRequired().HasDefaultValue(string.Empty);
        builder.HasIndex(u => u.NormalizedEmail).IsUnique();
    }
}
