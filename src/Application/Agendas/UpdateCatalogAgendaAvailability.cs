using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

/// <summary>
/// Edits a named catalog agenda's own availability: weekly blocks, the daily sobreturno cap,
/// booking notes and booking rules. Catalog agendas are created by <see cref="CreateAgenda"/> and
/// never carry a <see cref="Agenda.ProfessionalId"/>, so this handler keys on the agenda id and
/// does not create a new agenda.
/// </summary>
public static class UpdateCatalogAgendaAvailability
{
    public sealed record AvailabilityBlockRequest(DayOfWeek DayOfWeek, TimeOnly Start, TimeOnly End);

    public sealed record AgendaBookingRuleRequest(
        string RuleType,
        Guid? InsurerId,
        int? MaxPerDay,
        TimeOnly? StartTime,
        TimeOnly? EndTime);

    public sealed record Command(
        Guid AgendaId,
        int MaxSobreturnosPerDay,
        IReadOnlyList<AvailabilityBlockRequest> Blocks,
        string? BookingNotes = null,
        IReadOnlyList<AgendaBookingRuleRequest>? Rules = null);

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
            if (command.MaxSobreturnosPerDay < 0)
            {
                return Result<Unit>.Failure(DomainError.Validation(
                    "Agenda.MaxSobreturnosPerDayNegative",
                    "Daily sobreturno cap cannot be negative."));
            }

            if (command.BookingNotes is { Length: > 1000 })
            {
                return Result<Unit>.Failure(DomainError.Validation(
                    "Agenda.BookingNotesTooLong",
                    "Booking notes cannot exceed 1000 characters."));
            }

            var parsedRules = new List<(AgendaBookingRuleType RuleType, AgendaBookingRuleRequest Request)>();
            foreach (var rule in command.Rules ?? [])
            {
                if (!Enum.TryParse<AgendaBookingRuleType>(rule.RuleType, true, out var ruleType))
                {
                    return Result<Unit>.Failure(DomainError.Validation(
                        "Agenda.RuleTypeInvalid",
                        $"Unknown booking rule type '{rule.RuleType}'."));
                }

                var ruleError = ValidateRule(ruleType, rule);
                if (ruleError is not null)
                {
                    return Result<Unit>.Failure(ruleError);
                }

                parsedRules.Add((ruleType, rule));
            }

            var insurerIds = (command.Rules ?? [])
                .Where(r => r.InsurerId.HasValue)
                .Select(r => r.InsurerId!.Value)
                .Distinct()
                .ToList();

            if (insurerIds.Count > 0)
            {
                var knownInsurerIds = await _context.Insurers
                    .Where(i => insurerIds.Contains(i.Id))
                    .Select(i => i.Id)
                    .ToListAsync(cancellationToken);

                if (insurerIds.Any(id => !knownInsurerIds.Contains(id)))
                {
                    return Result<Unit>.Failure(DomainError.Validation(
                        "Agenda.RuleInsurerNotFound",
                        "One of the booking rule insurers was not found."));
                }
            }

            foreach (var block in command.Blocks)
            {
                if (block.Start >= block.End)
                {
                    return Result<Unit>.Failure(DomainError.Validation(
                        "Agenda.BlockStartMustBeBeforeEnd",
                        "Availability block start time must be before end time."));
                }
            }

            var overlaps = command.Blocks
                .GroupBy(b => b.DayOfWeek)
                .SelectMany(g =>
                {
                    var ordered = g.OrderBy(b => b.Start).ToList();
                    return ordered
                        .SelectMany((current, i) => ordered.Skip(i + 1)
                            .Where(next => current.Start < next.End && next.Start < current.End));
                })
                .Any();

            if (overlaps)
            {
                return Result<Unit>.Failure(DomainError.Validation(
                    "Agenda.OverlappingBlocks",
                    "Availability blocks cannot overlap on the same day of week."));
            }

