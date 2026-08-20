using SmartHome.Application.DTOs;

namespace SmartHome.Application.Interfaces;

public interface IApplianceHubClient
{
    Task ApplianceCreated(ApplianceDto appliance);
    Task ApplianceUpdated(ApplianceDto appliance);
    Task ApplianceDeleted(int id);
    Task ApplianceToggled(ApplianceDto appliance);
    Task TelemetryReceived(DeviceTelemetryDto telemetry);
    Task StatsChanged(DashboardStatsDto stats);
    Task AnomalyDetected(AnomalyDto anomaly);
}

public interface IRealtimeNotifier
{
    Task NotifyApplianceCreatedAsync(ApplianceDto appliance, CancellationToken cancellationToken = default);
    Task NotifyApplianceUpdatedAsync(ApplianceDto appliance, CancellationToken cancellationToken = default);
    Task NotifyApplianceDeletedAsync(int id, CancellationToken cancellationToken = default);
    Task NotifyApplianceToggledAsync(ApplianceDto appliance, CancellationToken cancellationToken = default);
    Task NotifyTelemetryReceivedAsync(DeviceTelemetryDto telemetry, CancellationToken cancellationToken = default);
    Task NotifyStatsChangedAsync(DashboardStatsDto stats, CancellationToken cancellationToken = default);
    Task NotifyAnomalyDetectedAsync(AnomalyDto anomaly, CancellationToken cancellationToken = default);
}
