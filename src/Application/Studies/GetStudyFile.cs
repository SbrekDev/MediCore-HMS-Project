using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Studies;

public static class GetStudyFile
{
    public sealed record StudyFileContentDto(
        Guid FileId,
        string FileName,
        string ContentType,
        long SizeBytes,
        string StoragePath);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<StudyFileContentDto>> HandleAsync(
            Guid studyId,
            Guid fileId,
            CancellationToken cancellationToken = default)
        {
            var file = await _context.StudyFiles
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    f => f.Id == fileId && f.StudyId == studyId,
                    cancellationToken);

            if (file is null)
            {
                return Result<StudyFileContentDto>.Failure(DomainError.NotFound(
                    "StudyFile.NotFound",
                    $"Study file '{fileId}' was not found."));
            }

            return Result<StudyFileContentDto>.Success(new StudyFileContentDto(
                file.Id,
                file.FileName,
                file.ContentType,
                file.SizeBytes,
                file.StoragePath));
        }
    }
}
