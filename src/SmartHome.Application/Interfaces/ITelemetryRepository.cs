using SmartHome.Application.DTOs;
using SmartHome.Domain.Entities;

namespace SmartHome.Application.Interfaces;

public interface ITelemetryRepository
{
    Task RecordBatchAsync(IEnumerable<DeviceTelemetry> telemetryList, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeviceTelemetry>> GetHistoryAsync(int applianceId, string timeRange, int? tenantId = null, CancellationToken cancellationToken = default);
    Task<EnergyAnalyticsDto> GetHouseholdAnalyticsAsync(int tenantId, double utilityRatePerKWh = 0.15, CancellationToken cancellationToken = default);
}
