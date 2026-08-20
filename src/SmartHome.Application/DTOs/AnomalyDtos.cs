namespace SmartHome.Application.DTOs;

public record AnomalyDto(
    int Id,
    int TenantId,
    int ApplianceId,
    string ApplianceName,
    string AnomalyType,
    string Severity,
    int DetectedWatts,
    int ExpectedWatts,
    DateTime Timestamp,
    string Message,
    bool IsResolved,
    DateTime? ResolvedAt
);

public record ResolveAnomalyRequestDto(
    int AnomalyId,
    string? ResolutionNote
);
