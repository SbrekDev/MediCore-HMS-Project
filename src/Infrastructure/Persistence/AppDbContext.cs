using MediCore.Application.Abstractions;
using MediCore.Domain.Entities;
using MediCore.Infrastructure.Identity;
using MediCore.Infrastructure.Persistence.Audit;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MediCore.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IApplicationDbContext
{
    private readonly AuditInterceptor? _auditInterceptor;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        AuditInterceptor? auditInterceptor = null)
        : base(options)
    {
        _auditInterceptor = auditInterceptor;
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Professional> Professionals => Set<Professional>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<ProfessionalSpecialty> ProfessionalSpecialties => Set<ProfessionalSpecialty>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<CoverageEntry> CoverageEntries => Set<CoverageEntry>();
    public DbSet<Insurer> Insurers => Set<Insurer>();
    public DbSet<Agenda> Agendas => Set<Agenda>();
    public DbSet<AgendaProfessionalBlock> AgendaProfessionalBlocks => Set<AgendaProfessionalBlock>();
    public DbSet<AgendaTechnicianBlock> AgendaTechnicianBlocks => Set<AgendaTechnicianBlock>();
    public DbSet<AgendaException> AgendaExceptions => Set<AgendaException>();
    public DbSet<AgendaBookingRule> AgendaBookingRules => Set<AgendaBookingRule>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<AgendaProfessional> AgendaProfessionals => Set<AgendaProfessional>();
    public DbSet<AgendaTechnician> AgendaTechnicians => Set<AgendaTechnician>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Study> Studies => Set<Study>();
    public DbSet<StudyFile> StudyFiles => Set<StudyFile>();

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        return Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task<(bool ProfessionalExists, bool PatientExists)> LockAnchorRowsAsync(
        Guid professionalId,
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var professionalExists = await Professionals
            .FromSqlRaw("SELECT * FROM Professionals WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", professionalId)
            .AsNoTracking()
            .AnyAsync(cancellationToken);

        var patientExists = await Patients
            .FromSqlRaw("SELECT * FROM Patients WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", patientId)
            .AsNoTracking()
            .AnyAsync(cancellationToken);

        return (professionalExists, patientExists);
    }

    public async Task<(bool TechnicianExists, bool PatientExists)> LockTechnicianAnchorRowsAsync(
        Guid technicianId,
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var technicianExists = await Technicians
            .FromSqlRaw("SELECT * FROM Technicians WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", technicianId)
            .AsNoTracking()
            .AnyAsync(cancellationToken);

        var patientExists = await Patients
            .FromSqlRaw("SELECT * FROM Patients WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", patientId)
            .AsNoTracking()
            .AnyAsync(cancellationToken);

        return (technicianExists, patientExists);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        if (_auditInterceptor is not null)
        {
            optionsBuilder.AddInterceptors(_auditInterceptor);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
