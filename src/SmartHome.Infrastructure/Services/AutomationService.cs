using Microsoft.Extensions.Logging;
using SmartHome.Application.DTOs;
using SmartHome.Application.Exceptions;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;
using SmartHome.Domain.Enums;

namespace SmartHome.Infrastructure.Services;

public class AutomationService : IAutomationService
{
    private readonly IIntelligenceRepository _intelligenceRepo;
    private readonly IApplianceRepository _applianceRepo;
    private readonly IRealtimeNotifier _notifier;
    private readonly ICurrentUserContext? _userContext;
    private readonly ILogger<AutomationService> _logger;

    public AutomationService(
        IIntelligenceRepository intelligenceRepo,
        IApplianceRepository applianceRepo,
        IRealtimeNotifier notifier,
        ILogger<AutomationService> logger,
        ICurrentUserContext? userContext = null)
    {
        _intelligenceRepo = intelligenceRepo;
        _applianceRepo = applianceRepo;
        _notifier = notifier;
        _logger = logger;
        _userContext = userContext;
    }

    private int CurrentTenantId => _userContext?.TenantId ?? 1;

    public async Task<IReadOnlyList<AutomationRuleDto>> GetRulesAsync(CancellationToken cancellationToken = default)
    {
        var rules = await _intelligenceRepo.GetAutomationRulesAsync(CurrentTenantId, cancellationToken);
        return rules.Select(MapToDto).ToList();
    }

    public async Task<AutomationRuleDto> CreateRuleAsync(CreateAutomationRuleDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new ValidationException("Name", "Rule name is required.");
        }

        if (dto.ThresholdWatts <= 0)
        {
            throw new ValidationException("ThresholdWatts", "Threshold watts must be greater than 0.");
        }

        var actionType = Enum.TryParse<RuleActionType>(dto.ActionType, true, out var parsedAction)
            ? parsedAction
            : RuleActionType.TurnOff;

        var rule = new AutomationRule(dto.Name.Trim(), dto.ApplianceId, dto.ThresholdWatts, actionType, tenantId: CurrentTenantId, isEnabled: true);
        var id = await _intelligenceRepo.AddAutomationRuleAsync(rule, cancellationToken);
        rule.Id = id;

        _logger.LogInformation("Created automation rule '{Name}' (ID {Id}) for appliance {ApplianceId}.", rule.Name, id, dto.ApplianceId);
        return MapToDto(rule);
    }

    public async Task<AutomationRuleDto> ToggleRuleAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        var rule = await _intelligenceRepo.GetAutomationRuleByIdAsync(ruleId, CurrentTenantId, cancellationToken);
        if (rule is null)
        {
            throw new NotFoundException("AutomationRule", ruleId);
        }

        rule.IsEnabled = !rule.IsEnabled;
        await _intelligenceRepo.UpdateAutomationRuleAsync(rule, cancellationToken);
        _logger.LogInformation("Toggled automation rule ID {Id} to {Status}.", rule.Id, rule.IsEnabled ? "ENABLED" : "DISABLED");

        return MapToDto(rule);
    }

    public async Task DeleteRuleAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        var rule = await _intelligenceRepo.GetAutomationRuleByIdAsync(ruleId, CurrentTenantId, cancellationToken);
        if (rule is null)
        {
            throw new NotFoundException("AutomationRule", ruleId);
        }

        await _intelligenceRepo.DeleteAutomationRuleAsync(ruleId, CurrentTenantId, cancellationToken);
        _logger.LogInformation("Deleted automation rule ID {Id}.", ruleId);
    }

    public async Task EvaluateRulesAsync(DeviceTelemetryDto telemetry, CancellationToken cancellationToken = default)
    {
        var rules = await _intelligenceRepo.GetAutomationRulesAsync(CurrentTenantId, cancellationToken);
        var matchingRules = rules.Where(r => r.IsEnabled && r.ApplianceId == telemetry.ApplianceId).ToList();

        foreach (var rule in matchingRules)
        {
            if (telemetry.Watts >= rule.ThresholdWatts)
            {
                _logger.LogWarning("Automation rule '{RuleName}' TRIGGERED for Appliance '{ApplianceName}' ({Watts}W >= {Threshold}W). Action: {Action}",
                    rule.Name, telemetry.ApplianceName, telemetry.Watts, rule.ThresholdWatts, rule.ActionType);

                if (rule.ActionType == RuleActionType.TurnOff)
                {
                    // Auto-turn off appliance
                    await _applianceRepo.ToggleAsync(telemetry.ApplianceId, CurrentTenantId, cancellationToken);
                    var updated = await _applianceRepo.GetByIdAsync(telemetry.ApplianceId, CurrentTenantId, cancellationToken);
                    if (updated != null)
                    {
                        var dto = new ApplianceDto(updated.Id, updated.Name, updated.RoomId, updated.RoomName, updated.IsOn, updated.PowerWatts, updated.CreatedAt, updated.UpdatedAt);
                        await _notifier.NotifyApplianceToggledAsync(dto, cancellationToken);
                    }
                }
            }
        }
    }

    private static AutomationRuleDto MapToDto(AutomationRule r) => new(
        r.Id,
        r.TenantId,
        r.Name,
        r.ApplianceId,
        r.ThresholdWatts,
        r.ActionType.ToString(),
        r.IsEnabled,
        r.CreatedAt
    );
}
