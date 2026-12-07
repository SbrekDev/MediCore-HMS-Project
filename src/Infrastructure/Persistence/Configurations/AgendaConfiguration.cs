using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCore.Infrastructure.Persistence.Configurations;

public class AgendaConfiguration : IEntityTypeConfiguration<Agenda>
{
    public void Configure(EntityTypeBuilder<Agenda> builder)
    {
        builder.ToTable("Agendas");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(a => a.Description)
            .HasMaxLength(500);

        builder.Property(a => a.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(a => a.ProfessionalId)
            .IsRequired(false);

        builder.HasIndex(a => a.ProfessionalId)
            .IsUnique()
            .HasFilter("[ProfessionalId] IS NOT NULL");

        builder.Property(a => a.MaxSobreturnosPerDay)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(a => a.BookingNotes)
            .HasMaxLength(1000);

        builder.HasMany(a => a.Blocks)
            .WithOne()
            .HasForeignKey(b => b.AgendaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Rules)
            .WithOne()
            .HasForeignKey(r => r.AgendaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
