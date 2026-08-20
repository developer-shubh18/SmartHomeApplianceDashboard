namespace SmartHome.Application.DTOs;

public record ApplianceDto(
    int Id,
    string Name,
    int RoomId,
    string Room,
    bool IsOn,
    int PowerWatts,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record CreateApplianceDto(
    string Name,
    string Room,
    bool IsOn,
    int PowerWatts
);

public record UpdateApplianceDto(
    int Id,
    string Name,
    string Room,
    bool IsOn,
    int PowerWatts
);

public record RoomPowerDto(
    string Room,
    int TotalWatts,
    int ActiveDeviceCount,
    int TotalDeviceCount
);

public record DashboardStatsDto(
    int TotalDevices,
    int ActiveDevices,
    int TotalActivePowerWatts,
    IReadOnlyList<RoomPowerDto> RoomPowerBreakdown
);

public record RoomDto(
    int Id,
    string Name,
    DateTime CreatedAt
);
