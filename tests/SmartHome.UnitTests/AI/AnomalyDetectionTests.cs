using FluentAssertions;
using NUnit.Framework;
using SmartHome.Application.DTOs;
using SmartHome.Domain.Enums;
using SmartHome.Infrastructure.AI;

namespace SmartHome.UnitTests.AI;

[TestFixture]
public class AnomalyDetectionTests
{
    [Test]
    public void DetectAnomaly_WhenWattsExceeds180PercentOfNominal_ShouldDetectCriticalOverload()
    {
        // Arrange: 100W nominal device drawing 280W
        var telemetry = new DeviceTelemetryDto(1, "Living Room Lamp", "Living Room", 280, 230.0, 1.2, true, DateTime.UtcNow);

        // Act
        var anomaly = AnomalyDetectionEngine.DetectAnomaly(telemetry, expectedNominalWatts: 100, tenantId: 1);

        // Assert
        anomaly.Should().NotBeNull();
        anomaly!.Type.Should().Be(AnomalyType.Overload);
        anomaly.Severity.Should().Be(AnomalySeverity.Critical);
        anomaly.DetectedWatts.Should().Be(280);
    }

    [Test]
    public void DetectAnomaly_WhenWattsExceeds140Percent_ShouldDetectHighPowerSpike()
    {
        // Arrange: 1000W nominal AC drawing 1500W
        var telemetry = new DeviceTelemetryDto(2, "AC Unit", "Bedroom", 1500, 230.0, 6.5, true, DateTime.UtcNow);

        // Act
        var anomaly = AnomalyDetectionEngine.DetectAnomaly(telemetry, expectedNominalWatts: 1000, tenantId: 1);

        // Assert
        anomaly.Should().NotBeNull();
        anomaly!.Type.Should().Be(AnomalyType.PowerSpike);
        anomaly.Severity.Should().Be(AnomalySeverity.High);
    }

    [Test]
    public void DetectAnomaly_WhenOffDeviceDrawsPower_ShouldDetectPhantomLoad()
    {
        // Arrange: Standby device consuming 45W
        var telemetry = new DeviceTelemetryDto(3, "TV Standby", "Living Room", 45, 230.0, 0.2, false, DateTime.UtcNow);

        // Act
        var anomaly = AnomalyDetectionEngine.DetectAnomaly(telemetry, expectedNominalWatts: 140, tenantId: 1);

        // Assert
        anomaly.Should().NotBeNull();
        anomaly!.Type.Should().Be(AnomalyType.PhantomLoad);
        anomaly.Severity.Should().Be(AnomalySeverity.Low);
    }

    [Test]
    public void DetectAnomaly_WhenNormalPowerDraw_ShouldReturnNull()
    {
        // Arrange: Normal 100W device drawing 98W
        var telemetry = new DeviceTelemetryDto(4, "Normal Bulb", "Kitchen", 98, 230.0, 0.42, true, DateTime.UtcNow);

        // Act
        var anomaly = AnomalyDetectionEngine.DetectAnomaly(telemetry, expectedNominalWatts: 100, tenantId: 1);

        // Assert
        anomaly.Should().BeNull();
    }
}
