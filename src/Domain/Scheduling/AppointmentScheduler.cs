using MediCore.Domain.Common;
using MediCore.Domain.Errors;

namespace MediCore.Domain.Scheduling;

public sealed record SchedulingRequest(
    Guid PatientId,
    Guid? ProfessionalId,
    Guid? TechnicianId,
    Guid? SpecialtyId,
    Guid? ServiceId,
    DateTimeOffset Start,
    int DurationMinutes,
    bool IsSobreturno,
    bool BookedByReceptionStaff);

public sealed record ExistingAppointment(
    Guid? ProfessionalId,
    Guid? TechnicianId,
    Guid? ServiceId,
    Guid PatientId,
    DateTimeOffset Start,
    DateTimeOffset End,
    bool IsSobreturno);

public sealed record ScheduleContext(
    IReadOnlyList<ExistingAppointment> ExistingAppointments,
    IReadOnlyList<Guid> ProfessionalSpecialtyIds,
    DateTimeOffset Now,
    int DailyNormalCapacity,
    int MaxSobreturnosPerDay);

public sealed record ScheduledSlot(DateTimeOffset Start, DateTimeOffset End, bool IsSobreturno);

public static class AppointmentScheduler
{
    public static Result<ScheduledSlot> Schedule(SchedulingRequest request, ScheduleContext context)
    {
        var end = request.Start.AddMinutes(request.DurationMinutes);

        if (request.Start < context.Now.AddHours(2) || request.Start > context.Now.AddDays(90))
        {
            return Result<ScheduledSlot>.Failure(DomainError.Validation(
                "Appointment.OutsideBookingWindow",
                "The requested start time is outside the booking window (minimum 2 hours from now, maximum 90 days ahead)."));
        }

        var isDoctor = request.ProfessionalId.HasValue;
        var isTechnician = request.TechnicianId.HasValue;

        if (isDoctor == isTechnician)
        {
            return Result<ScheduledSlot>.Failure(DomainError.Validation(
                "Appointment.InvalidPerformer",
                "Exactly one performer (a doctor or a technician) must be specified."));
        }

        if (isDoctor && !request.SpecialtyId.HasValue)
        {
            return Result<ScheduledSlot>.Failure(DomainError.Validation(
                "Appointment.SpecialtyRequiredForDoctor",
                "A doctor performer requires a specialty."));
        }

        if (isTechnician && request.SpecialtyId.HasValue)
        {
            return Result<ScheduledSlot>.Failure(DomainError.Validation(
                "Appointment.SpecialtyNotAllowedForTechnician",
                "A technician performer cannot carry a specialty."));
        }

        if (isDoctor && !context.ProfessionalSpecialtyIds.Contains(request.SpecialtyId!.Value))
        {
            return Result<ScheduledSlot>.Failure(DomainError.Validation(
                "Appointment.SpecialtyNotHeld",
                "The professional does not hold the requested specialty."));
        }

        if (request.IsSobreturno)
        {
            return ScheduleSobreturno(request, context, end);
        }

        var overlapsPerformer = isDoctor
            ? context.ExistingAppointments.Any(appointment =>
                appointment.ProfessionalId == request.ProfessionalId &&
                Overlaps(appointment, request.Start, end))
            : context.ExistingAppointments.Any(appointment =>
                appointment.TechnicianId == request.TechnicianId &&
                Overlaps(appointment, request.Start, end));

        if (overlapsPerformer)
        {
            return Result<ScheduledSlot>.Failure(DomainError.Conflict(
                isDoctor ? "Appointment.ProfessionalOverlap" : "Appointment.TechnicianOverlap",
                isDoctor
                    ? "The professional already has an appointment overlapping the requested time range."
                    : "The technician already has an appointment overlapping the requested time range."));
        }

        if (request.ServiceId.HasValue)
        {
            var overlapsService = context.ExistingAppointments.Any(appointment =>
                appointment.ServiceId == request.ServiceId &&
                Overlaps(appointment, request.Start, end));

            if (overlapsService)
            {
                return Result<ScheduledSlot>.Failure(DomainError.Conflict(
                    "Appointment.ServiceOverlap",
                    "The study resource is already booked for the requested time range."));
            }
        }

        var overlapsPatient = context.ExistingAppointments.Any(appointment =>
            appointment.PatientId == request.PatientId &&
            Overlaps(appointment, request.Start, end));

        if (overlapsPatient)
        {
            return Result<ScheduledSlot>.Failure(DomainError.Conflict(
                "Appointment.PatientOverlap",
                "The patient already has an appointment overlapping the requested time range."));
        }

        return Result<ScheduledSlot>.Success(new ScheduledSlot(request.Start, end, IsSobreturno: false));
    }

    private static Result<ScheduledSlot> ScheduleSobreturno(SchedulingRequest request, ScheduleContext context, DateTimeOffset end)
    {
        if (!request.BookedByReceptionStaff)
        {
            return Result<ScheduledSlot>.Failure(DomainError.Forbidden(
                "Appointment.SobreturnoNotAuthorized",
                "Only reception staff (Receptionist or Admin) can book sobreturno appointments."));
        }

        var isDoctor = request.ProfessionalId.HasValue;

        bool SamePerformer(ExistingAppointment appointment) => isDoctor
            ? appointment.ProfessionalId == request.ProfessionalId
            : appointment.TechnicianId == request.TechnicianId;

        var sobreturnosThatDay = context.ExistingAppointments.Count(appointment =>
            appointment.IsSobreturno &&
            SamePerformer(appointment) &&
            appointment.Start.Date == request.Start.Date);

        if (sobreturnosThatDay >= context.MaxSobreturnosPerDay)
        {
            return Result<ScheduledSlot>.Failure(DomainError.Conflict(
                "Appointment.SobreturnoCapExceeded",
                "The daily sobreturno cap for this agenda is already reached."));
        }

        var normalAppointmentsThatDay = context.ExistingAppointments.Count(appointment =>
            !appointment.IsSobreturno &&
            SamePerformer(appointment) &&
            appointment.Start.Date == request.Start.Date);

        if (normalAppointmentsThatDay < context.DailyNormalCapacity)
        {
            return Result<ScheduledSlot>.Failure(DomainError.Validation(
                "Appointment.SobreturnoWithinNormalCapacity",
                "A sobreturno can only be booked beyond the normal block capacity."));
        }

        return Result<ScheduledSlot>.Success(new ScheduledSlot(request.Start, end, IsSobreturno: true));
    }

    private static bool Overlaps(ExistingAppointment appointment, DateTimeOffset start, DateTimeOffset end) =>
        start < appointment.End && appointment.Start < end;
}
