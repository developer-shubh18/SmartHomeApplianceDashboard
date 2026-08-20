using SmartHome.Domain.Enums;

namespace SmartHome.Domain.Entities;

public class ApplianceAuditLog
{
    public int Id { get; set; }
    public int TenantId { get; set; } = 1;
    public int ApplianceId { get; set; }
    public AuditAction Action { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public string? Details { get; set; }

    public ApplianceAuditLog() { }

    public ApplianceAuditLog(int applianceId, AuditAction action, string? details = null, int tenantId = 1)
    {
        ApplianceId = applianceId;
        Action = action;
        Details = details;
        TenantId = tenantId > 0 ? tenantId : 1;
        ChangedAt = DateTime.UtcNow;
    }
}
