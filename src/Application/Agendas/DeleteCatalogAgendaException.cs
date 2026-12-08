using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class DeleteCatalogAgendaException
{
    public sealed record Command(Guid AgendaId, Guid ExceptionId);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var exception = await _context.AgendaExceptions
                .FirstOrDefaultAsync(e => e.Id == command.ExceptionId && e.AgendaId == command.AgendaId, cancellationToken);

            if (exception is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "AgendaException.NotFound",
                    $"Exception '{command.ExceptionId}' was not found for agenda '{command.AgendaId}'."));
            }

            _context.AgendaExceptions.Remove(exception);
            await _context.SaveChangesAsync(cancellationToken);

            return Result<Unit>.Success(Unit.Value);
        }
    }
}
