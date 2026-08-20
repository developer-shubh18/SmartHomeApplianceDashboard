using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SmartHome.Application.DTOs;
using SmartHome.Application.Exceptions;
using SmartHome.Application.Interfaces;
using SmartHome.Application.Services;
using SmartHome.Domain.Entities;

namespace SmartHome.UnitTests.Services;

[TestFixture]
public class TelemetryServiceTests
{
    private Mock<ITelemetryRepository> _mockTelemetryRepo = null!;
    private Mock<IApplianceRepository> _mockApplianceRepo = null!;
    private Mock<ICacheService> _mockCacheService = null!;
    private Mock<ICurrentUserContext> _mockUserContext = null!;
    private Mock<ILogger<TelemetryService>> _mockLogger = null!;
    private TelemetryService _service = null!;

    [SetUp]
    public void Setup()
    {
        _mockTelemetryRepo = new Mock<ITelemetryRepository>();
        _mockApplianceRepo = new Mock<IApplianceRepository>();
        _mockCacheService = new Mock<ICacheService>();
        _mockUserContext = new Mock<ICurrentUserContext>();
        _mockLogger = new Mock<ILogger<TelemetryService>>();

        _mockUserContext.Setup(c => c.TenantId).Returns(1);

        _service = new TelemetryService(
            _mockTelemetryRepo.Object,
            _mockApplianceRepo.Object,
            _mockCacheService.Object,
            _mockLogger.Object,
            _mockUserContext.Object);
    }

    [Test]
    public async Task GetApplianceHistoryAsync_WhenFound_ShouldReturnMappedHistoryDto()
    {
        // Arrange
        var appliance = new Appliance("Smart TV", "Living Room", true, 140, tenantId: 1) { Id = 1 };
        var sampleTelemetry = new List<DeviceTelemetry>
        {
            new(1, 138, 230.1, 0.6, tenantId: 1, recordedAt: DateTime.UtcNow.AddMinutes(-30)),
            new(1, 142, 229.8, 0.62, tenantId: 1, recordedAt: DateTime.UtcNow.AddMinutes(-10))
        };

        _mockApplianceRepo.Setup(r => r.GetByIdAsync(1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appliance);
        _mockTelemetryRepo.Setup(r => r.GetHistoryAsync(1, "24h", 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sampleTelemetry);

        // Act
        var result = await _service.GetApplianceHistoryAsync(1, "24h");

        // Assert
        result.Should().NotBeNull();
        result.ApplianceId.Should().Be(1);
        result.ApplianceName.Should().Be("Smart TV");
        result.DataPoints.Should().HaveCount(2);
        result.DataPoints[0].Watts.Should().Be(138);

        _mockCacheService.Verify(c => c.SetAsync(
            It.Is<string>(k => k.Contains("telemetry_history")),
            It.IsAny<ApplianceTelemetryHistoryDto>(),
            It.IsAny<TimeSpan?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void GetApplianceHistoryAsync_WhenApplianceNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _mockApplianceRepo.Setup(r => r.GetByIdAsync(999, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appliance?)null);

        // Act & Assert
        Assert.ThrowsAsync<NotFoundException>(async () => await _service.GetApplianceHistoryAsync(999, "24h"));
    }

    [Test]
    public async Task GetHouseholdEnergyAnalyticsAsync_ShouldReturnCalculatedAnalytics()
    {
        // Arrange
        var expectedAnalytics = new EnergyAnalyticsDto(
            TotalKWhToday: 4.25,
            EstimatedCostToday: 0.64,
            TotalKWhThisMonth: 121.1,
            EstimatedCostThisMonth: 18.17,
            PeakWattsToday: 2150,
            PeakWattsTime: DateTime.UtcNow.AddHours(-2),
            CarbonFootprintKg: 1.64,
            UtilityRatePerKWh: 0.15
        );

        _mockTelemetryRepo.Setup(r => r.GetHouseholdAnalyticsAsync(1, 0.15, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedAnalytics);

        // Act
        var result = await _service.GetHouseholdEnergyAnalyticsAsync();

        // Assert
        result.Should().NotBeNull();
        result.TotalKWhToday.Should().Be(4.25);
        result.EstimatedCostToday.Should().Be(0.64);
        result.UtilityRatePerKWh.Should().Be(0.15);

        _mockCacheService.Verify(c => c.SetAsync(
            It.Is<string>(k => k.Contains("energy_analytics")),
            It.IsAny<EnergyAnalyticsDto>(),
            It.IsAny<TimeSpan?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
