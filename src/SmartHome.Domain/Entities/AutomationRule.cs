using SmartHome.Domain.Enums;

namespace SmartHome.Domain.Entities;

public class AutomationRule
{
    public int Id { get; set; }
    public int TenantId { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public int ApplianceId { get; set; }
    public int ThresholdWatts { get; set; }
    public RuleActionType ActionType { get; set; } = RuleActionType.TurnOff;
    public bool IsEnabled { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public AutomationRule() { }

    public AutomationRule(string name, int applianceId, int thresholdWatts, RuleActionType actionType, int tenantId = 1, bool isEnabled = true)
    {
        Name = name;
        ApplianceId = applianceId;
        ThresholdWatts = thresholdWatts;
        ActionType = actionType;
        TenantId = tenantId > 0 ? tenantId : 1;
        IsEnabled = isEnabled;
        CreatedAt = DateTime.UtcNow;
    }
}
