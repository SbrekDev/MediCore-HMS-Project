using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

/// <summary>
/// Updates a catalog agenda's name/description/active flag. Distinct from the legacy
/// per-professional <see cref="UpdateAgenda"/> upsert.
/// </summary>
public static class UpdateCatalogAgenda
{
    public sealed record Command(Guid AgendaId, string Name, string? Description, bool IsActive);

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
            var validationError = CreateAgenda.Validate(command.Name, command.Description);
            if (validationError is not null)
            {
                return Result<Unit>.Failure(validationError);
            }

            var agenda = await _context.Agendas
                .FirstOrDefaultAsync(a => a.Id == command.AgendaId && a.ProfessionalId == null, cancellationToken);

            if (agenda is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Agenda.NotFound",
                    $"Agenda '{command.AgendaId}' was not found."));
            }

            agenda.Name = command.Name;
            agenda.Description = command.Description;
            agenda.IsActive = command.IsActive;
            agenda.ModifiedAt = DateTimeOffset.UtcNow;
            agenda.ModifiedBy = _currentUserService.UserId ?? Guid.Empty;

            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
    }
}
