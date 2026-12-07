using MediCore.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Technicians;

public static class ListTechnicians
{
    public sealed record ServiceDto(Guid Id, string Name);

    public sealed record TechnicianDto(
        Guid Id,
        string FirstName,
        string LastName,
        string? RegistrationNumber,
        bool IsActive,
        IReadOnlyList<ServiceDto> Services);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<TechnicianDto>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var technicians = await _context.Technicians
                .AsNoTracking()
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .Select(t => new
                {
                    t.Id,
                    t.FirstName,
                    t.LastName,
                    t.RegistrationNumber,
                    t.IsActive
                })
                .ToListAsync(cancellationToken);

            var technicianIds = technicians.Select(t => t.Id).ToList();
            var servicesByTechnician = await LoadServicesByTechnicianAsync(_context, technicianIds, cancellationToken);

            return technicians
                .Select(t => new TechnicianDto(
                    t.Id,
                    t.FirstName,
                    t.LastName,
                    t.RegistrationNumber,
                    t.IsActive,
                    servicesByTechnician.TryGetValue(t.Id, out var services)
                        ? services
                        : new List<ServiceDto>()))
                .ToList();
        }
    }

    private static async Task<Dictionary<Guid, List<ServiceDto>>> LoadServicesByTechnicianAsync(
        IApplicationDbContext context,
        IReadOnlyList<Guid> technicianIds,
        CancellationToken cancellationToken)
    {
        if (technicianIds.Count == 0)
        {
            return new Dictionary<Guid, List<ServiceDto>>();
        }

        var services = await context.AgendaTechnicians
            .Where(at => technicianIds.Contains(at.TechnicianId) && at.ServiceId != null)
            .Join(
                context.Services,
                at => at.ServiceId,
                s => s.Id,
                (at, s) => new { at.TechnicianId, s.Id, s.Name })
            .Distinct()
            .ToListAsync(cancellationToken);

        return services
            .GroupBy(x => x.TechnicianId)
            .ToDictionary(
                g => g.Key,
                g => g
                    .Select(x => new ServiceDto(x.Id, x.Name))
                    .OrderBy(s => s.Name)
                    .ToList());
    }
}
