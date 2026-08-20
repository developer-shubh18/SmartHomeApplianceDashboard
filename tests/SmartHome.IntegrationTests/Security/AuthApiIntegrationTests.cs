using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;
using SmartHome.Application.DTOs;

namespace SmartHome.IntegrationTests.Security;

[TestFixture]
public class AuthApiIntegrationTests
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
    public async Task Login_WithAdminCredentials_ShouldReturnJwtToken()
    {
        // Arrange
        var request = new LoginRequestDto("admin@smarthome.io", "Admin@123");

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginResult = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        loginResult.Should().NotBeNull();
        loginResult!.Token.Should().NotBeNullOrWhiteSpace();
        loginResult.Role.Should().Be("Admin");
        loginResult.TenantId.Should().Be(1);
    }

    [Test]
    public async Task CreateAppliance_WithoutJwtToken_ShouldReturn401Unauthorized()
    {
        // Arrange: Unauthenticated client
        using var unauthClient = _factory.CreateClient();
        var newAppliance = new CreateApplianceDto("Unauthorized Bulb", "Kitchen", true, 20);

        // Act
        var response = await unauthClient.PostAsJsonAsync("/api/appliances", newAppliance);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task DeleteAppliance_WithGuestToken_ShouldReturn403Forbidden()
    {
        // Arrange: Log in as Guest
        var guestLoginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto("guest@smarthome.io", "Guest@123"));
        var guestAuth = await guestLoginRes.Content.ReadFromJsonAsync<LoginResponseDto>();
        guestAuth.Should().NotBeNull();

        using var guestClient = _factory.CreateClient();
        guestClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", guestAuth!.Token);

        // Act: Guest attempts to delete an appliance
        var response = await guestClient.DeleteAsync("/api/appliances/1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task AdminToken_ShouldHaveFullCrudPermissions()
    {
        // Arrange: Log in as Admin
        var adminLoginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto("admin@smarthome.io", "Admin@123"));
        var adminAuth = await adminLoginRes.Content.ReadFromJsonAsync<LoginResponseDto>();

        using var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth!.Token);

        // Act 1: Create
        var createRes = await adminClient.PostAsJsonAsync("/api/appliances", new CreateApplianceDto("Admin Test Appliance", "Living Room", false, 100));
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createRes.Content.ReadFromJsonAsync<ApplianceDto>();
        created.Should().NotBeNull();

        // Act 2: Toggle
        var toggleRes = await adminClient.PatchAsync($"/api/appliances/{created!.Id}/toggle", null);
        toggleRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act 3: Delete
        var deleteRes = await adminClient.DeleteAsync($"/api/appliances/{created.Id}");
        deleteRes.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task MultiTenantDataIsolation_Tenant1AndTenant2ShouldHaveDistinctAppliances()
    {
        // Arrange 1: Tenant 1 (HomeOwner)
        var t1Login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto("user@smarthome.io", "User@123"));
        var t1Auth = await t1Login.Content.ReadFromJsonAsync<LoginResponseDto>();

        using var t1Client = _factory.CreateClient();
        t1Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", t1Auth!.Token);

        // Arrange 2: Tenant 2 (Guest on Demo Home 2)
        var t2Login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto("guest@smarthome.io", "Guest@123"));
        var t2Auth = await t2Login.Content.ReadFromJsonAsync<LoginResponseDto>();

        using var t2Client = _factory.CreateClient();
        t2Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", t2Auth!.Token);

        // Act
        var t1Appliances = await t1Client.GetFromJsonAsync<List<ApplianceDto>>("/api/appliances");
        var t2Appliances = await t2Client.GetFromJsonAsync<List<ApplianceDto>>("/api/appliances");

        // Assert
        t1Appliances.Should().NotBeNull();
        t2Appliances.Should().NotBeNull();

        // Tenant 1 has living room TV, refrigerator, etc.
        t1Appliances!.Should().Contain(a => a.Name.Contains("OLED TV"));

        // Tenant 2 has studio appliances
        t2Appliances!.Should().Contain(a => a.Name.Contains("Studio"));

        // Ensure distinct collections without leakage
        t2Appliances!.Should().NotContain(a => a.Name.Contains("OLED TV"));
    }
}
