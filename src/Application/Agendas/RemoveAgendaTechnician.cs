using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

/// <summary>
/// Removes every membership a technician holds in an agenda, so the admin catalog screen can
/// unassign staff in one step.
/// </summary>
public static class RemoveAgendaTechnician
{
    public sealed record Command(Guid AgendaId, Guid TechnicianId);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var memberships = await _context.AgendaTechnicians
                .Where(m => m.AgendaId == command.AgendaId && m.TechnicianId == command.TechnicianId)
                .ToListAsync(cancellationToken);

            if (memberships.Count == 0)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Agenda.TechnicianNotAssigned",
                    $"Technician '{command.TechnicianId}' is not assigned to agenda '{command.AgendaId}'."));
            }

            _context.AgendaTechnicians.RemoveRange(memberships);
            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
    }
}
