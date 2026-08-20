using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using SmartHome.Application.DTOs;
using SmartHome.Application.Exceptions;
using SmartHome.Application.Interfaces;
using SmartHome.Infrastructure.Security;
using SmartHome.Infrastructure.Services;

namespace SmartHome.UnitTests.Security;

[TestFixture]
public class AuthServiceTests
{
    private AuthService _authService = null!;
    private Mock<ICurrentUserContext> _mockUserContext = null!;

    [SetUp]
    public void Setup()
    {
        var jwtOptions = Options.Create(new JwtOptions
        {
            SecretKey = "SmartHomeTestSecretKey_Minimum32CharsLongForTesting!",
            Issuer = "SmartHome.TestApi",
            Audience = "SmartHome.TestClients",
            ExpiryMinutes = 60
        });

        var tokenService = new JwtTokenService(jwtOptions);
        _mockUserContext = new Mock<ICurrentUserContext>();

        _authService = new AuthService(tokenService, _mockUserContext.Object);
    }

    [TestCase("admin@smarthome.io", "Admin@123", "Admin", 1)]
    [TestCase("user@smarthome.io",  "User@123",  "HomeOwner", 1)]
    [TestCase("guest@smarthome.io", "Guest@123", "Guest", 2)]
    public async Task LoginAsync_WithValidCredentials_ShouldReturnLoginResponse(
        string email, string password, string expectedRole, int expectedTenant)
    {
        // Arrange
        var request = new LoginRequestDto(email, password);

        // Act
        var response = await _authService.LoginAsync(request);

        // Assert
        response.Should().NotBeNull();
        response.Token.Should().NotBeNullOrWhiteSpace();
        response.Role.Should().Be(expectedRole);
        response.TenantId.Should().Be(expectedTenant);
        response.Email.Should().Be(email);
    }

    [Test]
    public void LoginAsync_WithInvalidPassword_ShouldThrowValidationException()
    {
        // Arrange
        var request = new LoginRequestDto("admin@smarthome.io", "WrongPassword!");

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(async () => await _authService.LoginAsync(request));
    }

    [Test]
    public void LoginAsync_WithUnknownEmail_ShouldThrowValidationException()
    {
        // Arrange
        var request = new LoginRequestDto("unknown@example.com", "Password123");

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(async () => await _authService.LoginAsync(request));
    }
}
