using SmartHome.Application.DTOs;

namespace SmartHome.Application.Interfaces;

public interface IAutomationService
{
    Task<IReadOnlyList<AutomationRuleDto>> GetRulesAsync(CancellationToken cancellationToken = default);
    Task<AutomationRuleDto> CreateRuleAsync(CreateAutomationRuleDto dto, CancellationToken cancellationToken = default);
    Task<AutomationRuleDto> ToggleRuleAsync(int ruleId, CancellationToken cancellationToken = default);
    Task DeleteRuleAsync(int ruleId, CancellationToken cancellationToken = default);
    Task EvaluateRulesAsync(DeviceTelemetryDto telemetry, CancellationToken cancellationToken = default);
}
