using SmartHome.Application.DTOs;

namespace SmartHome.Application.Interfaces;

public interface IForecastService
{
    Task<EnergyForecastDto> Generate24HourEnergyForecastAsync(CancellationToken cancellationToken = default);
}
