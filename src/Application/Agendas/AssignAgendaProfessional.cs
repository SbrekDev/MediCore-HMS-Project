using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class AssignAgendaProfessional
{
    public sealed record Command(Guid AgendaId, Guid ProfessionalId, Guid? ServiceId);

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

            if (!await _context.Professionals.AnyAsync(p => p.Id == command.ProfessionalId, cancellationToken))
            {
                return Result<Guid>.Failure(DomainError.NotFound(
                    "Professional.NotFound",
                    $"Professional '{command.ProfessionalId}' was not found."));
            }

            if (command.ServiceId.HasValue && !await _context.Services.AnyAsync(
                    s => s.Id == command.ServiceId.Value && s.AgendaId == command.AgendaId,
                    cancellationToken))
            {
                return Result<Guid>.Failure(DomainError.NotFound(
                    "Agenda.ServiceNotFound",
                    $"Service '{command.ServiceId}' was not found in agenda '{command.AgendaId}'."));
            }

            var duplicate = await _context.AgendaProfessionals.AnyAsync(
                m => m.AgendaId == command.AgendaId &&
                     m.ProfessionalId == command.ProfessionalId &&
                     m.ServiceId == command.ServiceId,
                cancellationToken);
            if (duplicate)
            {
                return Result<Guid>.Failure(DomainError.Conflict(
                    "Agenda.ProfessionalAlreadyAssigned",
                    "The professional is already assigned to this agenda and service."));
            }

            var now = DateTimeOffset.UtcNow;
            var userId = _currentUserService.UserId ?? Guid.Empty;
            var membership = new AgendaProfessional(Guid.NewGuid())
            {
                AgendaId = command.AgendaId,
                ProfessionalId = command.ProfessionalId,
                ServiceId = command.ServiceId,
                CreatedAt = now,
                CreatedBy = userId,
                ModifiedAt = now,
                ModifiedBy = userId
            };

            _context.AgendaProfessionals.Add(membership);
            await _context.SaveChangesAsync(cancellationToken);
            return Result<Guid>.Success(membership.Id);
        }
    }
}
