using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;
using SmartHome.Application.DTOs;

namespace SmartHome.IntegrationTests.Api;

[TestFixture]
public class IntelligenceApiIntegrationTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();

        // Obtain Admin JWT Token
        var loginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto("admin@smarthome.io", "Admin@123"));
        var login = await loginRes.Content.ReadFromJsonAsync<LoginResponseDto>();
        if (login != null)
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        }
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task GetAnomalies_ShouldReturn200WithSampleAnomalies()
    {
        // Act
        var response = await _client.GetAsync("/api/anomalies");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var anomalies = await response.Content.ReadFromJsonAsync<List<AnomalyDto>>();
        anomalies.Should().NotBeNull();
        anomalies!.Count.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task ResolveAnomaly_ShouldUpdateStatusToResolved()
    {
        // Act
        var response = await _client.PatchAsJsonAsync("/api/anomalies/1/resolve", new ResolveAnomalyRequestDto(1, "Inspected and resolved by user."));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var resolved = await response.Content.ReadFromJsonAsync<AnomalyDto>();
        resolved.Should().NotBeNull();
        resolved!.IsResolved.Should().BeTrue();
        resolved.ResolvedAt.Should().NotBeNull();
    }

    [Test]
    public async Task GetEnergyForecast_ShouldReturn24HourForecastedPoints()
    {
        // Act
        var response = await _client.GetAsync("/api/forecast/energy");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var forecast = await response.Content.ReadFromJsonAsync<EnergyForecastDto>();
        forecast.Should().NotBeNull();
        forecast!.HourlyForecast.Should().HaveCount(24);
        forecast.TotalPredictedKWh.Should().BeGreaterThan(0);
        forecast.TotalPredictedCost.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task GetAutomations_ShouldReturnConfiguredRules()
    {
        // Act
        var response = await _client.GetAsync("/api/automations");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var rules = await response.Content.ReadFromJsonAsync<List<AutomationRuleDto>>();
        rules.Should().NotBeNull();
        rules!.Count.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task CreateAndToggleAutomationRule_ShouldSucceed()
    {
        // Arrange
        var newRule = new CreateAutomationRuleDto("Test Safety Cutoff", 1, 300, "TurnOff");

        // Act 1: Create
        var createRes = await _client.PostAsJsonAsync("/api/automations", newRule);
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createRes.Content.ReadFromJsonAsync<AutomationRuleDto>();
        created.Should().NotBeNull();
        created!.Name.Should().Be("Test Safety Cutoff");

        // Act 2: Toggle
        var toggleRes = await _client.PatchAsync($"/api/automations/{created.Id}/toggle", null);
        toggleRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var toggled = await toggleRes.Content.ReadFromJsonAsync<AutomationRuleDto>();
        toggled!.IsEnabled.Should().BeFalse();

        // Act 3: Cleanup
        var deleteRes = await _client.DeleteAsync($"/api/automations/{created.Id}");
        deleteRes.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
