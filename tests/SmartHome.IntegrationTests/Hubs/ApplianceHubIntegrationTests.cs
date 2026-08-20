using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using NUnit.Framework;
using SmartHome.Application.DTOs;

namespace SmartHome.IntegrationTests.Hubs;

[TestFixture]
public class ApplianceHubIntegrationTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _httpClient = null!;
    private HubConnection _hubConnection = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _httpClient = _factory.CreateClient();

        // Obtain Admin JWT token for triggering authorized mutations
        var loginRes = await _httpClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto("admin@smarthome.io", "Admin@123"));
        var login = await loginRes.Content.ReadFromJsonAsync<LoginResponseDto>();
        if (login != null)
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        }

        _hubConnection = new HubConnectionBuilder()
            .WithUrl("http://localhost/hubs/appliances", options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            })
            .Build();

        await _hubConnection.StartAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.StopAsync();
            await _hubConnection.DisposeAsync();
        }
        _httpClient.Dispose();
        _factory.Dispose();
    }

    [Test]
    public void HubConnection_ShouldBeConnected()
    {
        _hubConnection.State.Should().Be(HubConnectionState.Connected);
    }

    [Test]
    public async Task ToggleAppliance_ShouldBroadcastApplianceToggledEvent()
    {
        // Arrange: Create a temporary test appliance
        var createRes = await _httpClient.PostAsJsonAsync("/api/appliances", new CreateApplianceDto("SignalR Test Bulb", "Living Room", false, 15));
        var created = await createRes.Content.ReadFromJsonAsync<ApplianceDto>();
        created.Should().NotBeNull();

        var tcs = new TaskCompletionSource<ApplianceDto>();
        using var registration = _hubConnection.On<ApplianceDto>("ApplianceToggled", appliance =>
        {
            if (appliance.Id == created!.Id)
            {
                tcs.TrySetResult(appliance);
            }
        });

        // Act: Trigger toggle
        var toggleRes = await _httpClient.PatchAsync($"/api/appliances/{created!.Id}/toggle", null);
        toggleRes.EnsureSuccessStatusCode();

        // Assert: Verify SignalR event received within 5 seconds
        var received = await Task.WhenAny(tcs.Task, Task.Delay(5000));
        received.Should().Be(tcs.Task, "SignalR should broadcast ApplianceToggled event promptly.");

        var toggledAppliance = await tcs.Task;
        toggledAppliance.Id.Should().Be(created.Id);
        toggledAppliance.IsOn.Should().BeTrue();

        // Cleanup
        await _httpClient.DeleteAsync($"/api/appliances/{created.Id}");
    }

    [Test]
    public async Task CreateAppliance_ShouldBroadcastStatsChangedEvent()
    {
        // Arrange
        var tcs = new TaskCompletionSource<DashboardStatsDto>();
        using var registration = _hubConnection.On<DashboardStatsDto>("StatsChanged", stats =>
        {
            tcs.TrySetResult(stats);
        });

        // Act: Create new appliance
        var createRes = await _httpClient.PostAsJsonAsync("/api/appliances", new CreateApplianceDto("SignalR Heater", "Garage", true, 2000));
        var created = await createRes.Content.ReadFromJsonAsync<ApplianceDto>();

        // Assert
        var received = await Task.WhenAny(tcs.Task, Task.Delay(5000));
        received.Should().Be(tcs.Task, "SignalR should broadcast StatsChanged event upon creation.");

        var stats = await tcs.Task;
        stats.Should().NotBeNull();
        stats.TotalDevices.Should().BeGreaterThan(0);

        // Cleanup
        if (created != null)
        {
            await _httpClient.DeleteAsync($"/api/appliances/{created.Id}");
        }
    }
}