            var agenda = await _context.Agendas
                .FirstOrDefaultAsync(a => a.Id == command.AgendaId && a.ProfessionalId == null, cancellationToken);

            if (agenda is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Agenda.NotFound",
                    $"Catalog agenda '{command.AgendaId}' was not found."));
            }

            var now = DateTimeOffset.UtcNow;
            var userId = _currentUserService.UserId ?? Guid.Empty;

            agenda.MaxSobreturnosPerDay = command.MaxSobreturnosPerDay;
            agenda.BookingNotes = command.BookingNotes;
            agenda.ModifiedAt = now;
            agenda.ModifiedBy = userId;

            var existingBlocks = await _context.AvailabilityBlocks
                .Where(b => b.AgendaId == agenda.Id)
                .ToListAsync(cancellationToken);
            _context.AvailabilityBlocks.RemoveRange(existingBlocks);

            var existingRules = await _context.AgendaBookingRules
                .Where(r => r.AgendaId == agenda.Id)
                .ToListAsync(cancellationToken);
            _context.AgendaBookingRules.RemoveRange(existingRules);

            foreach (var block in command.Blocks)
            {
                _context.AvailabilityBlocks.Add(new AvailabilityBlock
                {
                    Id = Guid.NewGuid(),
                    AgendaId = agenda.Id,
                    DayOfWeek = block.DayOfWeek,
                    Start = block.Start,
                    End = block.End
                });
            }

            foreach (var (ruleType, rule) in parsedRules)
            {
                _context.AgendaBookingRules.Add(new AgendaBookingRule(Guid.NewGuid())
                {
                    AgendaId = agenda.Id,
                    RuleType = ruleType,
                    InsurerId = rule.InsurerId,
                    MaxPerDay = rule.MaxPerDay,
                    StartTime = rule.StartTime,
                    EndTime = rule.EndTime,
                    CreatedAt = now,
                    CreatedBy = userId,
                    ModifiedAt = now,
                    ModifiedBy = userId
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }

        private static DomainError? ValidateRule(AgendaBookingRuleType ruleType, AgendaBookingRuleRequest rule)
        {
            switch (ruleType)
            {
                case AgendaBookingRuleType.InsurerDailyCap:
                    if (rule.InsurerId is null)
                    {
                        return DomainError.Validation(
                            "Agenda.RuleInsurerRequired",
                            "An insurer daily cap rule requires an insurer.");
                    }

                    if (rule.MaxPerDay is null or < 1)
                    {
                        return DomainError.Validation(
                            "Agenda.RuleMaxPerDayRequired",
                            "A daily cap rule requires a maximum greater than zero.");
                    }

                    return null;

                case AgendaBookingRuleType.FirstTimeDailyCap:
                    if (rule.MaxPerDay is null or < 1)
                    {
                        return DomainError.Validation(
                            "Agenda.RuleMaxPerDayRequired",
                            "A daily cap rule requires a maximum greater than zero.");
                    }

                    return null;

                case AgendaBookingRuleType.FirstTimeTimeBlock:
                    if (rule.StartTime is null || rule.EndTime is null || rule.StartTime >= rule.EndTime)
                    {
                        return DomainError.Validation(
                            "Agenda.RuleWindowInvalid",
                            "A time block rule requires a start before its end.");
                    }

                    return null;

                case AgendaBookingRuleType.InsurerTimeBlock:
                    if (rule.InsurerId is null)
                    {
                        return DomainError.Validation(
                            "Agenda.RuleInsurerRequired",
                            "An insurer time block rule requires an insurer.");
                    }

                    if (rule.StartTime is null || rule.EndTime is null || rule.StartTime >= rule.EndTime)
                    {
                        return DomainError.Validation(
                            "Agenda.RuleWindowInvalid",
                            "A time block rule requires a start before its end.");
                    }

                    return null;

                default:
                    return DomainError.Validation(
                        "Agenda.RuleTypeInvalid",
                        $"Unknown booking rule type '{ruleType}'.");
            }
        }
    }
}
