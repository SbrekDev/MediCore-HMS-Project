using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MediCore.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<Patient> Patients { get; }
    DbSet<Professional> Professionals { get; }
    DbSet<Technician> Technicians { get; }
    DbSet<ProfessionalSpecialty> ProfessionalSpecialties { get; }
    DbSet<Specialty> Specialties { get; }
    DbSet<CoverageEntry> CoverageEntries { get; }
    DbSet<Insurer> Insurers { get; }
    DbSet<Agenda> Agendas { get; }
    DbSet<AgendaProfessionalBlock> AgendaProfessionalBlocks { get; }
    DbSet<AgendaTechnicianBlock> AgendaTechnicianBlocks { get; }
    DbSet<AgendaException> AgendaExceptions { get; }
    DbSet<AgendaBookingRule> AgendaBookingRules { get; }
    DbSet<Service> Services { get; }
    DbSet<AgendaProfessional> AgendaProfessionals { get; }
    DbSet<AgendaTechnician> AgendaTechnicians { get; }
    DbSet<Appointment> Appointments { get; }
    DbSet<Study> Studies { get; }
    DbSet<StudyFile> StudyFiles { get; }

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task<(bool ProfessionalExists, bool PatientExists)> LockAnchorRowsAsync(
        Guid professionalId,
        Guid patientId,
        CancellationToken cancellationToken = default);

    Task<(bool TechnicianExists, bool PatientExists)> LockTechnicianAnchorRowsAsync(
        Guid technicianId,
        Guid patientId,
        CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
