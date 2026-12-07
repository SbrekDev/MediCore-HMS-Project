using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class DeleteService
{
    public sealed record Command(Guid AgendaId, Guid ServiceId);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.Id == command.ServiceId && s.AgendaId == command.AgendaId, cancellationToken);

            if (service is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Service.NotFound",
                    $"Service '{command.ServiceId}' was not found."));
            }

            var hasAppointments = await _context.Appointments
                .AnyAsync(a => a.ServiceId == command.ServiceId, cancellationToken);

            if (hasAppointments)
            {
                return Result<Unit>.Failure(DomainError.Conflict(
                    "Service.HasAppointments",
                    "The service cannot be deleted while it has appointments."));
            }

            _context.Services.Remove(service);
            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
    }
}
