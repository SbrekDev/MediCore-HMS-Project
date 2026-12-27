using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCore.Infrastructure.Persistence.Configurations;

public class AgendaProfessionalConfiguration : IEntityTypeConfiguration<AgendaProfessional>
{
    public void Configure(EntityTypeBuilder<AgendaProfessional> builder)
    {
        builder.ToTable("AgendaProfessionals");

        builder.HasKey(m => m.Id);

        builder.HasIndex(m => new { m.AgendaId, m.ProfessionalId, m.ServiceId })
            .IsUnique();

        builder.HasIndex(m => new { m.AgendaId, m.ProfessionalId })
            .IsUnique()
            .HasFilter("[ServiceId] IS NULL");

        builder.HasOne<Agenda>()
            .WithMany(a => a.ProfessionalMemberships)
            .HasForeignKey(m => m.AgendaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Professional>()
            .WithMany()
            .HasForeignKey(m => m.ProfessionalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Service>()
            .WithMany()
            .HasForeignKey(m => m.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(m => m.Blocks)
            .WithOne()
            .HasForeignKey(b => b.AgendaProfessionalId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
