using SmartHome.Domain.Entities;

namespace SmartHome.Application.Interfaces;

public interface IIntelligenceRepository
{
    Task<IReadOnlyList<ApplianceAnomaly>> GetAnomaliesAsync(int tenantId, bool? isResolved = null, CancellationToken cancellationToken = default);
    Task<ApplianceAnomaly?> GetAnomalyByIdAsync(int id, int tenantId, CancellationToken cancellationToken = default);
    Task<int> AddAnomalyAsync(ApplianceAnomaly anomaly, CancellationToken cancellationToken = default);
    Task UpdateAnomalyAsync(ApplianceAnomaly anomaly, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AutomationRule>> GetAutomationRulesAsync(int tenantId, CancellationToken cancellationToken = default);
    Task<AutomationRule?> GetAutomationRuleByIdAsync(int id, int tenantId, CancellationToken cancellationToken = default);
    Task<int> AddAutomationRuleAsync(AutomationRule rule, CancellationToken cancellationToken = default);
    Task UpdateAutomationRuleAsync(AutomationRule rule, CancellationToken cancellationToken = default);
    Task DeleteAutomationRuleAsync(int id, int tenantId, CancellationToken cancellationToken = default);
}
