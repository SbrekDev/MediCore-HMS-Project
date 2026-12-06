using MediCore.Domain.Common;

namespace MediCore.Domain.Entities;

/// <summary>
/// A booking restriction configured on a professional's agenda. One entity holds a single
/// rule; the payload columns are nullable and each <see cref="AgendaBookingRuleType"/> uses
/// only the fields it needs:
/// <list type="bullet">
/// <item><see cref="AgendaBookingRuleType.InsurerDailyCap"/> — <see cref="InsurerId"/> + <see cref="MaxPerDay"/>.</item>
/// <item><see cref="AgendaBookingRuleType.FirstTimeDailyCap"/> — <see cref="MaxPerDay"/>.</item>
/// <item><see cref="AgendaBookingRuleType.FirstTimeTimeBlock"/> — <see cref="StartTime"/> + <see cref="EndTime"/>.</item>
/// <item><see cref="AgendaBookingRuleType.InsurerTimeBlock"/> — <see cref="InsurerId"/> + <see cref="StartTime"/> + <see cref="EndTime"/>.</item>
/// </list>
/// </summary>
public class AgendaBookingRule : AuditableEntity<Guid>
{
    public AgendaBookingRule(Guid id) : base(id)
    {
    }

    public AgendaBookingRule() : base(default)
    {
    }

    public Guid AgendaId { get; set; }

    public AgendaBookingRuleType RuleType { get; set; }

    public Guid? InsurerId { get; set; }

    public int? MaxPerDay { get; set; }

    public TimeOnly? StartTime { get; set; }

    public TimeOnly? EndTime { get; set; }
}

public enum AgendaBookingRuleType
{
    InsurerDailyCap = 1,
    FirstTimeDailyCap = 2,
    FirstTimeTimeBlock = 3,
    InsurerTimeBlock = 4
}
