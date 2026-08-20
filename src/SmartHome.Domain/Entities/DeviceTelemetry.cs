namespace SmartHome.Domain.Entities;

public class DeviceTelemetry
{
    public long Id { get; set; }
    public int TenantId { get; set; } = 1;
    public int ApplianceId { get; set; }
    public int Watts { get; set; }
    public double Voltage { get; set; } = 230.0;
    public double CurrentAmps { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

    public DeviceTelemetry() { }

    public DeviceTelemetry(int applianceId, int watts, double voltage, double currentAmps, int tenantId = 1, DateTime? recordedAt = null)
    {
        ApplianceId = applianceId;
        Watts = watts;
        Voltage = voltage;
        CurrentAmps = currentAmps;
        TenantId = tenantId > 0 ? tenantId : 1;
        RecordedAt = recordedAt ?? DateTime.UtcNow;
    }
}
