using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class ListAgendas
{
    public sealed record AgendaListItem(
        Guid Id,
        string Name,
        string? Description,
        bool IsActive,
        int ServiceCount);

    public sealed record Response(IReadOnlyList<AgendaListItem> Agendas);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<Response>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var agendas = await _context.Agendas
                .AsNoTracking()
                .Where(a => a.ProfessionalId == null)
                .OrderBy(a => a.Name)
                .Select(a => new AgendaListItem(
                    a.Id,
                    a.Name,
                    a.Description,
                    a.IsActive,
                    a.Services.Count()))
                .ToListAsync(cancellationToken);

            return Result<Response>.Success(new Response(agendas));
        }
    }
}
