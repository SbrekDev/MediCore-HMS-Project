using MediCore.Domain.Common;

namespace MediCore.Domain.Entities;

public class Agenda : AuditableEntity<Guid>
{
    public Agenda(Guid id) : base(id)
    {
    }

    public Agenda() : base(default)
    {
    }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Legacy owner used by the original per-professional agenda endpoints.
    /// Catalog agendas are independent and leave this null.
    /// </summary>
    public Guid? ProfessionalId { get; set; }
    public int MaxSobreturnosPerDay { get; set; } = 0;

    /// <summary>
    /// Free-text instructions from the professional ("observaciones") that reception staff
    /// must know when booking, e.g. "Solo 3 pacientes de Swiss Medical por día".
    /// </summary>
    public string? BookingNotes { get; set; }

    public ICollection<AvailabilityBlock> Blocks { get; set; } = new List<AvailabilityBlock>();

    public ICollection<AgendaBookingRule> Rules { get; set; } = new List<AgendaBookingRule>();

    public ICollection<Service> Services { get; set; } = new List<Service>();

    public ICollection<AgendaProfessional> ProfessionalMemberships { get; set; } = new List<AgendaProfessional>();

    public ICollection<AgendaTechnician> TechnicianMemberships { get; set; } = new List<AgendaTechnician>();

    public bool CanAddSobreturno(int currentSobreturnosCount)
    {
        return currentSobreturnosCount < MaxSobreturnosPerDay;
    }
}
