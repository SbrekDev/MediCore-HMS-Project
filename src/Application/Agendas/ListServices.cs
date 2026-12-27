using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

public static class ListServices
{
    public sealed record ServiceListItem(
        Guid Id,
        string Name,
        string? ResourceName,
        int DefaultDurationMinutes,
        bool IsActive);

    public sealed record Response(IReadOnlyList<ServiceListItem> Services);

    public sealed record Query(Guid AgendaId);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken = default)
        {
            var services = await _context.Services
                .AsNoTracking()
                .Where(s => s.AgendaId == query.AgendaId)
                .OrderBy(s => s.Name)
                .Select(s => new ServiceListItem(
                    s.Id,
                    s.Name,
                    s.ResourceName,
                    s.DefaultDurationMinutes,
                    s.IsActive))
                .ToListAsync(cancellationToken);

            return Result<Response>.Success(new Response(services));
        }
    }
}
