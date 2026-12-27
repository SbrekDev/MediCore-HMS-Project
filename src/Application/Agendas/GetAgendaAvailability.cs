using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

/// <summary>
/// Availability windows for one performer (doctor or technician) inside a named agenda, from
/// that performer's own weekly blocks minus the agenda's per-date exceptions.
/// </summary>
public static class GetAgendaAvailability
{
    public sealed record AvailabilityWindow(TimeOnly Start, TimeOnly End);

    public sealed record AvailabilityResponse(
        Guid AgendaId,
        DateOnly Date,
        IReadOnlyList<AvailabilityWindow> Windows,
        int MaxSobreturnosPerDay,
        string? BookingNotes = null);

    public sealed record Query(Guid AgendaId, Guid? ProfessionalId, Guid? TechnicianId, DateOnly Date);

    private sealed record Block(DayOfWeek DayOfWeek, TimeOnly Start, TimeOnly End);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<AvailabilityResponse>> HandleAsync(
            Query query,
            CancellationToken cancellationToken = default)
        {
            if (query.Date == default)
            {
                return Result<AvailabilityResponse>.Failure(DomainError.Validation(
                    "Availability.DateRequired",
                    "A date must be provided."));
            }

            var agenda = await _context.Agendas
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == query.AgendaId, cancellationToken);

            if (agenda is null)
            {
                return Result<AvailabilityResponse>.Failure(DomainError.NotFound(
                    "Agenda.NotFound",
                    $"Agenda '{query.AgendaId}' was not found."));
            }

            var hasDoctor = query.ProfessionalId.HasValue;
            var hasTechnician = query.TechnicianId.HasValue;

            if (hasDoctor == hasTechnician)
            {
                return Result<AvailabilityResponse>.Failure(DomainError.Validation(
                    "Availability.PerformerRequired",
                    "Exactly one performer (a doctor or a technician) must be specified."));
            }

            var blocks = hasDoctor
                ? await LoadProfessionalBlocksAsync(query.AgendaId, query.ProfessionalId!.Value, cancellationToken)
                : await LoadTechnicianBlocksAsync(query.AgendaId, query.TechnicianId!.Value, cancellationToken);

            var exceptions = await _context.AgendaExceptions
                .Where(e => e.AgendaId == agenda.Id && e.Date == query.Date)
                .ToListAsync(cancellationToken);

            var windows = ComputeAvailableWindows(
                blocks.Where(b => b.DayOfWeek == query.Date.DayOfWeek),
                exceptions);

            return Result<AvailabilityResponse>.Success(new AvailabilityResponse(
                agenda.Id,
                query.Date,
                windows,
                agenda.MaxSobreturnosPerDay,
                agenda.BookingNotes));
        }

        private async Task<List<Block>> LoadProfessionalBlocksAsync(
            Guid agendaId,
            Guid professionalId,
            CancellationToken cancellationToken)
        {
            return await _context.AgendaProfessionals
                .Where(m => m.AgendaId == agendaId && m.ProfessionalId == professionalId)
                .SelectMany(m => m.Blocks)
                .Select(b => new Block(b.DayOfWeek, b.Start, b.End))
                .ToListAsync(cancellationToken);
        }

        private async Task<List<Block>> LoadTechnicianBlocksAsync(
            Guid agendaId,
            Guid technicianId,
            CancellationToken cancellationToken)
        {
            return await _context.AgendaTechnicians
                .Where(m => m.AgendaId == agendaId && m.TechnicianId == technicianId)
                .SelectMany(m => m.Blocks)
                .Select(b => new Block(b.DayOfWeek, b.Start, b.End))
                .ToListAsync(cancellationToken);
        }

        private static IReadOnlyList<AvailabilityWindow> ComputeAvailableWindows(
            IEnumerable<Block> blocks,
            IReadOnlyList<AgendaException> exceptions)
        {
            if (exceptions.Any(e => e.IsFullDay))
            {
                return Array.Empty<AvailabilityWindow>();
            }

            var exceptionIntervals = exceptions
                .Where(e => !e.IsFullDay)
                .Select(e => (Start: e.Start!.Value, End: e.End!.Value))
                .ToList();

            var availableWindows = new List<AvailabilityWindow>();

            foreach (var block in blocks.OrderBy(b => b.Start))
            {
                var current = block.Start;
                var blockEnd = block.End;

                foreach (var interval in exceptionIntervals
                    .Where(i => i.End > current && i.Start < blockEnd)
                    .OrderBy(i => i.Start))
                {
                    if (interval.Start > current)
                    {
                        availableWindows.Add(new AvailabilityWindow(current, Earlier(interval.Start, blockEnd)));
                        current = interval.End;

                        if (current >= blockEnd)
                        {
                            break;
                        }
                    }
                    else
                    {
                        current = Later(current, interval.End);

                        if (current >= blockEnd)
                        {
                            break;
                        }
                    }
                }

                if (current < blockEnd)
                {
                    availableWindows.Add(new AvailabilityWindow(current, blockEnd));
                }
            }

            return availableWindows;
        }

        private static TimeOnly Earlier(TimeOnly a, TimeOnly b) => a < b ? a : b;
        private static TimeOnly Later(TimeOnly a, TimeOnly b) => a > b ? a : b;
    }
}
