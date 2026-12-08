using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

/// <summary>
/// Removes every membership a doctor holds in an agenda (general and service-scoped), so the
/// admin catalog screen can unassign staff in one step.
/// </summary>
public static class RemoveAgendaProfessional
{
    public sealed record Command(Guid AgendaId, Guid ProfessionalId);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var memberships = await _context.AgendaProfessionals
                .Where(m => m.AgendaId == command.AgendaId && m.ProfessionalId == command.ProfessionalId)
                .ToListAsync(cancellationToken);

            if (memberships.Count == 0)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Agenda.ProfessionalNotAssigned",
                    $"Professional '{command.ProfessionalId}' is not assigned to agenda '{command.AgendaId}'."));
            }

            _context.AgendaProfessionals.RemoveRange(memberships);
            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
    }
}
