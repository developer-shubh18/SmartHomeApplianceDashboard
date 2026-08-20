namespace SmartHome.Application.DTOs;

public record AutomationRuleDto(
    int Id,
    int TenantId,
    string Name,
    int ApplianceId,
    int ThresholdWatts,
    string ActionType,
    bool IsEnabled,
    DateTime CreatedAt
);

public record CreateAutomationRuleDto(
    string Name,
    int ApplianceId,
    int ThresholdWatts,
    string ActionType
);
