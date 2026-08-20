using System.IdentityModel.Tokens.Jwt;
using FluentAssertions;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using SmartHome.Domain.Entities;
using SmartHome.Domain.Enums;
using SmartHome.Infrastructure.Security;

namespace SmartHome.UnitTests.Security;

[TestFixture]
public class JwtTokenServiceTests
{
    private JwtTokenService _jwtService = null!;

    [SetUp]
    public void Setup()
    {
        var options = Options.Create(new JwtOptions
        {
            SecretKey = "SmartHomeTestSecretKey_Minimum32CharsLongForTesting!",
            Issuer = "SmartHome.TestApi",
            Audience = "SmartHome.TestClients",
            ExpiryMinutes = 60
        });

        _jwtService = new JwtTokenService(options);
    }

    [Test]
    public void GenerateToken_WithValidUser_ShouldCreateValidJwtTokenWithClaims()
    {
        // Arrange
        var user = new User(1, "admin@smarthome.io", "hash", "System Admin", UserRole.Admin, tenantId: 1);

        // Act
        var tokenString = _jwtService.GenerateToken(user, out var expiresAt);

        // Assert
        tokenString.Should().NotBeNullOrWhiteSpace();
        expiresAt.Should().BeAfter(DateTime.UtcNow);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(tokenString);

        jwt.Subject.Should().Be("1");
        jwt.Claims.Should().Contain(c => c.Type == "email" && c.Value == "admin@smarthome.io");
        jwt.Claims.Should().Contain(c => c.Type == "role" && c.Value == "Admin");
        jwt.Claims.Should().Contain(c => c.Type == "tenant_id" && c.Value == "1");
        jwt.Issuer.Should().Be("SmartHome.TestApi");
    }
}
