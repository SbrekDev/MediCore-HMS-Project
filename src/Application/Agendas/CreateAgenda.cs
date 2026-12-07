using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;

namespace MediCore.Application.Agendas;

public static class CreateAgenda
{
    public sealed record Command(string Name, string? Description);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentUserService _currentUserService;

        public Handler(IApplicationDbContext context, ICurrentUserService currentUserService)
        {
            _context = context;
            _currentUserService = currentUserService;
        }

        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var validationError = Validate(command.Name, command.Description);
            if (validationError is not null)
            {
                return Result<Guid>.Failure(validationError);
            }

            var now = DateTimeOffset.UtcNow;
            var userId = _currentUserService.UserId ?? Guid.Empty;

            var agenda = new Agenda(Guid.NewGuid())
            {
                Name = command.Name,
                Description = command.Description,
                ProfessionalId = null,
                IsActive = true,
                MaxSobreturnosPerDay = 0,
                CreatedAt = now,
                CreatedBy = userId,
                ModifiedAt = now,
                ModifiedBy = userId
            };

            _context.Agendas.Add(agenda);
            await _context.SaveChangesAsync(cancellationToken);
            return Result<Guid>.Success(agenda.Id);
        }
    }

    internal static DomainError? Validate(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return DomainError.Validation("Agenda.NameRequired", "Name is required.");
        }

        if (name.Length > 120)
        {
            return DomainError.Validation("Agenda.NameTooLong", "Name cannot exceed 120 characters.");
        }

        if (description is { Length: > 500 })
        {
            return DomainError.Validation("Agenda.DescriptionTooLong", "Description cannot exceed 500 characters.");
        }

        return null;
    }
}
