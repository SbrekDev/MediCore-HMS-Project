namespace MediCore.Domain.Entities;

/// <summary>
/// A weekly availability window owned by a doctor's membership in an agenda, so each doctor
/// can have their own working hours inside the same agenda.
/// </summary>
public class AgendaProfessionalBlock
{
    public Guid Id { get; set; }
    public Guid AgendaProfessionalId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }

    public bool Contains(TimeOnly time) => time >= Start && time < End;
}
