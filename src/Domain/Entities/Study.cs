using MediCore.Domain.Common;
using MediCore.Domain.Enums;

namespace MediCore.Domain.Entities;

/// <summary>
/// A performed clinical study attributed to a patient, carrying one or more result files
/// (images, reports, PDFs). It is independent of a single appointment so the patient keeps
/// a longitudinal study history across consultations.
/// </summary>
public class Study : AuditableEntity<Guid>
{
    public Study(Guid id) : base(id)
    {
    }

    public Study() : base(default)
    {
    }

    public Guid PatientId { get; set; }

    public Guid? ServiceId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? InsurerId { get; set; }
    public Guid? ProfessionalId { get; set; }
    public Guid? TechnicianId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset StudyDate { get; set; }
    public StudyStatus Status { get; set; } = StudyStatus.Pending;

    public ICollection<StudyFile> Files { get; set; } = new List<StudyFile>();
}
