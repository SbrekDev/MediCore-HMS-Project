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

            return studies.Select(MapToDto).ToList();
        }

        private static StudyDto MapToDto(Study study) => new(
            study.Id,
            study.PatientId,
            study.Title,
            study.Description,
            study.StudyDate,
            study.Status,
            study.CreatedAt,
            study.Files
                .OrderBy(f => f.CreatedAt)
                .Select(f => new StudyFileDto(f.Id, f.FileName, f.ContentType, f.SizeBytes, f.CreatedAt))
                .ToList());
    }
}
