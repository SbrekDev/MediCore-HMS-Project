using MediCore.Application.Abstractions;
using MediCore.Application.Professionals;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Agendas;

/// <summary>
/// The bookable performers of a named agenda: doctors (with their specialty pills, the study
/// services they are scoped to, and their own weekly blocks) and technicians (with the study
/// services they perform and their own weekly blocks).
/// </summary>
public static class ListAgendaPerformers
{
    public sealed record PerformerSpecialtyDto(Guid Id, string Name, string Code, bool IsPrimary);

    public sealed record BlockDto(string DayOfWeek, string Start, string End);

    public sealed record AgendaProfessionalPerformerDto(
        Guid Id,
        string FirstName,
        string LastName,
        string NationalLicenseMN,
        IReadOnlyList<PerformerSpecialtyDto> Specialties,
        IReadOnlyList<Guid> ServiceIds,
        IReadOnlyList<BlockDto> Blocks);

    public sealed record PerformerServiceDto(Guid Id, string Name);

    public sealed record AgendaTechnicianPerformerDto(
        Guid Id,
        string FirstName,
        string LastName,
        string? RegistrationNumber,
        IReadOnlyList<PerformerServiceDto> Services,
        IReadOnlyList<BlockDto> Blocks);

    public sealed record Response(
        IReadOnlyList<AgendaProfessionalPerformerDto> Professionals,
        IReadOnlyList<AgendaTechnicianPerformerDto> Technicians);

    public sealed record Query(Guid AgendaId);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Result<Response>> HandleAsync(
            Query query,
            CancellationToken cancellationToken = default)
        {
            var agendaExists = await _context.Agendas
                .AnyAsync(a => a.Id == query.AgendaId, cancellationToken);

            if (!agendaExists)
            {
                return Result<Response>.Failure(DomainError.NotFound(
                    "Agenda.NotFound",
                    $"Agenda '{query.AgendaId}' was not found."));
            }

            var professionalMemberships = await _context.AgendaProfessionals
                .Where(m => m.AgendaId == query.AgendaId)
                .ToListAsync(cancellationToken);

            var technicianMemberships = await _context.AgendaTechnicians
                .Where(m => m.AgendaId == query.AgendaId)
                .ToListAsync(cancellationToken);

            var professionalIds = professionalMemberships
                .Select(m => m.ProfessionalId)
                .Distinct()
                .ToList();

            var technicianIds = technicianMemberships
                .Select(m => m.TechnicianId)
                .Distinct()
                .ToList();

            var professionals = await _context.Professionals
                .AsNoTracking()
                .Where(p => professionalIds.Contains(p.Id))
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToListAsync(cancellationToken);

            var technicians = await _context.Technicians
                .AsNoTracking()
                .Where(t => technicianIds.Contains(t.Id))
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .ToListAsync(cancellationToken);

            var specialtiesByProfessional = await ListProfessionals.LoadSpecialtiesByProfessionalAsync(
                _context,
                professionalIds,
                cancellationToken);

            var servicesByTechnician = await LoadServicesByTechnicianAsync(
                technicianIds,
                cancellationToken);

            var serviceIdsByProfessional = professionalMemberships
                .Where(m => m.ServiceId.HasValue)
                .GroupBy(m => m.ProfessionalId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(m => m.ServiceId!.Value).Distinct().OrderBy(id => id).ToList());

            var professionalBlocksByMembership = await LoadProfessionalBlocksAsync(
                professionalMemberships.Select(m => m.Id).ToList(),
                cancellationToken);

            var technicianBlocksByMembership = await LoadTechnicianBlocksAsync(
                technicianMemberships.Select(m => m.Id).ToList(),
                cancellationToken);

            var professionalDtos = professionals
                .Select(p =>
                {
                    specialtiesByProfessional.TryGetValue(p.Id, out var specialties);
                    serviceIdsByProfessional.TryGetValue(p.Id, out var serviceIds);
                    var blocks = professionalMemberships
                        .Where(m => m.ProfessionalId == p.Id)
                        .SelectMany(m => professionalBlocksByMembership.TryGetValue(m.Id, out var bs)
                            ? bs
                            : Enumerable.Empty<BlockDto>())
                        .Distinct()
                        .ToList();
                    return new AgendaProfessionalPerformerDto(
                        p.Id,
                        p.FirstName,
                        p.LastName,
                        p.NationalLicenseMN,
                        specialties?
                            .Select(s => new PerformerSpecialtyDto(s.Id, s.Name, s.Code, s.IsPrimary))
                            .ToList()
                            ?? new List<PerformerSpecialtyDto>(),
                        serviceIds ?? new List<Guid>(),
                        blocks);
                })
                .ToList();

            var technicianDtos = technicians
                .Select(t =>
                {
                    var blocks = technicianMemberships
                        .Where(m => m.TechnicianId == t.Id)
                        .SelectMany(m => technicianBlocksByMembership.TryGetValue(m.Id, out var bs)
                            ? bs
                            : Enumerable.Empty<BlockDto>())
                        .Distinct()
                        .ToList();
                    return new AgendaTechnicianPerformerDto(
                        t.Id,
                        t.FirstName,
                        t.LastName,
                        t.RegistrationNumber,
                        servicesByTechnician.TryGetValue(t.Id, out var services)
                            ? services
                            : new List<PerformerServiceDto>(),
                        blocks);
                })
                .ToList();

            return Result<Response>.Success(new Response(professionalDtos, technicianDtos));
        }

