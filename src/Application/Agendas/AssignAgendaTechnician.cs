using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class AssignAgendaTechnician
{
    public sealed record Command(Guid AgendaId, Guid TechnicianId, Guid? ServiceId);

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
            if (!await _context.Agendas.AnyAsync(a => a.Id == command.AgendaId, cancellationToken))
            {
                return Result<Guid>.Failure(DomainError.NotFound(
                    "Agenda.NotFound",
                    $"Agenda '{command.AgendaId}' was not found."));
            }

            if (!await _context.Technicians.AnyAsync(t => t.Id == command.TechnicianId, cancellationToken))
            {
                return Result<Guid>.Failure(DomainError.NotFound(
                    "Technician.NotFound",
                    $"Technician '{command.TechnicianId}' was not found."));
            }

            if (command.ServiceId.HasValue && !await _context.Services.AnyAsync(
                    s => s.Id == command.ServiceId.Value && s.AgendaId == command.AgendaId,
                    cancellationToken))
            {
                return Result<Guid>.Failure(DomainError.NotFound(
                    "Agenda.ServiceNotFound",
                    $"Service '{command.ServiceId}' was not found in agenda '{command.AgendaId}'."));
            }

            var duplicate = await _context.AgendaTechnicians.AnyAsync(
                m => m.AgendaId == command.AgendaId &&
                     m.TechnicianId == command.TechnicianId &&
                     m.ServiceId == command.ServiceId,
                cancellationToken);
            if (duplicate)
            {
                return Result<Guid>.Failure(DomainError.Conflict(
                    "Agenda.TechnicianAlreadyAssigned",
                    "The technician is already assigned to this agenda and service."));
            }

            var now = DateTimeOffset.UtcNow;
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var membership = new AgendaTechnician(Guid.NewGuid())
            {
                AgendaId = command.AgendaId,
                TechnicianId = command.TechnicianId,
                ServiceId = command.ServiceId,
                CreatedAt = now,
                CreatedBy = userId,
                ModifiedAt = now,
                ModifiedBy = userId
            };

            _context.AgendaTechnicians.Add(membership);
            await _context.SaveChangesAsync(cancellationToken);
            return Result<Guid>.Success(membership.Id);
        }
    }
}
