using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;

namespace MediCore.Application.Technicians;

public static class CreateTechnician
{
    public sealed record Command(string FirstName, string LastName, string? RegistrationNumber);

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
            var validationError = Validate(command.FirstName, command.LastName, command.RegistrationNumber);
            if (validationError is not null)
            {
                return Result<Guid>.Failure(validationError);
            }

            var now = DateTimeOffset.UtcNow;
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var technician = new Technician(Guid.NewGuid())
            {
                FirstName = command.FirstName,
                LastName = command.LastName,
                RegistrationNumber = command.RegistrationNumber,
                IsActive = true,
                CreatedAt = now,
                CreatedBy = userId,
                ModifiedAt = now,
                ModifiedBy = userId
            };

            _context.Technicians.Add(technician);
            await _context.SaveChangesAsync(cancellationToken);
            return Result<Guid>.Success(technician.Id);
        }

        internal static DomainError? Validate(string firstName, string lastName, string? registrationNumber)
        {
            if (string.IsNullOrWhiteSpace(firstName))
            {
                return DomainError.Validation("Technician.FirstNameRequired", "First name is required.");
            }

            if (string.IsNullOrWhiteSpace(lastName))
            {
                return DomainError.Validation("Technician.LastNameRequired", "Last name is required.");
            }

            if (firstName.Length > 200 || lastName.Length > 200)
            {
                return DomainError.Validation("Technician.NameTooLong", "Names cannot exceed 200 characters.");
            }

            if (registrationNumber is { Length: > 50 })
            {
                return DomainError.Validation(
                    "Technician.RegistrationNumberTooLong",
                    "Registration number cannot exceed 50 characters.");
            }

            return null;
        }
    }
}
