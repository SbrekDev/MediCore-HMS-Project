using MediCore.Domain.Common;

namespace MediCore.Domain.Entities;

/// <summary>
/// A study offered by an agenda, optionally tied to a physical resource such as
/// a scanner or an ultrasound room.
/// </summary>
public class Service : AuditableEntity<Guid>
{
    public Service(Guid id) : base(id)
    {
    }

    public Service() : base(default)
    {
    }

    public Guid AgendaId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ResourceName { get; set; }
    public int DefaultDurationMinutes { get; set; } = 30;
    public bool IsActive { get; set; } = true;
}
