using SmartHome.Application.DTOs;

namespace SmartHome.Application.Interfaces;

public interface ITelemetryService
{
    Task<ApplianceTelemetryHistoryDto> GetApplianceHistoryAsync(int applianceId, string timeRange = "24h", CancellationToken cancellationToken = default);
    Task<EnergyAnalyticsDto> GetHouseholdEnergyAnalyticsAsync(CancellationToken cancellationToken = default);
    Task RecordLiveTelemetryBatchAsync(IEnumerable<DeviceTelemetryDto> telemetryList, CancellationToken cancellationToken = default);
}
