using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Technicians;

public static class UpdateTechnician
{
    public sealed record Command(
        Guid TechnicianId,
        string FirstName,
        string LastName,
        string? RegistrationNumber,
        bool IsActive);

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
            var validationError = CreateTechnician.Handler.Validate(
                command.FirstName,
                command.LastName,
                command.RegistrationNumber);
            if (validationError is not null)
            {
                return Result<Unit>.Failure(validationError);
            }

            var technician = await _context.Technicians
                .FirstOrDefaultAsync(t => t.Id == command.TechnicianId, cancellationToken);
            if (technician is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Technician.NotFound",
                    $"Technician '{command.TechnicianId}' was not found."));
            }

            technician.FirstName = command.FirstName;
            technician.LastName = command.LastName;
            technician.RegistrationNumber = command.RegistrationNumber;
            technician.IsActive = command.IsActive;
            technician.ModifiedAt = DateTimeOffset.UtcNow;
            technician.ModifiedBy = _currentUserService.UserId ?? Guid.Empty;

            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
    }
}
