using Microsoft.Extensions.Logging;
using SmartHome.Application.DTOs;
using SmartHome.Application.Exceptions;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;
using SmartHome.Infrastructure.AI;

namespace SmartHome.Infrastructure.Services;

public class AnomalyService : IAnomalyService
{
    private readonly IIntelligenceRepository _intelligenceRepo;
    private readonly IApplianceRepository _applianceRepo;
    private readonly IRealtimeNotifier _notifier;
    private readonly ICurrentUserContext? _userContext;
    private readonly ILogger<AnomalyService> _logger;

    public AnomalyService(
        IIntelligenceRepository intelligenceRepo,
        IApplianceRepository applianceRepo,
        IRealtimeNotifier notifier,
        ILogger<AnomalyService> logger,
        ICurrentUserContext? userContext = null)
    {
        _intelligenceRepo = intelligenceRepo;
        _applianceRepo = applianceRepo;
        _notifier = notifier;
        _logger = logger;
        _userContext = userContext;
    }

    private int CurrentTenantId => _userContext?.TenantId ?? 1;

    public async Task<IReadOnlyList<AnomalyDto>> GetAnomaliesAsync(bool? isResolved = null, CancellationToken cancellationToken = default)
    {
        var list = await _intelligenceRepo.GetAnomaliesAsync(CurrentTenantId, isResolved, cancellationToken);
        return list.Select(MapToDto).ToList();
    }

    public async Task<AnomalyDto> ResolveAnomalyAsync(int anomalyId, string? note = null, CancellationToken cancellationToken = default)
    {
        var anomaly = await _intelligenceRepo.GetAnomalyByIdAsync(anomalyId, CurrentTenantId, cancellationToken);
        if (anomaly is null)
        {
            throw new NotFoundException("Anomaly", anomalyId);
        }

        anomaly.Resolve();
        if (!string.IsNullOrWhiteSpace(note))
        {
            anomaly.Message += $" [Resolved: {note.Trim()}]";
        }

        await _intelligenceRepo.UpdateAnomalyAsync(anomaly, cancellationToken);
        _logger.LogInformation("Resolved anomaly ID {AnomalyId} for Appliance '{Name}'.", anomaly.Id, anomaly.ApplianceName);

        return MapToDto(anomaly);
    }

    public async Task<AnomalyDto?> ProcessTelemetryForAnomaliesAsync(DeviceTelemetryDto telemetry, CancellationToken cancellationToken = default)
    {
        var appliance = await _applianceRepo.GetByIdAsync(telemetry.ApplianceId, CurrentTenantId, cancellationToken);
        var expectedWatts = appliance?.PowerWatts ?? 100;

        var detected = AnomalyDetectionEngine.DetectAnomaly(telemetry, expectedWatts, CurrentTenantId);
        if (detected != null)
        {
            var id = await _intelligenceRepo.AddAnomalyAsync(detected, cancellationToken);
            detected.Id = id;
            var dto = MapToDto(detected);

            _logger.LogWarning("Anomaly detected on {Appliance}: {Message}", detected.ApplianceName, detected.Message);
            await _notifier.NotifyAnomalyDetectedAsync(dto, cancellationToken);
            return dto;
        }

        return null;
    }

    private static AnomalyDto MapToDto(ApplianceAnomaly a) => new(
        a.Id,
        a.TenantId,
        a.ApplianceId,
        a.ApplianceName,
        a.Type.ToString(),
        a.Severity.ToString(),
        a.DetectedWatts,
        a.ExpectedWatts,
        a.Timestamp,
        a.Message,
        a.IsResolved,
        a.ResolvedAt
    );
}
