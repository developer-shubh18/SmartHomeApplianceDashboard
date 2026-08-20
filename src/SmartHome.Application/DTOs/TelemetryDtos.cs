namespace SmartHome.Application.DTOs;

public record DeviceTelemetryDto(
    int ApplianceId,
    string ApplianceName,
    string Room,
    int Watts,
    double Voltage,
    double CurrentAmps,
    bool IsOn,
    DateTime Timestamp
);

public record SimulatorStatusDto(
    bool IsRunning,
    int IntervalMs,
    int SimulatedActiveDeviceCount,
    DateTime? LastTickAt
);

public record SimulatorControlRequest(
    bool Enable,
    int? IntervalMs
);
