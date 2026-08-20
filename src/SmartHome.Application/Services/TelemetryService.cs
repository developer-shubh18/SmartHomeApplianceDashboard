using Microsoft.Extensions.Logging;
using SmartHome.Application.DTOs;
using SmartHome.Application.Exceptions;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;

namespace SmartHome.Application.Services;

public class TelemetryService : ITelemetryService
{
    private readonly ITelemetryRepository _telemetryRepository;
    private readonly IApplianceRepository _applianceRepository;
    private readonly ICacheService _cacheService;
    private readonly ICurrentUserContext? _currentUserContext;
    private readonly ILogger<TelemetryService> _logger;

    public TelemetryService(
        ITelemetryRepository telemetryRepository,
        IApplianceRepository applianceRepository,
        ICacheService cacheService,
        ILogger<TelemetryService> logger,
        ICurrentUserContext? currentUserContext = null)
    {
        _telemetryRepository = telemetryRepository;
        _applianceRepository = applianceRepository;
        _cacheService = cacheService;
        _logger = logger;
        _currentUserContext = currentUserContext;
    }

    private int CurrentTenantId => _currentUserContext?.TenantId ?? 1;

    public async Task<ApplianceTelemetryHistoryDto> GetApplianceHistoryAsync(int applianceId, string timeRange = "24h", CancellationToken cancellationToken = default)
    {
        var cacheKey = $"telemetry_history_tenant_{CurrentTenantId}_appliance_{applianceId}_{timeRange}";
        var cached = await _cacheService.GetAsync<ApplianceTelemetryHistoryDto>(cacheKey, cancellationToken);
        if (cached != null)
        {
            return cached;
        }

        var appliance = await _applianceRepository.GetByIdAsync(applianceId, CurrentTenantId, cancellationToken);
        if (appliance is null)
        {
            throw new NotFoundException("Appliance", applianceId);
        }

        var records = await _telemetryRepository.GetHistoryAsync(applianceId, timeRange, CurrentTenantId, cancellationToken);

        var dataPoints = records
            .OrderBy(r => r.RecordedAt)
            .Select(r => new TelemetryPointDto(r.RecordedAt, r.Watts, r.Voltage, r.CurrentAmps))
            .ToList();

        var result = new ApplianceTelemetryHistoryDto(appliance.Id, appliance.Name, timeRange, dataPoints);

        // Cache for 30 seconds
        await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromSeconds(30), cancellationToken);
        return result;
    }

    public async Task<EnergyAnalyticsDto> GetHouseholdEnergyAnalyticsAsync(CancellationToken cancellationToken = default)
    {
        var cacheKey = $"energy_analytics_tenant_{CurrentTenantId}";
        var cached = await _cacheService.GetAsync<EnergyAnalyticsDto>(cacheKey, cancellationToken);
        if (cached != null)
        {
            return cached;
        }

        var analytics = await _telemetryRepository.GetHouseholdAnalyticsAsync(CurrentTenantId, utilityRatePerKWh: 0.15, cancellationToken);

        // Cache for 10 seconds
        await _cacheService.SetAsync(cacheKey, analytics, TimeSpan.FromSeconds(10), cancellationToken);
        return analytics;
    }

    public async Task RecordLiveTelemetryBatchAsync(IEnumerable<DeviceTelemetryDto> telemetryList, CancellationToken cancellationToken = default)
    {
        var entities = telemetryList.Select(dto => new DeviceTelemetry(
            dto.ApplianceId,
            dto.Watts,
            dto.Voltage,
            dto.CurrentAmps,
            tenantId: CurrentTenantId,
            dto.Timestamp
        )).ToList();

        await _telemetryRepository.RecordBatchAsync(entities, cancellationToken);
    }
}
