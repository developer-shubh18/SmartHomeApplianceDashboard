using FluentAssertions;
using NUnit.Framework;
using SmartHome.Infrastructure.IoT.Mqtt;

namespace SmartHome.UnitTests.IoT;

[TestFixture]
public class MqttPayloadParserTests
{
    [Test]
    public void TryParseTelemetry_WithValidFullJson_ShouldReturnPopulatedDto()
    {
        // Arrange
        const string json = """
            {
                "applianceId": 3,
                "applianceName": "Air Conditioner",
                "room": "Bedroom",
                "watts": 1450,
                "voltage": 231.5,
                "currentAmps": 6.26,
                "isOn": true,
                "timestamp": "2026-08-21T10:00:00Z"
            }
            """;

        // Act
        var success = MqttPayloadParser.TryParseTelemetry(json, out var telemetry, out var error);

        // Assert
        success.Should().BeTrue();
        error.Should().BeNull();
        telemetry.Should().NotBeNull();
        telemetry!.ApplianceId.Should().Be(3);
        telemetry.ApplianceName.Should().Be("Air Conditioner");
        telemetry.Room.Should().Be("Bedroom");
        telemetry.Watts.Should().Be(1450);
        telemetry.Voltage.Should().Be(231.5);
        telemetry.CurrentAmps.Should().Be(6.26);
        telemetry.IsOn.Should().BeTrue();
        telemetry.Timestamp.Should().Be(DateTime.Parse("2026-08-21T10:00:00Z").ToUniversalTime());
    }

    [Test]
    public void TryParseTelemetry_WithMinimalJson_ShouldApplySensibleDefaults()
    {
        // Arrange
        const string json = """{"applianceId": 2, "watts": 180}""";

        // Act
        var success = MqttPayloadParser.TryParseTelemetry(json, out var telemetry, out var error);

        // Assert
        success.Should().BeTrue();
        telemetry.Should().NotBeNull();
        telemetry!.ApplianceId.Should().Be(2);
        telemetry.Watts.Should().Be(180);
        telemetry.Voltage.Should().Be(230.0);
        telemetry.IsOn.Should().BeTrue();
        telemetry.Room.Should().Be("General");
    }

    [TestCase("", "Payload cannot be empty.")]
    [TestCase("   ", "Payload cannot be empty.")]
    [TestCase("not json", "Invalid JSON payload")]
    [TestCase("{}", "A valid positive 'applianceId' integer property is required.")]
    [TestCase("{\"applianceId\": -1}", "A valid positive 'applianceId' integer property is required.")]
    [TestCase("{\"applianceId\": 1, \"watts\": -50}", "Power 'watts' must be between 0 and 50,000 W.")]
    public void TryParseTelemetry_WithInvalidPayloads_ShouldFailWithError(string json, string expectedErrorSubstr)
    {
        // Act
        var success = MqttPayloadParser.TryParseTelemetry(json, out var telemetry, out var error);

        // Assert
        success.Should().BeFalse();
        telemetry.Should().BeNull();
        error.Should().NotBeNull();
        error.Should().Contain(expectedErrorSubstr);
    }
}
