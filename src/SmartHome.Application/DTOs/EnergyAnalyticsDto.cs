namespace SmartHome.Application.DTOs;

public record TelemetryPointDto(
    DateTime Timestamp,
    int Watts,
    double Voltage,
    double CurrentAmps
);

public record ApplianceTelemetryHistoryDto(
    int ApplianceId,
    string ApplianceName,
    string TimeRange,
    IReadOnlyList<TelemetryPointDto> DataPoints
);

public record EnergyAnalyticsDto(
    double TotalKWhToday,
    double EstimatedCostToday,
    double TotalKWhThisMonth,
    double EstimatedCostThisMonth,
    int PeakWattsToday,
    DateTime? PeakWattsTime,
    double CarbonFootprintKg,
    double UtilityRatePerKWh
);
