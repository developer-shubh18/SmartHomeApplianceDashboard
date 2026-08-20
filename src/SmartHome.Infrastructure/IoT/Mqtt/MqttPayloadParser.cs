using System.Text.Json;
using SmartHome.Application.DTOs;

namespace SmartHome.Infrastructure.IoT.Mqtt;

public static class MqttPayloadParser
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static bool TryParseTelemetry(string json, out DeviceTelemetryDto? telemetry, out string? error)
    {
        telemetry = null;
        error = null;

        if (string.IsNullOrWhiteSpace(json))
        {
            error = "Payload cannot be empty.";
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("applianceId", out var idProp) || !idProp.TryGetInt32(out var applianceId) || applianceId <= 0)
            {
                error = "A valid positive 'applianceId' integer property is required.";
                return false;
            }

            var name = root.TryGetProperty("applianceName", out var nameProp) ? nameProp.GetString() ?? $"Device #{applianceId}" : $"Device #{applianceId}";
            var room = root.TryGetProperty("room", out var roomProp) ? roomProp.GetString() ?? "General" : "General";

            var watts = root.TryGetProperty("watts", out var wattsProp) && wattsProp.TryGetInt32(out var w) ? w : 0;
            if (watts < 0 || watts > 50000)
            {
                error = "Power 'watts' must be between 0 and 50,000 W.";
                return false;
            }

            var voltage = root.TryGetProperty("voltage", out var vProp) && vProp.TryGetDouble(out var v) ? v : 230.0;
            var currentAmps = root.TryGetProperty("currentAmps", out var aProp) && aProp.TryGetDouble(out var a) ? a : (voltage > 0 ? watts / voltage : 0.0);
            var isOn = root.TryGetProperty("isOn", out var onProp) ? onProp.GetBoolean() : watts > 0;

            var timestamp = root.TryGetProperty("timestamp", out var tsProp) && tsProp.TryGetDateTime(out var dt)
                ? dt.ToUniversalTime()
                : DateTime.UtcNow;

            telemetry = new DeviceTelemetryDto(
                applianceId,
                name,
                room,
                watts,
                Math.Round(voltage, 1),
                Math.Round(currentAmps, 2),
                isOn,
                timestamp
            );

            return true;
        }
        catch (JsonException ex)
        {
            error = $"Invalid JSON payload: {ex.Message}";
            return false;
        }
    }
}
