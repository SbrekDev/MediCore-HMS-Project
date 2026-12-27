using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCore.Infrastructure.Persistence.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments", table =>
            table.HasCheckConstraint(
                "CK_Appointments_ExactlyOnePerformer",
                "([ProfessionalId] IS NOT NULL AND [TechnicianId] IS NULL) OR ([ProfessionalId] IS NULL AND [TechnicianId] IS NOT NULL)"));

        builder.HasKey(a => a.Id);

        builder.Property(a => a.PatientId)
            .IsRequired();

        builder.Property(a => a.AgendaId)
            .IsRequired();

        builder.Property(a => a.ServiceId)
            .IsRequired(false);

        builder.Property(a => a.ProfessionalId)
            .IsRequired(false);

        builder.Property(a => a.TechnicianId)
            .IsRequired(false);

        builder.Property(a => a.SpecialtyId)
            .IsRequired(false);

        builder.Property(a => a.StartDateTime)
            .IsRequired();

        builder.Property(a => a.DurationMinutes)
            .IsRequired();

        builder.Property(a => a.Status)
            .IsRequired();

        builder.Property(a => a.IsSobreturno)
            .IsRequired();

        builder.Property(a => a.IsLateCancellation)
            .IsRequired();

        builder.Property(a => a.InsurerId)
            .IsRequired(false);

        builder.Property(a => a.Observations)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.HasIndex(a => new { a.AgendaId, a.StartDateTime });

        builder.HasIndex(a => new { a.ProfessionalId, a.StartDateTime });

        builder.HasIndex(a => new { a.TechnicianId, a.StartDateTime });

        builder.HasIndex(a => new { a.PatientId, a.StartDateTime });

        // Referential integrity that until now only the application enforced: an appointment
        // must point at rows that exist, and neither the patient, the agenda, nor the performer
        // can be deleted while an appointment still uses it.
        builder.HasOne<Patient>()
            .WithMany()
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Agenda>()
            .WithMany()
            .HasForeignKey(a => a.AgendaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Service>()
            .WithMany()
            .HasForeignKey(a => a.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Professional>()
            .WithMany()
            .HasForeignKey(a => a.ProfessionalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Technician>()
            .WithMany()
            .HasForeignKey(a => a.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Specialty>()
            .WithMany()
            .HasForeignKey(a => a.SpecialtyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.RowVersion)
            .IsRowVersion();
    }
}
