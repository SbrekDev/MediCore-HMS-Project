using MediCore.Application.Abstractions;
using MediCore.Domain.Entities;
using MediCore.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Studies;

public static class ListStudies
{
    public sealed record StudyFileDto(
        Guid Id,
        string FileName,
        string ContentType,
        long SizeBytes,
        DateTimeOffset CreatedAt);

    public sealed record StudyDto(
        Guid Id,
        Guid PatientId,
        string Title,
        string? Description,
        DateTimeOffset StudyDate,
        StudyStatus Status,
        DateTimeOffset CreatedAt,
        Guid? ServiceId,
        string? ServiceName,
        Guid? InsurerId,
        string? InsurerName,
        Guid? ProfessionalId,
        string? ProfessionalName,
        Guid? TechnicianId,
        string? TechnicianName,
        IReadOnlyList<StudyFileDto> Files);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<StudyDto>> HandleAsync(
            Guid patientId,
            CancellationToken cancellationToken = default)
        {
            var studies = await _context.Studies
                .AsNoTracking()
                .Include(s => s.Files)
                .Where(s => s.PatientId == patientId)
                .OrderByDescending(s => s.StudyDate)
                .ThenByDescending(s => s.CreatedAt)
                .ToListAsync(cancellationToken);

            var serviceNames = await LoadServiceNamesAsync(
                _context.Services, studies, cancellationToken);
            var insurerNames = await LoadInsurerNamesAsync(
                _context.Insurers, studies, cancellationToken);
            var professionalNames = await LoadProfessionalNamesAsync(
                _context.Professionals, studies, cancellationToken);
            var technicianNames = await LoadTechnicianNamesAsync(
                _context.Technicians, studies, cancellationToken);

            return studies
                .Select(s => MapToDto(s, serviceNames, insurerNames, professionalNames, technicianNames))
                .ToList();
        }

        internal static StudyDto MapToDto(
            Study study,
            IReadOnlyDictionary<Guid, string> serviceNames,
            IReadOnlyDictionary<Guid, string> insurerNames,
            IReadOnlyDictionary<Guid, string> professionalNames,
            IReadOnlyDictionary<Guid, string> technicianNames) => new(
                study.Id,
                study.PatientId,
                study.Title,
                study.Description,
                study.StudyDate,
                study.Status,
                study.CreatedAt,
                study.ServiceId,
                study.ServiceId.HasValue ? serviceNames.GetValueOrDefault(study.ServiceId.Value) : null,
                study.InsurerId,
                study.InsurerId.HasValue ? insurerNames.GetValueOrDefault(study.InsurerId.Value) : null,
                study.ProfessionalId,
                study.ProfessionalId.HasValue ? professionalNames.GetValueOrDefault(study.ProfessionalId.Value) : null,
                study.TechnicianId,
                study.TechnicianId.HasValue ? technicianNames.GetValueOrDefault(study.TechnicianId.Value) : null,
                study.Files
                    .OrderBy(f => f.CreatedAt)
                    .Select(f => new StudyFileDto(f.Id, f.FileName, f.ContentType, f.SizeBytes, f.CreatedAt))
                    .ToList());

        internal static async Task<IReadOnlyDictionary<Guid, string>> LoadServiceNamesAsync(
            IQueryable<Service> services,
            IReadOnlyList<Study> studies,
            CancellationToken cancellationToken)
        {
            var ids = studies.Where(s => s.ServiceId.HasValue).Select(s => s.ServiceId!.Value).Distinct().ToList();
            if (ids.Count == 0) return new Dictionary<Guid, string>();
            return await services
                .Where(x => ids.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        }

        internal static async Task<IReadOnlyDictionary<Guid, string>> LoadInsurerNamesAsync(
            IQueryable<Insurer> insurers,
            IReadOnlyList<Study> studies,
            CancellationToken cancellationToken)
        {
            var ids = studies.Where(s => s.InsurerId.HasValue).Select(s => s.InsurerId!.Value).Distinct().ToList();
            if (ids.Count == 0) return new Dictionary<Guid, string>();
            return await insurers
                .Where(x => ids.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        }

        internal static async Task<IReadOnlyDictionary<Guid, string>> LoadProfessionalNamesAsync(
            IQueryable<Professional> professionals,
            IReadOnlyList<Study> studies,
            CancellationToken cancellationToken)
        {
            var ids = studies.Where(s => s.ProfessionalId.HasValue).Select(s => s.ProfessionalId!.Value).Distinct().ToList();
            if (ids.Count == 0) return new Dictionary<Guid, string>();
            return await professionals
                .Where(x => ids.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => $"{x.LastName}, {x.FirstName}", cancellationToken);
        }

        internal static async Task<IReadOnlyDictionary<Guid, string>> LoadTechnicianNamesAsync(
            IQueryable<Technician> technicians,
            IReadOnlyList<Study> studies,
            CancellationToken cancellationToken)
        {
            var ids = studies.Where(s => s.TechnicianId.HasValue).Select(s => s.TechnicianId!.Value).Distinct().ToList();
            if (ids.Count == 0) return new Dictionary<Guid, string>();
            return await technicians
                .Where(x => ids.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => $"{x.LastName}, {x.FirstName}", cancellationToken);
        }
    }
}
