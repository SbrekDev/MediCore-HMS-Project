using MediCore.Domain.Common;

namespace MediCore.Domain.Entities;

/// <summary>
/// A technician's membership in an agenda, optionally scoped to one study service.
/// </summary>
public class AgendaTechnician : AuditableEntity<Guid>
{
    public AgendaTechnician(Guid id) : base(id)
    {
    }

    public AgendaTechnician() : base(default)
    {
    }

    public Guid AgendaId { get; set; }
    public Guid TechnicianId { get; set; }
    public Guid? ServiceId { get; set; }

    public ICollection<AgendaTechnicianBlock> Blocks { get; set; } = new List<AgendaTechnicianBlock>();
}
