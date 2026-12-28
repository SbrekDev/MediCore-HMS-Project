using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Studies;

public static class GetStudy
{
    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<ListStudies.StudyDto>> HandleAsync(
            Guid studyId,
            CancellationToken cancellationToken = default)
        {
            var study = await _context.Studies
                .AsNoTracking()
                .Include(s => s.Files)
                .FirstOrDefaultAsync(s => s.Id == studyId, cancellationToken);

            if (study is null)
            {
                return Result<ListStudies.StudyDto>.Failure(DomainError.NotFound(
                    "Study.NotFound",
                    $"Study '{studyId}' was not found."));
            }

            Study[] studies = [study];
            var serviceNames = await ListStudies.Handler.LoadServiceNamesAsync(_context.Services, studies, cancellationToken);
            var insurerNames = await ListStudies.Handler.LoadInsurerNamesAsync(_context.Insurers, studies, cancellationToken);
            var professionalNames = await ListStudies.Handler.LoadProfessionalNamesAsync(_context.Professionals, studies, cancellationToken);
            var technicianNames = await ListStudies.Handler.LoadTechnicianNamesAsync(_context.Technicians, studies, cancellationToken);

            return Result<ListStudies.StudyDto>.Success(ListStudies.Handler.MapToDto(
                study,
                serviceNames,
                insurerNames,
                professionalNames,
                technicianNames));
        }
    }
}
