using EventosCostaRica.Domain.Eventos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventosCostaRica.Infrastructure.Persistencia.Configuraciones;

/// <summary>Configuración de <see cref="Categoria"/>.</summary>
internal sealed class CategoriaConfiguracion : IEntityTypeConfiguration<Categoria>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        builder.ToTable("Categorias");
        builder.Property(c => c.Nombre).HasMaxLength(Categoria.LongitudMaxima).IsRequired();
        builder.Property(c => c.NombreNormalizado).HasMaxLength(Categoria.LongitudMaxima).IsRequired();
        builder.HasIndex(c => c.NombreNormalizado).IsUnique();
    }
}

/// <summary>Configuración de <see cref="Zona"/>.</summary>
internal sealed class ZonaConfiguracion : IEntityTypeConfiguration<Zona>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Zona> builder)
    {
        builder.ToTable("Zonas");
        builder.Property(z => z.Nombre).HasMaxLength(50).IsRequired();
        builder.HasIndex(z => z.EventoId);
    }
}

/// <summary>
/// Configuración de <see cref="Evento"/>: borrado lógico con filtro global, nombre único por fecha
/// con índice filtrado y categoría con borrado restringido (spec 003).
/// </summary>
internal sealed class EventoConfiguracion : IEntityTypeConfiguration<Evento>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Evento> builder)
    {
        builder.ToTable("Eventos");
        builder.Property(e => e.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(e => e.NombreNormalizado).HasMaxLength(150).IsRequired();
        builder.Property(e => e.Descripcion).HasMaxLength(2000).IsRequired();
        builder.Property(e => e.Lugar).HasMaxLength(200).IsRequired();
        builder.Property(e => e.BusquedaNormalizada).HasMaxLength(400).IsRequired();
        builder.Property(e => e.RutaBanner).HasMaxLength(300);
        builder.Property(e => e.LugarOriginal).HasMaxLength(200);
        builder.Property(e => e.EstadoAdministrado).HasConversion<string>().HasMaxLength(20);

        builder.HasQueryFilter(e => !e.Eliminado);

        builder.HasIndex(e => new { e.NombreNormalizado, e.FechaDia })
            .IsUnique()
            .HasFilter("\"EstadoAdministrado\" <> 'Cancelado' AND \"Eliminado\" = 0");
        builder.HasIndex(e => new { e.EstadoAdministrado, e.Eliminado, e.FechaInicio });

        builder.HasOne(e => e.Categoria)
            .WithMany()
            .HasForeignKey(e => e.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(e => e.Zonas)
            .WithOne()
            .HasForeignKey(z => z.EventoId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Zonas).HasField("_zonas").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
