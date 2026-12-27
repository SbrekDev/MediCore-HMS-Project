using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Enums;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Appointments;

public static class ListAppointments
{
    public sealed record AppointmentListItem(
        Guid Id,
        Guid PatientId,
        string PatientName,
        Guid ProfessionalId,
        Guid SpecialtyId,
        Guid AgendaId,
        Guid? TechnicianId,
        Guid? ServiceId,
        string? ProfessionalName,
        string? TechnicianName,
        DateTimeOffset Start,
        int DurationMinutes,
        string Status,
        bool IsSobreturno,
        bool IsLateCancellation,
        string? InsurerName = null,
        string? Observations = null);

    public sealed record Response(IReadOnlyList<AppointmentListItem> Appointments);

    public sealed record Query(
        DateTimeOffset From,
        DateTimeOffset To,
        Guid? ProfessionalId,
        Guid? PatientId,
        AppointmentStatus? Status,
        Guid? AgendaId = null);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentUserService _currentUserService;

        public Handler(IApplicationDbContext context, ICurrentUserService currentUserService)
        {
            _context = context;
            _currentUserService = currentUserService;
        }

        public async Task<Result<Response>> HandleAsync(
            Query query,
            CancellationToken cancellationToken = default)
        {
            var effectiveProfessionalId = query.ProfessionalId;

            if (_currentUserService.Roles.Contains("Professional"))
            {
                var myProfessionalId = _currentUserService.ProfessionalId;
                if (myProfessionalId is null)
                {
                    return Result<Response>.Failure(DomainError.Forbidden(
                        "Appointment.NotOwner",
                        "This account is not linked to a professional."));
                }

                if (effectiveProfessionalId.HasValue && effectiveProfessionalId.Value != myProfessionalId.Value)
                {
                    return Result<Response>.Failure(DomainError.Forbidden(
                        "Appointment.NotOwner",
                        "You can only view your own appointments."));
                }

                effectiveProfessionalId = myProfessionalId;
            }

            var queryable = _context.Appointments
                .AsNoTracking()
                .Where(a => a.StartDateTime >= query.From && a.StartDateTime < query.To);

            if (effectiveProfessionalId.HasValue)
            {
                queryable = queryable.Where(a => a.ProfessionalId == effectiveProfessionalId.Value);
            }

            if (query.AgendaId.HasValue)
            {
                queryable = queryable.Where(a => a.AgendaId == query.AgendaId.Value);
            }

            if (query.PatientId.HasValue)
            {
                queryable = queryable.Where(a => a.PatientId == query.PatientId.Value);
            }

            if (query.Status.HasValue)
            {
                queryable = queryable.Where(a => a.Status == query.Status.Value);
            }

            var appointments = await queryable
                .Join(
                    _context.Patients,
                    a => a.PatientId,
                    p => p.Id,
                    (a, p) => new { a, p })
                .OrderBy(x => x.a.StartDateTime)
                .Select(x => new
                {
                    x.a.Id,
                    x.a.PatientId,
                    PatientName = x.p.FirstName + " " + x.p.LastName,
                    x.a.ProfessionalId,
                    x.a.TechnicianId,
                    x.a.SpecialtyId,
                    x.a.ServiceId,
                    x.a.AgendaId,
                    x.a.StartDateTime,
                    x.a.DurationMinutes,
                    Status = x.a.Status.ToString(),
                    x.a.IsSobreturno,
                    x.a.IsLateCancellation,
                    x.a.InsurerId,
                    x.a.Observations
                })
                .ToListAsync(cancellationToken);

            var professionalIds = appointments
                .Where(a => a.ProfessionalId.HasValue)
                .Select(a => a.ProfessionalId!.Value)
                .Distinct()
                .ToList();

            var technicianIds = appointments
                .Where(a => a.TechnicianId.HasValue)
                .Select(a => a.TechnicianId!.Value)
                .Distinct()
                .ToList();

            var professionalNames = professionalIds.Count == 0
                ? new Dictionary<Guid, string>()
                : await _context.Professionals
                    .Where(p => professionalIds.Contains(p.Id))
                    .Select(p => new { p.Id, Name = p.FirstName + " " + p.LastName })
                    .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

            var technicianNames = technicianIds.Count == 0
                ? new Dictionary<Guid, string>()
                : await _context.Technicians
                    .Where(t => technicianIds.Contains(t.Id))
                    .Select(t => new { t.Id, Name = t.FirstName + " " + t.LastName })
                    .ToDictionaryAsync(t => t.Id, t => t.Name, cancellationToken);

            var insurerIds = appointments
                .Where(a => a.InsurerId.HasValue)
                .Select(a => a.InsurerId!.Value)
                .Distinct()
                .ToList();

            var insurerNames = insurerIds.Count == 0
                ? new Dictionary<Guid, string>()
                : await _context.Insurers
                    .Where(i => insurerIds.Contains(i.Id))
                    .Select(i => new { i.Id, i.Name })
                    .ToDictionaryAsync(i => i.Id, i => i.Name, cancellationToken);

            var items = appointments
                .Select(a => new AppointmentListItem(
                    a.Id,
                    a.PatientId,
                    a.PatientName,
                    a.ProfessionalId.GetValueOrDefault(),
                    a.SpecialtyId.GetValueOrDefault(),
                    a.AgendaId,
                    a.TechnicianId,
                    a.ServiceId,
                    a.ProfessionalId.HasValue && professionalNames.TryGetValue(a.ProfessionalId.Value, out var professionalName)
                        ? professionalName
                        : null,
                    a.TechnicianId.HasValue && technicianNames.TryGetValue(a.TechnicianId.Value, out var technicianName)
                        ? technicianName
                        : null,
                    a.StartDateTime,
                    a.DurationMinutes,
                    a.Status,
                    a.IsSobreturno,
                    a.IsLateCancellation,
                    a.InsurerId.HasValue && insurerNames.TryGetValue(a.InsurerId.Value, out var insurerName)
                        ? insurerName
                        : null,
                    a.Observations))
                .ToList();

            return Result<Response>.Success(new Response(items));
        }
    }
}
