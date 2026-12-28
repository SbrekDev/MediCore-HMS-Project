using MediCore.Domain.Entities;
using MediCore.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCore.Infrastructure.Persistence.Configurations;

public class StudyConfiguration : IEntityTypeConfiguration<Study>
{
    public void Configure(EntityTypeBuilder<Study> builder)
    {
        builder.ToTable("Studies");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.PatientId)
            .IsRequired();

        builder.Property(s => s.ServiceId)
            .IsRequired(false);

        builder.Property(s => s.AppointmentId)
            .IsRequired(false);

        builder.Property(s => s.InsurerId)
            .IsRequired(false);

        builder.Property(s => s.ProfessionalId)
            .IsRequired(false);

        builder.Property(s => s.TechnicianId)
            .IsRequired(false);

        builder.Property(s => s.Title)
            .IsRequired()
            .HasMaxLength(160);

        builder.Property(s => s.Description)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(s => s.StudyDate)
            .IsRequired();

        builder.Property(s => s.Status)
            .IsRequired()
            .HasDefaultValue(StudyStatus.Pending);

        builder.HasIndex(s => s.PatientId);

        builder.HasIndex(s => s.AppointmentId)
            .IsUnique()
            .HasFilter("[AppointmentId] IS NOT NULL");

        builder.HasOne<Patient>()
            .WithMany()
            .HasForeignKey(s => s.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Service>()
            .WithMany()
            .HasForeignKey(s => s.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Appointment>()
            .WithMany()
            .HasForeignKey(s => s.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Insurer>()
            .WithMany()
            .HasForeignKey(s => s.InsurerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Professional>()
            .WithMany()
            .HasForeignKey(s => s.ProfessionalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Technician>()
            .WithMany()
            .HasForeignKey(s => s.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
