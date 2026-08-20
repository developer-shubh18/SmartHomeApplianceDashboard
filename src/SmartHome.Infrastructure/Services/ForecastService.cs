using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;
using SmartHome.Infrastructure.AI;

namespace SmartHome.Infrastructure.Services;

public class ForecastService : IForecastService
{
    private readonly IApplianceRepository _applianceRepo;
    private readonly ICacheService _cacheService;
    private readonly ICurrentUserContext? _userContext;

    public ForecastService(
        IApplianceRepository applianceRepo,
        ICacheService cacheService,
        ICurrentUserContext? userContext = null)
    {
        _applianceRepo = applianceRepo;
        _cacheService = cacheService;
        _userContext = userContext;
    }

    private int CurrentTenantId => _userContext?.TenantId ?? 1;

    public async Task<EnergyForecastDto> Generate24HourEnergyForecastAsync(CancellationToken cancellationToken = default)
    {
        var cacheKey = $"forecast_24h_tenant_{CurrentTenantId}";
        var cached = await _cacheService.GetAsync<EnergyForecastDto>(cacheKey, cancellationToken);
        if (cached != null)
        {
            return cached;
        }

        var stats = await _applianceRepo.GetStatsAsync(CurrentTenantId, cancellationToken);
        var currentActiveWatts = stats.TotalActivePowerWatts;

        var forecast = EnergyForecastingEngine.GenerateForecast(currentActiveWatts, utilityRatePerKWh: 0.15);

        // Cache for 60 seconds
        await _cacheService.SetAsync(cacheKey, forecast, TimeSpan.FromSeconds(60), cancellationToken);
        return forecast;
    }
}
