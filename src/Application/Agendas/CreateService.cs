using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class CreateService
{
    public sealed record Command(Guid AgendaId, string Name, string? ResourceName, int DefaultDurationMinutes);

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
            var validationError = Validate(command.Name, command.ResourceName, command.DefaultDurationMinutes);
            if (validationError is not null)
            {
                return Result<Guid>.Failure(validationError);
            }

            var agendaExists = await _context.Agendas
                .AnyAsync(a => a.Id == command.AgendaId && a.ProfessionalId == null, cancellationToken);

            if (!agendaExists)
            {
                return Result<Guid>.Failure(DomainError.NotFound(
                    "Agenda.NotFound",
                    $"Agenda '{command.AgendaId}' was not found."));
            }

            var now = DateTimeOffset.UtcNow;
            var userId = _currentUserService.UserId ?? Guid.Empty;

            var service = new Service(Guid.NewGuid())
            {
                AgendaId = command.AgendaId,
                Name = command.Name,
                ResourceName = command.ResourceName,
                DefaultDurationMinutes = command.DefaultDurationMinutes,
                IsActive = true,
                CreatedAt = now,
                CreatedBy = userId,
                ModifiedAt = now,
                ModifiedBy = userId
            };

            _context.Services.Add(service);
            await _context.SaveChangesAsync(cancellationToken);
            return Result<Guid>.Success(service.Id);
        }
    }

    internal static DomainError? Validate(string name, string? resourceName, int defaultDurationMinutes)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return DomainError.Validation("Service.NameRequired", "Name is required.");
        }

        if (name.Length > 120)
        {
            return DomainError.Validation("Service.NameTooLong", "Name cannot exceed 120 characters.");
        }

        if (resourceName is { Length: > 120 })
        {
            return DomainError.Validation("Service.ResourceNameTooLong", "Resource name cannot exceed 120 characters.");
        }

        if (defaultDurationMinutes is <= 0 or > 480)
        {
            return DomainError.Validation(
                "Service.DurationOutOfRange",
                "Default duration must be between 1 and 480 minutes.");
        }

        return null;
    }
}
