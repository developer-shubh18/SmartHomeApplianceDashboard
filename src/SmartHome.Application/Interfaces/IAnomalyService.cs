using SmartHome.Application.DTOs;

namespace SmartHome.Application.Interfaces;

public interface IAnomalyService
{
    Task<IReadOnlyList<AnomalyDto>> GetAnomaliesAsync(bool? isResolved = null, CancellationToken cancellationToken = default);
    Task<AnomalyDto> ResolveAnomalyAsync(int anomalyId, string? note = null, CancellationToken cancellationToken = default);
    Task<AnomalyDto?> ProcessTelemetryForAnomaliesAsync(DeviceTelemetryDto telemetry, CancellationToken cancellationToken = default);
}
