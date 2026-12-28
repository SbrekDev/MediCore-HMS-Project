using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Enums;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Studies;

public static class UpdateStudy
{
    public sealed record Command(
        Guid StudyId,
        string Title,
        string? Description,
        DateTimeOffset StudyDate,
        StudyStatus Status);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentUserService _currentUserService;

        public Handler(IApplicationDbContext context, ICurrentUserService currentUserService)
        {
            _context = context;
            _currentUserService = currentUserService;
        }

        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var validationError = Validate(command);
            if (validationError is not null)
            {
                return Result<Unit>.Failure(validationError);
            }

            var study = await _context.Studies
                .FirstOrDefaultAsync(s => s.Id == command.StudyId, cancellationToken);
            if (study is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Study.NotFound",
                    $"Study '{command.StudyId}' was not found."));
            }

            study.Title = command.Title.Trim();
            study.Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim();
            study.StudyDate = command.StudyDate;
            study.Status = command.Status;
            study.ModifiedAt = DateTimeOffset.UtcNow;
            study.ModifiedBy = _currentUserService.UserId ?? Guid.Empty;

            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }

        internal static DomainError? Validate(Command command)
        {
            if (string.IsNullOrWhiteSpace(command.Title))
            {
                return DomainError.Validation("Study.TitleRequired", "A study title is required.");
            }

            if (command.StudyDate == default)
            {
                return DomainError.Validation("Study.StudyDateRequired", "A study date is required.");
            }

            return null;
        }
    }
}
