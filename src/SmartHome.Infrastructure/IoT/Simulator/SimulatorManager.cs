using SmartHome.Application.DTOs;

namespace SmartHome.Infrastructure.IoT.Simulator;

public class SimulatorManager
{
    private readonly object _lock = new();
    private bool _isRunning = true; // Auto-enabled by default for interactive live telemetry demo
    private int _intervalMs = 3000;
    private int _simulatedActiveDeviceCount = 0;
    private DateTime? _lastTickAt;

    public bool IsRunning
    {
        get { lock (_lock) return _isRunning; }
        set { lock (_lock) _isRunning = value; }
    }

    public int IntervalMs
    {
        get { lock (_lock) return _intervalMs; }
        set { lock (_lock) _intervalMs = Math.Clamp(value, 500, 30000); }
    }

    public void UpdateStatus(int activeCount)
    {
        lock (_lock)
        {
            _simulatedActiveDeviceCount = activeCount;
            _lastTickAt = DateTime.UtcNow;
        }
    }

    public SimulatorStatusDto GetStatus()
    {
        lock (_lock)
        {
            return new SimulatorStatusDto(
                _isRunning,
                _intervalMs,
                _simulatedActiveDeviceCount,
                _lastTickAt
            );
        }
    }
}
