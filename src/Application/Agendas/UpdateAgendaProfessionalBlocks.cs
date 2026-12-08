using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

/// <summary>
/// Replaces a doctor's weekly availability blocks inside an agenda, so each doctor can have
/// their own working hours.
/// </summary>
public static class UpdateAgendaProfessionalBlocks
{
    public sealed record BlockRequest(DayOfWeek DayOfWeek, TimeOnly Start, TimeOnly End);

    public sealed record Command(Guid AgendaId, Guid ProfessionalId, IReadOnlyList<BlockRequest> Blocks);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var membership = await _context.AgendaProfessionals
                .FirstOrDefaultAsync(m => m.AgendaId == command.AgendaId && m.ProfessionalId == command.ProfessionalId, cancellationToken);

            if (membership is null)
            {
                return Result<Unit>.Failure(DomainError.NotFound(
                    "Agenda.ProfessionalNotAssigned",
                    $"Professional '{command.ProfessionalId}' is not assigned to agenda '{command.AgendaId}'."));
            }

            var validationError = ValidateBlocks(command.Blocks);
            if (validationError is not null)
            {
                return Result<Unit>.Failure(validationError);
            }

            var existing = await _context.AgendaProfessionalBlocks
                .Where(b => b.AgendaProfessionalId == membership.Id)
                .ToListAsync(cancellationToken);
            _context.AgendaProfessionalBlocks.RemoveRange(existing);

            foreach (var block in command.Blocks)
            {
                _context.AgendaProfessionalBlocks.Add(new AgendaProfessionalBlock
                {
                    Id = Guid.NewGuid(),
                    AgendaProfessionalId = membership.Id,
                    DayOfWeek = block.DayOfWeek,
                    Start = block.Start,
                    End = block.End
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }

        private static DomainError? ValidateBlocks(IReadOnlyList<BlockRequest> blocks)
        {
            foreach (var block in blocks)
            {
                if (block.Start >= block.End)
                {
                    return DomainError.Validation(
                        "Agenda.BlockStartMustBeBeforeEnd",
                        "Availability block start time must be before end time.");
                }
            }

            var overlaps = blocks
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
                return DomainError.Validation(
                    "Agenda.OverlappingBlocks",
                    "Availability blocks cannot overlap on the same day of week.");
            }

            return null;
        }
    }
}
