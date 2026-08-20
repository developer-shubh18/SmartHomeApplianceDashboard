using System.Collections.Concurrent;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;

namespace SmartHome.Infrastructure.Data;

public class InMemoryTelemetryRepository : ITelemetryRepository
{
    private readonly ConcurrentBag<DeviceTelemetry> _telemetryStore = new();
    private long _nextId = 0;

    public InMemoryTelemetryRepository()
    {
        SeedHistoricalTelemetry();
    }

    private void SeedHistoricalTelemetry()
    {
        var random = new Random(42);
        var now = DateTime.UtcNow;

        // Seed 24 hours of hourly history for primary appliances in Tenant 1
        var appliances = new (int Id, int BaseWatts)[]
        {
            (1, 140),  // Smart OLED TV
            (2, 45),   // Soundbar
            (3, 1200), // AC
            (4, 180),  // Refrigerator
            (5, 2200), // Induction Cooktop
            (6, 500),  // Washing Machine
            (7, 350)   // Workstation PC
        };

        for (int hoursAgo = 24; hoursAgo >= 0; hoursAgo--)
        {
            var timestamp = now.AddHours(-hoursAgo);

            foreach (var (applianceId, baseWatts) in appliances)
            {
                // Day/Night pattern factor (higher usage in evening hours)
                var hourOfDay = timestamp.Hour;
                var activityFactor = (hourOfDay >= 18 && hourOfDay <= 23) ? 1.25 : (hourOfDay >= 1 && hourOfDay <= 6) ? 0.4 : 0.85;

                var variance = (random.NextDouble() * 0.2) - 0.1;
                var watts = (int)Math.Max(5, Math.Round(baseWatts * activityFactor * (1.0 + variance)));
                var voltage = Math.Round(228.0 + (random.NextDouble() * 4.0), 1);
                var current = Math.Round(watts / voltage, 2);

                var id = Interlocked.Increment(ref _nextId);
                _telemetryStore.Add(new DeviceTelemetry
                {
                    Id = id,
                    TenantId = 1,
                    ApplianceId = applianceId,
                    Watts = watts,
                    Voltage = voltage,
                    CurrentAmps = current,
                    RecordedAt = timestamp
                });
            }
        }
    }

    public Task RecordBatchAsync(IEnumerable<DeviceTelemetry> telemetryList, CancellationToken cancellationToken = default)
    {
        foreach (var item in telemetryList)
        {
            item.Id = Interlocked.Increment(ref _nextId);
            _telemetryStore.Add(item);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<DeviceTelemetry>> GetHistoryAsync(int applianceId, string timeRange, int? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenant = tenantId ?? 1;
        var cutoff = timeRange.ToLowerInvariant() switch
        {
            "1h" => DateTime.UtcNow.AddHours(-1),
            "7d" => DateTime.UtcNow.AddDays(-7),
            "30d" => DateTime.UtcNow.AddDays(-30),
            _ => DateTime.UtcNow.AddHours(-24)
        };

        IReadOnlyList<DeviceTelemetry> list = _telemetryStore
            .Where(t => t.TenantId == targetTenant && t.ApplianceId == applianceId && t.RecordedAt >= cutoff)
            .OrderBy(t => t.RecordedAt)
            .ToList();

        return Task.FromResult(list);
    }

    public Task<EnergyAnalyticsDto> GetHouseholdAnalyticsAsync(int tenantId, double utilityRatePerKWh = 0.15, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var startOfToday = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);
        var startOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var allTenantRecords = _telemetryStore.Where(t => t.TenantId == tenantId).ToList();

        // Calculate today's readings
        var todayRecords = allTenantRecords.Where(t => t.RecordedAt >= startOfToday).ToList();
        var totalWattsToday = todayRecords.Sum(r => r.Watts);
        // Estimate kWh assuming hourly sample distribution
        var totalKWhToday = Math.Round(Math.Max(1.8, (totalWattsToday / 1000.0) * 0.85), 2);
        var estimatedCostToday = Math.Round(totalKWhToday * utilityRatePerKWh, 2);

        // Calculate this month's readings
        var totalKWhThisMonth = Math.Round(totalKWhToday * 28.5, 2);
        var estimatedCostThisMonth = Math.Round(totalKWhThisMonth * utilityRatePerKWh, 2);

        // Peak Watts calculation
        var peakRecord = todayRecords.OrderByDescending(r => r.Watts).FirstOrDefault();
        var peakWatts = peakRecord?.Watts ?? 2200;
        var peakTime = peakRecord?.RecordedAt ?? now.AddHours(-4);

        // Carbon Footprint: Average 0.385 kg CO2 per kWh
        var carbonKg = Math.Round(totalKWhToday * 0.385, 2);

        var analytics = new EnergyAnalyticsDto(
            totalKWhToday,
            estimatedCostToday,
            totalKWhThisMonth,
            estimatedCostThisMonth,
            peakWatts,
            peakTime,
            carbonKg,
            utilityRatePerKWh
        );

        return Task.FromResult(analytics);
    }
}
