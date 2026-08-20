using Microsoft.AspNetCore.SignalR;
using SmartHome.Api.Hubs;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Services;

public class SignalRRealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<ApplianceHub, IApplianceHubClient> _hubContext;
    private readonly ILogger<SignalRRealtimeNotifier> _logger;

    public SignalRRealtimeNotifier(
        IHubContext<ApplianceHub, IApplianceHubClient> hubContext,
        ILogger<SignalRRealtimeNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyApplianceCreatedAsync(ApplianceDto appliance, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Broadcasting ApplianceCreated event for ID {Id}...", appliance.Id);
        await _hubContext.Clients.All.ApplianceCreated(appliance);
    }

    public async Task NotifyApplianceUpdatedAsync(ApplianceDto appliance, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Broadcasting ApplianceUpdated event for ID {Id}...", appliance.Id);
        await _hubContext.Clients.All.ApplianceUpdated(appliance);
    }

    public async Task NotifyApplianceDeletedAsync(int id, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Broadcasting ApplianceDeleted event for ID {Id}...", id);
        await _hubContext.Clients.All.ApplianceDeleted(id);
    }

    public async Task NotifyApplianceToggledAsync(ApplianceDto appliance, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Broadcasting ApplianceToggled event for ID {Id} (State: {Status})...", appliance.Id, appliance.IsOn ? "ON" : "OFF");
        await _hubContext.Clients.All.ApplianceToggled(appliance);
    }

    public async Task NotifyTelemetryReceivedAsync(DeviceTelemetryDto telemetry, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.All.TelemetryReceived(telemetry);
        if (!string.IsNullOrWhiteSpace(telemetry.Room))
        {
            await _hubContext.Clients.Group($"Room_{telemetry.Room}").TelemetryReceived(telemetry);
        }
    }

    public async Task NotifyStatsChangedAsync(DashboardStatsDto stats, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.All.StatsChanged(stats);
    }

    public async Task NotifyAnomalyDetectedAsync(AnomalyDto anomaly, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("Broadcasting AnomalyDetected alert for Appliance {Name} (Severity: {Severity})...", anomaly.ApplianceName, anomaly.Severity);
        await _hubContext.Clients.All.AnomalyDetected(anomaly);
    }
}
