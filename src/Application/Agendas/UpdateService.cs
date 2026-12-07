using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class UpdateService
{
    public sealed record Command(Guid AgendaId, Guid ServiceId, string Name, string? ResourceName, int DefaultDurationMinutes, bool IsActive);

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
            var validationError = CreateService.Validate(command.Name, command.ResourceName, command.DefaultDurationMinutes);
            if (validationError is not null)
            {
                return Result<Unit>.Failure(validationError);
            }

            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.Id == command.ServiceId && s.AgendaId == command.AgendaId, cancellationToken);

            if (service is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Service.NotFound",
                    $"Service '{command.ServiceId}' was not found."));
            }

            service.Name = command.Name;
            service.ResourceName = command.ResourceName;
            service.DefaultDurationMinutes = command.DefaultDurationMinutes;
            service.IsActive = command.IsActive;
            service.ModifiedAt = DateTimeOffset.UtcNow;
            service.ModifiedBy = _currentUserService.UserId ?? Guid.Empty;

            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
    }
}
