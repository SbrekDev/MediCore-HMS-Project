using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class GetCatalogAgenda
{
    public sealed record AvailabilityBlockDto(string DayOfWeek, string Start, string End);

    public sealed record AgendaExceptionDto(Guid Id, string Date, string? Start, string? End, string Reason);

    public sealed record AgendaDetailResponse(
        Guid Id,
        string Name,
        string? Description,
        bool IsActive,
        int MaxSobreturnosPerDay,
        string? BookingNotes,
        IReadOnlyList<AvailabilityBlockDto> Blocks,
        IReadOnlyList<AgendaExceptionDto> Exceptions);

    public sealed record Query(Guid AgendaId);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<AgendaDetailResponse>> HandleAsync(
            Query query,
            CancellationToken cancellationToken = default)
        {
            var agenda = await _context.Agendas
                .AsNoTracking()
                .Include(a => a.Blocks)
                .FirstOrDefaultAsync(a => a.Id == query.AgendaId, cancellationToken);

            if (agenda is null)
            {
                return Result<AgendaDetailResponse>.Failure(DomainError.NotFound(
                    "Agenda.NotFound",
                    $"Agenda '{query.AgendaId}' was not found."));
            }

            var exceptions = await _context.AgendaExceptions
                .AsNoTracking()
                .Where(e => e.AgendaId == agenda.Id)
                .OrderBy(e => e.Date)
                .ThenBy(e => e.Start)
                .Select(e => new AgendaExceptionDto(
                    e.Id,
                    e.Date.ToString("yyyy-MM-dd"),
                    e.Start.HasValue ? e.Start.Value.ToString("HH:mm") : null,
                    e.End.HasValue ? e.End.Value.ToString("HH:mm") : null,
                    e.Reason))
                .ToListAsync(cancellationToken);

            var blocks = agenda.Blocks
                .OrderBy(b => b.DayOfWeek)
                .ThenBy(b => b.Start)
                .Select(b => new AvailabilityBlockDto(
                    b.DayOfWeek.ToString(),
                    b.Start.ToString("HH:mm"),
                    b.End.ToString("HH:mm")))
                .ToList();

            return Result<AgendaDetailResponse>.Success(new AgendaDetailResponse(
                agenda.Id,
                agenda.Name,
                agenda.Description,
                agenda.IsActive,
                agenda.MaxSobreturnosPerDay,
                agenda.BookingNotes,
                blocks,
                exceptions));
        }
    }
}
