using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Studies;

public static class DeleteStudy
{
    public sealed record Command(Guid StudyId);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;
        private readonly IStudyFileStorage _storage;

        public Handler(IApplicationDbContext context, IStudyFileStorage storage)
        {
            _context = context;
            _storage = storage;
        }

        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var study = await _context.Studies
                .Include(s => s.Files)
                .FirstOrDefaultAsync(s => s.Id == command.StudyId, cancellationToken);
            if (study is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Study.NotFound",
                    $"Study '{command.StudyId}' was not found."));
            }

            var storagePaths = study.Files.Select(f => f.StoragePath).ToList();

            _context.Studies.Remove(study);
            await _context.SaveChangesAsync(cancellationToken);

            foreach (var path in storagePaths)
            {
                try
                {
                    await _storage.DeleteAsync(path, cancellationToken);
                }
                catch
                {
                    // Best-effort cleanup: the database is already consistent; an orphaned
                    // file on disk is harmless and can be reaped later.
                }
            }

            return Result<Unit>.Success(Unit.Value);
        }
    }
}
