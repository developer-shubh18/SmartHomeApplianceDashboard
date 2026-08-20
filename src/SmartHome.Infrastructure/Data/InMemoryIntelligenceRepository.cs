using System.Collections.Concurrent;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;
using SmartHome.Domain.Enums;

namespace SmartHome.Infrastructure.Data;

public class InMemoryIntelligenceRepository : IIntelligenceRepository
{
    private readonly ConcurrentDictionary<int, ApplianceAnomaly> _anomalies = new();
    private readonly ConcurrentDictionary<int, AutomationRule> _rules = new();
    private int _nextAnomalyId = 0;
    private int _nextRuleId = 0;

    public InMemoryIntelligenceRepository()
    {
        SeedDefaults();
    }

    private void SeedDefaults()
    {
        // Seed default automation rules for Tenant 1
        var rule1 = new AutomationRule("Auto-Cutoff Overload Protection", applianceId: 5, thresholdWatts: 2500, RuleActionType.TurnOff, tenantId: 1, isEnabled: true);
        rule1.Id = Interlocked.Increment(ref _nextRuleId);
        _rules[rule1.Id] = rule1;

        var rule2 = new AutomationRule("AC Over-Consumption Warning", applianceId: 3, thresholdWatts: 1600, RuleActionType.SendAlert, tenantId: 1, isEnabled: true);
        rule2.Id = Interlocked.Increment(ref _nextRuleId);
        _rules[rule2.Id] = rule2;

        // Seed sample historical anomalies
        var a1 = new ApplianceAnomaly(3, "Inverter Air Conditioner", AnomalyType.PowerSpike, AnomalySeverity.High, 1550, 1200, "Unusual power spike on 'Inverter Air Conditioner'. Current draw: 1550W (Expected: ~1200W).", tenantId: 1)
        {
            Id = Interlocked.Increment(ref _nextAnomalyId),
            Timestamp = DateTime.UtcNow.AddMinutes(-45)
        };
        _anomalies[a1.Id] = a1;

        var a2 = new ApplianceAnomaly(4, "Smart Refrigerator", AnomalyType.PhantomLoad, AnomalySeverity.Low, 35, 0, "Standby phantom power drain detected on 'Smart Refrigerator'. Consuming 35W while in standby mode.", tenantId: 1)
        {
            Id = Interlocked.Increment(ref _nextAnomalyId),
            Timestamp = DateTime.UtcNow.AddHours(-2),
            IsResolved = true,
            ResolvedAt = DateTime.UtcNow.AddHours(-1)
        };
        _anomalies[a2.Id] = a2;
    }

    public Task<IReadOnlyList<ApplianceAnomaly>> GetAnomaliesAsync(int tenantId, bool? isResolved = null, CancellationToken cancellationToken = default)
    {
        var query = _anomalies.Values.Where(a => a.TenantId == tenantId);
        if (isResolved.HasValue)
        {
            query = query.Where(a => a.IsResolved == isResolved.Value);
        }

        IReadOnlyList<ApplianceAnomaly> list = query.OrderByDescending(a => a.Timestamp).ToList();
        return Task.FromResult(list);
    }

    public Task<ApplianceAnomaly?> GetAnomalyByIdAsync(int id, int tenantId, CancellationToken cancellationToken = default)
    {
        _anomalies.TryGetValue(id, out var anomaly);
        if (anomaly != null && anomaly.TenantId != tenantId)
        {
            return Task.FromResult<ApplianceAnomaly?>(null);
        }
        return Task.FromResult(anomaly);
    }

    public Task<int> AddAnomalyAsync(ApplianceAnomaly anomaly, CancellationToken cancellationToken = default)
    {
        var id = Interlocked.Increment(ref _nextAnomalyId);
        anomaly.Id = id;
        _anomalies[id] = anomaly;
        return Task.FromResult(id);
    }

    public Task UpdateAnomalyAsync(ApplianceAnomaly anomaly, CancellationToken cancellationToken = default)
    {
        if (_anomalies.ContainsKey(anomaly.Id))
        {
            _anomalies[anomaly.Id] = anomaly;
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AutomationRule>> GetAutomationRulesAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AutomationRule> list = _rules.Values
            .Where(r => r.TenantId == tenantId)
            .OrderBy(r => r.Id)
            .ToList();

        return Task.FromResult(list);
    }

    public Task<AutomationRule?> GetAutomationRuleByIdAsync(int id, int tenantId, CancellationToken cancellationToken = default)
    {
        _rules.TryGetValue(id, out var rule);
        if (rule != null && rule.TenantId != tenantId)
        {
            return Task.FromResult<AutomationRule?>(null);
        }
        return Task.FromResult(rule);
    }

    public Task<int> AddAutomationRuleAsync(AutomationRule rule, CancellationToken cancellationToken = default)
    {
        var id = Interlocked.Increment(ref _nextRuleId);
        rule.Id = id;
        rule.CreatedAt = DateTime.UtcNow;
        _rules[id] = rule;
        return Task.FromResult(id);
    }

    public Task UpdateAutomationRuleAsync(AutomationRule rule, CancellationToken cancellationToken = default)
    {
        if (_rules.ContainsKey(rule.Id))
        {
            _rules[rule.Id] = rule;
        }
        return Task.CompletedTask;
    }

    public Task DeleteAutomationRuleAsync(int id, int tenantId, CancellationToken cancellationToken = default)
    {
        if (_rules.TryGetValue(id, out var rule) && rule.TenantId == tenantId)
        {
            _rules.TryRemove(id, out _);
        }
        return Task.CompletedTask;
    }
}
