using SmartHome.Domain.Enums;

namespace SmartHome.Domain.Entities;

public class ApplianceAnomaly
{
    public int Id { get; set; }
    public int TenantId { get; set; } = 1;
    public int ApplianceId { get; set; }
    public string ApplianceName { get; set; } = string.Empty;
    public AnomalyType Type { get; set; } = AnomalyType.PowerSpike;
    public AnomalySeverity Severity { get; set; } = AnomalySeverity.Medium;
    public int DetectedWatts { get; set; }
    public int ExpectedWatts { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Message { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public ApplianceAnomaly() { }

    public ApplianceAnomaly(
        int applianceId,
        string applianceName,
        AnomalyType type,
        AnomalySeverity severity,
        int detectedWatts,
        int expectedWatts,
        string message,
        int tenantId = 1)
    {
        ApplianceId = applianceId;
        ApplianceName = applianceName;
        Type = type;
        Severity = severity;
        DetectedWatts = detectedWatts;
        ExpectedWatts = expectedWatts;
        Message = message;
        TenantId = tenantId > 0 ? tenantId : 1;
        Timestamp = DateTime.UtcNow;
        IsResolved = false;
    }

    public void Resolve()
    {
        IsResolved = true;
        ResolvedAt = DateTime.UtcNow;
    }
}
