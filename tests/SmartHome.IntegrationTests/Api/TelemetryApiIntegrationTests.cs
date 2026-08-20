using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;
using SmartHome.Application.DTOs;

namespace SmartHome.IntegrationTests.Api;

[TestFixture]
public class TelemetryApiIntegrationTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task GetApplianceHistory_WhenFound_ShouldReturn200WithDataPoints()
    {
        // Act
        var response = await _client.GetAsync("/api/telemetry/history/1?range=24h");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var history = await response.Content.ReadFromJsonAsync<ApplianceTelemetryHistoryDto>();
        history.Should().NotBeNull();
        history!.ApplianceId.Should().Be(1);
        history.DataPoints.Should().NotBeEmpty();
        history.DataPoints.First().Watts.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task GetApplianceHistory_WhenApplianceNotFound_ShouldReturn404()
    {
        // Act
        var response = await _client.GetAsync("/api/telemetry/history/99999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task GetHouseholdAnalytics_ShouldReturn200WithEnergyAndCostEstimations()
    {
        // Act
        var response = await _client.GetAsync("/api/telemetry/analytics");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var analytics = await response.Content.ReadFromJsonAsync<EnergyAnalyticsDto>();
        analytics.Should().NotBeNull();
        analytics!.TotalKWhToday.Should().BeGreaterThan(0);
        analytics.EstimatedCostToday.Should().BeGreaterThan(0);
        analytics.UtilityRatePerKWh.Should().Be(0.15);
        analytics.CarbonFootprintKg.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task RepeatedCallsToAnalytics_ShouldReturnFastCachedResponse()
    {
        // Act: First call (primes cache)
        var res1 = await _client.GetAsync("/api/telemetry/analytics");
        res1.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act: Second call (cached)
        var res2 = await _client.GetAsync("/api/telemetry/analytics");
        res2.StatusCode.Should().Be(HttpStatusCode.OK);

        var data1 = await res1.Content.ReadFromJsonAsync<EnergyAnalyticsDto>();
        var data2 = await res2.Content.ReadFromJsonAsync<EnergyAnalyticsDto>();

        data1.Should().BeEquivalentTo(data2);
    }
}
