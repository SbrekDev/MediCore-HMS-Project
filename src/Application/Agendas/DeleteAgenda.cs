using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class DeleteAgenda
{
    public sealed record Command(Guid AgendaId);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var agenda = await _context.Agendas
                .FirstOrDefaultAsync(a => a.Id == command.AgendaId && a.ProfessionalId == null, cancellationToken);

            if (agenda is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Agenda.NotFound",
                    $"Agenda '{command.AgendaId}' was not found."));
            }

            var hasAppointments = await _context.Appointments
                .AnyAsync(a => a.AgendaId == command.AgendaId, cancellationToken);

            if (hasAppointments)
            {
                return Result<Unit>.Failure(DomainError.Conflict(
                    "Agenda.HasAppointments",
                    "The agenda cannot be deleted while it has appointments."));
            }

            _context.Agendas.Remove(agenda);
            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
    }
}
