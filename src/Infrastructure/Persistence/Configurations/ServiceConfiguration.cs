using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCore.Infrastructure.Persistence.Configurations;

public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("Services");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.AgendaId)
            .IsRequired();

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(s => s.ResourceName)
            .HasMaxLength(120);

        builder.Property(s => s.DefaultDurationMinutes)
            .IsRequired()
            .HasDefaultValue(30);

        builder.Property(s => s.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasIndex(s => new { s.AgendaId, s.Name })
            .IsUnique();

        builder.HasOne<Agenda>()
            .WithMany(a => a.Services)
            .HasForeignKey(s => s.AgendaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
