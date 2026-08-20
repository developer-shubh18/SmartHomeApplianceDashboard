namespace SmartHome.Application.DTOs;

public record ForecastHourlyPointDto(
    DateTime Timestamp,
    int PredictedWatts,
    double EstimatedCost
);

public record EnergyForecastDto(
    DateTime GeneratedAt,
    double TotalPredictedKWh,
    double TotalPredictedCost,
    double UtilityRatePerKWh,
    IReadOnlyList<ForecastHourlyPointDto> HourlyForecast
);
