using FluentAssertions;
using NUnit.Framework;
using SmartHome.Infrastructure.AI;

namespace SmartHome.UnitTests.AI;

[TestFixture]
public class EnergyForecastingTests
{
    [Test]
    public void GenerateForecast_ShouldProduce24HourlyForecastPoints()
    {
        // Act
        var forecast = EnergyForecastingEngine.GenerateForecast(currentActiveWatts: 600, utilityRatePerKWh: 0.15);

        // Assert
        forecast.Should().NotBeNull();
        forecast.HourlyForecast.Should().HaveCount(24);
        forecast.TotalPredictedKWh.Should().BeGreaterThan(0);
        forecast.TotalPredictedCost.Should().BeGreaterThan(0);
        forecast.UtilityRatePerKWh.Should().Be(0.15);

        // Hourly sequence check
        for (int i = 0; i < 23; i++)
        {
            forecast.HourlyForecast[i + 1].Timestamp.Should().BeAfter(forecast.HourlyForecast[i].Timestamp);
        }
    }
}
