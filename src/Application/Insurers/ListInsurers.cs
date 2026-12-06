using MediCore.Application.Abstractions;
using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Insurers;

public static class ListInsurers
{
    public sealed record InsurerDto(Guid Id, string Name, string Type);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<InsurerDto>> HandleAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Insurers
                .AsNoTracking()
                .OrderBy(i => i.Name)
                .Select(i => new InsurerDto(i.Id, i.Name, i.Type.ToString()))
                .ToListAsync(cancellationToken);
        }
    }
}
