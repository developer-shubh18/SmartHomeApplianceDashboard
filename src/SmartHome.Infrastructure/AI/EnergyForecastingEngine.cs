using SmartHome.Application.DTOs;

namespace SmartHome.Infrastructure.AI;

public static class EnergyForecastingEngine
{
    public static EnergyForecastDto GenerateForecast(int currentActiveWatts, double utilityRatePerKWh = 0.15)
    {
        var now = DateTime.UtcNow;
        var startOfNextHour = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc).AddHours(1);
        var hourlyPoints = new List<ForecastHourlyPointDto>();

        var baseLoad = Math.Max(250, currentActiveWatts > 0 ? currentActiveWatts : 520);
        double totalForecastKWh = 0.0;

        for (int i = 0; i < 24; i++)
        {
            var forecastTime = startOfNextHour.AddHours(i);
            var hourOfDay = forecastTime.Hour;

            // Diurnal pattern multiplier (Morning peak ~7-9 AM, Evening peak ~6-10 PM, Night trough ~1-5 AM)
            double diurnalMultiplier = hourOfDay switch
            {
                >= 1 and <= 5 => 0.45,   // Sleep hours
                >= 6 and <= 8 => 1.15,   // Morning routine
                >= 9 and <= 17 => 0.80,  // Work / Day hours
                >= 18 and <= 22 => 1.40, // Evening peak (Cooking, Entertainment, AC)
                _ => 0.70                // Late evening
            };

            var predictedWatts = (int)Math.Round(baseLoad * diurnalMultiplier);
            var hourlyKWh = predictedWatts / 1000.0;
            totalForecastKWh += hourlyKWh;
            var estimatedHourlyCost = Math.Round(hourlyKWh * utilityRatePerKWh, 4);

            hourlyPoints.Add(new ForecastHourlyPointDto(forecastTime, predictedWatts, estimatedHourlyCost));
        }

        totalForecastKWh = Math.Round(totalForecastKWh, 2);
        var totalPredictedCost = Math.Round(totalForecastKWh * utilityRatePerKWh, 2);

        return new EnergyForecastDto(
            GeneratedAt: now,
            TotalPredictedKWh: totalForecastKWh,
            TotalPredictedCost: totalPredictedCost,
            UtilityRatePerKWh: utilityRatePerKWh,
            HourlyForecast: hourlyPoints
        );
    }
}
