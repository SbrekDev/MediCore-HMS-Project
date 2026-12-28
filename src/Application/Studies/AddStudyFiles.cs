using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Studies;

public static class AddStudyFiles
{
    public sealed record Command(
        Guid StudyId,
        IReadOnlyList<CreateStudy.FileInput> Files);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;
        private readonly IStudyFileStorage _storage;
        private readonly ICurrentUserService _currentUserService;

        public Handler(
            IApplicationDbContext context,
            IStudyFileStorage storage,
            ICurrentUserService currentUserService)
        {
            _context = context;
            _storage = storage;
            _currentUserService = currentUserService;
        }

        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            if (command.Files is null || command.Files.Count == 0)
            {
                return Result<Unit>.Failure(DomainError.Validation(
                    "Study.FilesRequired",
                    "At least one file is required."));
            }

            foreach (var file in command.Files)
            {
                var fileError = CreateStudy.Handler.ValidateFile(file);
                if (fileError is not null)
                {
                    return Result<Unit>.Failure(fileError);
                }
            }

            var study = await _context.Studies
                .FirstOrDefaultAsync(s => s.Id == command.StudyId, cancellationToken);
            if (study is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Study.NotFound",
                    $"Study '{command.StudyId}' was not found."));
            }

            var now = DateTimeOffset.UtcNow;
            var userId = _currentUserService.UserId ?? Guid.Empty;

            foreach (var file in command.Files)
            {
                var fileId = Guid.NewGuid();
                var storagePath = StudyFileRules.StoragePathFor(study.Id, fileId, file.ContentType);

                await _storage.SaveAsync(storagePath, file.Content, cancellationToken);

                _context.StudyFiles.Add(new StudyFile(fileId)
                {
                    StudyId = study.Id,
                    FileName = file.FileName.Trim(),
                    ContentType = file.ContentType,
                    SizeBytes = file.Length,
                    StoragePath = storagePath,
                    CreatedAt = now,
                    CreatedBy = userId,
                    ModifiedAt = now,
                    ModifiedBy = userId
                });
            }

            study.ModifiedAt = now;
            study.ModifiedBy = userId;
            await _context.SaveChangesAsync(cancellationToken);

            return Result<Unit>.Success(Unit.Value);
        }
    }
}
