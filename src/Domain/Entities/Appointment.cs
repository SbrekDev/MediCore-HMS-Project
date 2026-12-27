using MediCore.Domain.Common;
using MediCore.Domain.Enums;

namespace MediCore.Domain.Entities;

public class Appointment : AuditableEntity<Guid>
{
    public Appointment(Guid id) : base(id)
    {
    }

    public Appointment() : base(default)
    {
    }

    public Guid PatientId { get; set; }

    /// <summary>
    /// The agenda this appointment belongs to. Required now that booking is agenda-scoped.
    /// </summary>
    public Guid AgendaId { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? ProfessionalId { get; set; }
    public Guid? TechnicianId { get; set; }
    public Guid? SpecialtyId { get; set; }
    public DateTimeOffset StartDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Confirmed;
    public bool IsSobreturno { get; set; }
    public bool IsLateCancellation { get; set; }

    /// <summary>The insurer this appointment was booked under, or null for Particular.</summary>
    public Guid? InsurerId { get; set; }

    /// <summary>
    /// A short note the receptionist recorded when booking, for the performer to review
    /// (e.g. something the patient mentioned on the phone). Optional, up to 100 characters.
    /// </summary>
    public string? Observations { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    /// <summary>
    /// The performer is exactly one of a doctor (ProfessionalId) or a technician
    /// (TechnicianId), never both and never neither.
    /// </summary>
    public bool HasExactlyOnePerformer =>
        (ProfessionalId.HasValue && !TechnicianId.HasValue) ||
        (!ProfessionalId.HasValue && TechnicianId.HasValue);

    /// <summary>
    /// A doctor performer always carries a specialty (a consultation or a study the doctor
    /// performs); a technician performer never carries one.
    /// </summary>
    public bool IsSpecialtyValidForPerformer =>
        ProfessionalId.HasValue ? SpecialtyId.HasValue : !SpecialtyId.HasValue;
}
