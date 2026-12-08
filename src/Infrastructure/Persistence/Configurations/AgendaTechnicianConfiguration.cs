using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCore.Infrastructure.Persistence.Configurations;

public class AgendaTechnicianConfiguration : IEntityTypeConfiguration<AgendaTechnician>
{
    public void Configure(EntityTypeBuilder<AgendaTechnician> builder)
    {
        builder.ToTable("AgendaTechnicians");

        builder.HasKey(m => m.Id);

        builder.HasIndex(m => new { m.AgendaId, m.TechnicianId, m.ServiceId })
            .IsUnique();

        builder.HasIndex(m => new { m.AgendaId, m.TechnicianId })
            .IsUnique()
            .HasFilter("[ServiceId] IS NULL");

        builder.HasOne<Agenda>()
            .WithMany(a => a.TechnicianMemberships)
            .HasForeignKey(m => m.AgendaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Technician>()
            .WithMany()
            .HasForeignKey(m => m.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Service>()
            .WithMany()
            .HasForeignKey(m => m.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(m => m.Blocks)
            .WithOne()
            .HasForeignKey(b => b.AgendaTechnicianId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