        private async Task<Dictionary<Guid, List<BlockDto>>> LoadProfessionalBlocksAsync(
            IReadOnlyList<Guid> membershipIds,
            CancellationToken cancellationToken)
        {
            if (membershipIds.Count == 0)
            {
                return new Dictionary<Guid, List<BlockDto>>();
            }

            var blocks = await _context.AgendaProfessionalBlocks
                .Where(b => membershipIds.Contains(b.AgendaProfessionalId))
                .ToListAsync(cancellationToken);

            return blocks
                .GroupBy(b => b.AgendaProfessionalId)
                .ToDictionary(
                    g => g.Key,
                    g => g
                        .Select(b => new BlockDto(
                            b.DayOfWeek.ToString(),
                            b.Start.ToString("HH:mm"),
                            b.End.ToString("HH:mm")))
                        .OrderBy(b => b.Start)
                        .ToList());
        }

        private async Task<Dictionary<Guid, List<BlockDto>>> LoadTechnicianBlocksAsync(
            IReadOnlyList<Guid> membershipIds,
            CancellationToken cancellationToken)
        {
            if (membershipIds.Count == 0)
            {
                return new Dictionary<Guid, List<BlockDto>>();
            }

            var blocks = await _context.AgendaTechnicianBlocks
                .Where(b => membershipIds.Contains(b.AgendaTechnicianId))
                .ToListAsync(cancellationToken);

            return blocks
                .GroupBy(b => b.AgendaTechnicianId)
                .ToDictionary(
                    g => g.Key,
                    g => g
                        .Select(b => new BlockDto(
                            b.DayOfWeek.ToString(),
                            b.Start.ToString("HH:mm"),
                            b.End.ToString("HH:mm")))
                        .OrderBy(b => b.Start)
                        .ToList());
        }

        private async Task<Dictionary<Guid, List<PerformerServiceDto>>> LoadServicesByTechnicianAsync(
            IReadOnlyList<Guid> technicianIds,
            CancellationToken cancellationToken)
        {
            if (technicianIds.Count == 0)
            {
                return new Dictionary<Guid, List<PerformerServiceDto>>();
            }

            var services = await _context.AgendaTechnicians
                .Where(at => technicianIds.Contains(at.TechnicianId) && at.ServiceId != null)
                .Join(
                    _context.Services,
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
                        .Select(x => new PerformerServiceDto(x.Id, x.Name))
                        .OrderBy(s => s.Name)
                        .ToList());
        }
    }
}
