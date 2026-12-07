using MediCore.Domain.Common;

namespace MediCore.Domain.Entities;

/// <summary>
/// Non-medical staff who perform studies. Technicians do not hold medical
/// licenses or specialties.
/// </summary>
public class Technician : AuditableEntity<Guid>
{
    public Technician(Guid id) : base(id)
    {
    }

    public Technician() : base(default)
    {
    }

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }
    public bool IsActive { get; set; } = true;
}
