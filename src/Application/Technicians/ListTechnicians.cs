using MediCore.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Technicians;

public static class ListTechnicians
{
    public sealed record TechnicianDto(
        Guid Id,
        string FirstName,
        string LastName,
        string? RegistrationNumber,
        bool IsActive);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<TechnicianDto>> HandleAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Technicians
                .AsNoTracking()
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .Select(t => new TechnicianDto(
                    t.Id,
                    t.FirstName,
                    t.LastName,
                    t.RegistrationNumber,
                    t.IsActive))
                .ToListAsync(cancellationToken);
        }
    }
}
