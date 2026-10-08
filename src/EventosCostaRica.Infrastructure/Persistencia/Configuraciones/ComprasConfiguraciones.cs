using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Infrastructure.Identidad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventosCostaRica.Infrastructure.Persistencia.Configuraciones;

/// <summary>Tabla <c>Compras</c> (spec 005 data-model).</summary>
internal sealed class CompraConfiguracion : IEntityTypeConfiguration<Compra>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Compra> builder)
    {
        builder.ToTable("Compras");
        builder.Property(c => c.Codigo).HasMaxLength(Compra.LongitudCodigo).IsRequired();
        builder.HasIndex(c => c.Codigo).IsUnique();
        builder.HasIndex(c => new { c.CompradorId, c.TokenIdempotencia }).IsUnique();
        builder.HasIndex(c => c.CompradorId);
        builder.HasIndex(c => c.EventoId);
        builder.HasIndex(c => c.FechaCompra);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(c => c.CompradorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Evento)
            .WithMany()
            .HasForeignKey(c => c.EventoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.Boletos)
            .WithOne()
            .HasForeignKey(b => b.CompraId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(c => c.Boletos).HasField("_boletos").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>Tabla <c>Boletos</c> con la garantía de un boleto por asiento (constitución III).</summary>
internal sealed class BoletoConfiguracion : IEntityTypeConfiguration<Boleto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Boleto> builder)
    {
        builder.ToTable("Boletos", t =>
        {
            t.HasCheckConstraint("CK_Boletos_Fila", "\"Fila\" BETWEEN 1 AND 10");
            t.HasCheckConstraint("CK_Boletos_Numero", "\"Numero\" BETWEEN 1 AND 10");
        });
        builder.Ignore(b => b.Asiento);
        builder.HasIndex(b => new { b.EventoId, b.Fila, b.Numero }).IsUnique();
        builder.HasIndex(b => b.CompraId);
        builder.HasIndex(b => b.ZonaId);

        builder.HasOne<Domain.Eventos.Evento>()
            .WithMany()
            .HasForeignKey(b => b.EventoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Zona)
            .WithMany()
            .HasForeignKey(b => b.ZonaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
