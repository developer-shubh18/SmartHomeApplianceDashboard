using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;
using SmartHome.Application.DTOs;

namespace SmartHome.IntegrationTests.Api;

[TestFixture]
public class AppliancesApiIntegrationTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();

        // Obtain Admin JWT token for authorized API testing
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
    public async Task HealthEndpoint_ShouldReturnHealthy200()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Be("Healthy");
    }

    [Test]
    public async Task GetAllAppliances_ShouldReturnSuccessWithItems()
    {
        // Act
        var response = await _client.GetAsync("/api/appliances");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await response.Content.ReadFromJsonAsync<List<ApplianceDto>>();
        items.Should().NotBeNull();
        items!.Count.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task GetStats_ShouldReturnDashboardStats()
    {
        // Act
        var response = await _client.GetAsync("/api/appliances/stats");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var stats = await response.Content.ReadFromJsonAsync<DashboardStatsDto>();
        stats.Should().NotBeNull();
        stats!.TotalDevices.Should().BeGreaterThan(0);
        stats.RoomPowerBreakdown.Should().NotBeEmpty();
    }

    [Test]
    public async Task CreateAppliance_WithValidData_ShouldReturn201Created()
    {
        // Arrange
        var newAppliance = new CreateApplianceDto("Smart Coffee Maker", "Kitchen", true, 950);

        // Act
        var response = await _client.PostAsJsonAsync("/api/appliances", newAppliance);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<ApplianceDto>();
        created.Should().NotBeNull();
        created!.Name.Should().Be("Smart Coffee Maker");
        created.Room.Should().Be("Kitchen");
        created.PowerWatts.Should().Be(950);
        created.IsOn.Should().BeTrue();
        created.Id.Should().BeGreaterThan(0);

        // Cleanup
        await _client.DeleteAsync($"/api/appliances/{created.Id}");
    }

    [Test]
    public async Task CreateAppliance_WithInvalidData_ShouldReturn400BadRequest()
    {
        // Arrange
        var invalid = new CreateApplianceDto("", "", true, 20000);

        // Act
        var response = await _client.PostAsJsonAsync("/api/appliances", invalid);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ToggleAppliance_ShouldInvertPowerState()
    {
        // 1. Create temporary appliance
        var createResponse = await _client.PostAsJsonAsync("/api/appliances", new CreateApplianceDto("Smart Light Strip", "Bedroom", false, 30));
        var created = await createResponse.Content.ReadFromJsonAsync<ApplianceDto>();
        created.Should().NotBeNull();

        // 2. Toggle state
        var toggleResponse = await _client.PatchAsync($"/api/appliances/{created!.Id}/toggle", null);
        toggleResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var toggled = await toggleResponse.Content.ReadFromJsonAsync<ApplianceDto>();
        toggled.Should().NotBeNull();
        toggled!.IsOn.Should().BeTrue();

        // 3. Clean up
        await _client.DeleteAsync($"/api/appliances/{created.Id}");
    }

    [Test]
    public async Task GetById_WhenNotFound_ShouldReturn404()
    {
        // Act
        var response = await _client.GetAsync("/api/appliances/999999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
