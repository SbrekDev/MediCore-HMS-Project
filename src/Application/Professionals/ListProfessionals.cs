using MediCore.Application.Abstractions;
using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Professionals;

public static class ListProfessionals
{
    public sealed record ProvincialLicenseDto(Guid Id, string Number, string Province);

    public sealed record SpecialtyDto(Guid Id, string Name, string Code, bool IsPrimary);

    public sealed record ProfessionalDto(
        Guid Id,
        string FirstName,
        string LastName,
        string NationalLicenseMN,
        IReadOnlyList<ProvincialLicenseDto> ProvincialLicenses,
        IReadOnlyList<SpecialtyDto> Specialties);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<ProfessionalDto>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var professionals = await _context.Professionals
                .AsNoTracking()
                .Include(p => p.ProvincialLicenses)
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToListAsync(cancellationToken);

            var professionalIds = professionals.Select(p => p.Id).ToList();
            var specialtiesByProfessional = await LoadSpecialtiesByProfessionalAsync(
                _context,
                professionalIds,
                cancellationToken);

            return professionals
                .Select(p => MapToDto(p, specialtiesByProfessional.TryGetValue(p.Id, out var specs)
                    ? specs
                    : new List<SpecialtyDto>()))
                .ToList();
        }
    }

    public static ProfessionalDto MapToDto(
        Professional professional,
        IReadOnlyList<SpecialtyDto>? specialties = null)
    {
        return new ProfessionalDto(
            professional.Id,
            professional.FirstName,
            professional.LastName,
            professional.NationalLicenseMN,
            professional.ProvincialLicenses
                .Select(l => new ProvincialLicenseDto(l.Id, l.Number, l.Province))
                .ToList(),
            specialties ?? new List<SpecialtyDto>());
    }

    internal static async Task<Dictionary<Guid, List<SpecialtyDto>>> LoadSpecialtiesByProfessionalAsync(
        IApplicationDbContext context,
        IReadOnlyList<Guid> professionalIds,
        CancellationToken cancellationToken)
    {
        if (professionalIds.Count == 0)
        {
            return new Dictionary<Guid, List<SpecialtyDto>>();
        }

        var specialties = await context.ProfessionalSpecialties
            .Where(ps => professionalIds.Contains(ps.ProfessionalId))
            .Join(
                context.Specialties,
                ps => ps.SpecialtyId,
                s => s.Id,
                (ps, s) => new { ps.ProfessionalId, ps.IsPrimary, s.Id, s.Name, s.Code })
            .ToListAsync(cancellationToken);

        return specialties
            .GroupBy(x => x.ProfessionalId)
            .ToDictionary(
                g => g.Key,
                g => g
                    .Select(x => new SpecialtyDto(x.Id, x.Name, x.Code, x.IsPrimary))
                    .OrderByDescending(s => s.IsPrimary)
                    .ThenBy(s => s.Name)
                    .ToList());
    }
}
