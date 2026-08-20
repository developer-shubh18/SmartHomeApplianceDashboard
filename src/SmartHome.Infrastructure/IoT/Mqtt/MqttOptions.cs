namespace SmartHome.Infrastructure.IoT.Mqtt;

public class MqttOptions
{
    public const string SectionName = "Mqtt";

    public bool Enabled { get; set; } = false;
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1883;
    public string ClientId { get; set; } = "SmartHome_Api_IngestionWorker";
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string TelemetryTopic { get; set; } = "smarthome/devices/+/telemetry";
    public string CommandTopic { get; set; } = "smarthome/devices/+/command";
}
