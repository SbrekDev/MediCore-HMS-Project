using MediCore.Domain.Common;

namespace MediCore.Domain.Entities;

/// <summary>
/// A doctor's membership in an agenda, optionally scoped to one study service.
/// </summary>
public class AgendaProfessional : AuditableEntity<Guid>
{
    public AgendaProfessional(Guid id) : base(id)
    {
    }

    public AgendaProfessional() : base(default)
    {
    }

    public Guid AgendaId { get; set; }
    public Guid ProfessionalId { get; set; }
    public Guid? ServiceId { get; set; }

    public ICollection<AgendaProfessionalBlock> Blocks { get; set; } = new List<AgendaProfessionalBlock>();
}
