using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class UpdateAgenda
{
    public sealed record AvailabilityBlockRequest(DayOfWeek DayOfWeek, TimeOnly Start, TimeOnly End);

    public sealed record AgendaBookingRuleRequest(
        string RuleType,
        Guid? InsurerId,
        int? MaxPerDay,
        TimeOnly? StartTime,
        TimeOnly? EndTime);

    public sealed record Command(
        Guid ProfessionalId,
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

            var professional = await _context.Professionals
                .FirstOrDefaultAsync(p => p.Id == command.ProfessionalId, cancellationToken);

            if (professional is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Professional.NotFound",
                    $"Professional '{command.ProfessionalId}' was not found."));
            }

            if (command.BookingNotes is { Length: > 1000 })
            {
                return Result<Unit>.Failure(DomainError.Validation(
                    "Agenda.BookingNotesTooLong",
                    "Booking notes cannot exceed 1000 characters."));
            }

            var rules = command.Rules ?? [];
            var parsedRules = new List<(AgendaBookingRuleType RuleType, AgendaBookingRuleRequest Request)>(rules.Count);
            foreach (var rule in rules)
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

            var insurerIds = rules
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

                var unknownInsurerId = insurerIds.FirstOrDefault(id => !knownInsurerIds.Contains(id));
                if (unknownInsurerId != default)
                {
                    return Result<Unit>.Failure(DomainError.Validation(
                        "Agenda.RuleInsurerNotFound",
                        $"Insurer '{unknownInsurerId}' was not found."));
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
                .FirstOrDefaultAsync(a => a.ProfessionalId == command.ProfessionalId, cancellationToken);

            var now = DateTimeOffset.UtcNow;
            var userId = _currentUserService.UserId ?? Guid.Empty;

            if (agenda is null)
            {
                agenda = new Agenda(Guid.NewGuid())
                {
                    Name = "Consultas ambulatorias",
                    ProfessionalId = command.ProfessionalId,
                    MaxSobreturnosPerDay = command.MaxSobreturnosPerDay,
                    BookingNotes = command.BookingNotes,
                    CreatedAt = now,
                    CreatedBy = userId,
                    ModifiedAt = now,
                    ModifiedBy = userId
                };
                _context.Agendas.Add(agenda);
            }
            else
            {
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
            }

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

        private static DomainError? ValidateRule(
            AgendaBookingRuleType ruleType,
            AgendaBookingRuleRequest rule)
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
