using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;

namespace SmartHome.Infrastructure.IoT.Simulator;

public class DeviceSimulatorWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly SimulatorManager _simulatorManager;
    private readonly IRealtimeNotifier _notifier;
    private readonly ILogger<DeviceSimulatorWorker> _logger;
    private readonly Random _random = new();

    public DeviceSimulatorWorker(
        IServiceProvider serviceProvider,
        SimulatorManager simulatorManager,
        IRealtimeNotifier notifier,
        ILogger<DeviceSimulatorWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _simulatorManager = simulatorManager;
        _notifier = notifier;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("IoT Device Telemetry Simulator background service started.");

        // Initial brief warm up delay
        await Task.Delay(2000, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_simulatorManager.IsRunning)
                {
                    using var scope = _serviceProvider.CreateScope();
                    var repository = scope.ServiceProvider.GetRequiredService<IApplianceRepository>();

                    var allAppliances = await repository.GetAllAsync(tenantId: null, cancellationToken: stoppingToken);
                    var activeAppliances = allAppliances.Where(a => a.IsOn).ToList();

                    _simulatorManager.UpdateStatus(activeAppliances.Count);

                    var telemetryList = new List<DeviceTelemetryDto>();

                    foreach (var appliance in activeAppliances)
                    {
                        // Generate realistic ±5% to ±10% dynamic fluctuations
                        var variancePercent = (_random.NextDouble() * 0.16) - 0.08; // -8% to +8%
                        var simulatedWatts = (int)Math.Max(5, Math.Round(appliance.PowerWatts * (1.0 + variancePercent)));
                        var simulatedVoltage = Math.Round(228.0 + (_random.NextDouble() * 4.0), 1); // 228.0V - 232.0V
                        var simulatedCurrent = Math.Round(simulatedWatts / simulatedVoltage, 2);

                        var telemetry = new DeviceTelemetryDto(
                            appliance.Id,
                            appliance.Name,
                            appliance.RoomName,
                            simulatedWatts,
                            simulatedVoltage,
                            simulatedCurrent,
                            true,
                            DateTime.UtcNow
                        );

                        telemetryList.Add(telemetry);

                        // Broadcast individual appliance telemetry
                        await _notifier.NotifyTelemetryReceivedAsync(telemetry, stoppingToken);
                    }

                    if (telemetryList.Count > 0)
                    {
                        var totalSimulatedWatts = telemetryList.Sum(t => t.Watts);
                        var roomBreakdown = allAppliances
                            .GroupBy(a => string.IsNullOrWhiteSpace(a.RoomName) ? "General" : a.RoomName)
                            .Select(g =>
                            {
                                var activeInRoom = telemetryList.Where(t => t.Room.Equals(g.Key, StringComparison.OrdinalIgnoreCase)).ToList();
                                return new RoomPowerDto(
                                    g.Key,
                                    activeInRoom.Sum(t => t.Watts),
                                    activeInRoom.Count,
                                    g.Count()
                                );
                            })
                            .OrderByDescending(r => r.TotalWatts)
                            .ToList();

                        var liveStats = new DashboardStatsDto(
                            allAppliances.Count,
                            activeAppliances.Count,
                            totalSimulatedWatts,
                            roomBreakdown
                        );

                        // Broadcast aggregated live stats update
                        await _notifier.NotifyStatsChangedAsync(liveStats, stoppingToken);

                        // Persist telemetry batch to repository
                        var telemetryRepo = scope.ServiceProvider.GetService<ITelemetryRepository>();
                        if (telemetryRepo != null)
                        {
                            var entities = telemetryList.Select(t => new DeviceTelemetry(
                                t.ApplianceId,
                                t.Watts,
                                t.Voltage,
                                t.CurrentAmps,
                                tenantId: 1,
                                t.Timestamp
                            ));
                            await telemetryRepo.RecordBatchAsync(entities, stoppingToken);
                        }

                        // Process real-time anomaly detection & automation rules
                        var anomalyService = scope.ServiceProvider.GetService<IAnomalyService>();
                        var automationService = scope.ServiceProvider.GetService<IAutomationService>();

                        foreach (var item in telemetryList)
                        {
                            if (anomalyService != null)
                            {
                                await anomalyService.ProcessTelemetryForAnomaliesAsync(item, stoppingToken);
                            }

                            if (automationService != null)
                            {
                                await automationService.EvaluateRulesAsync(item, stoppingToken);
                            }
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error in IoT Device Simulator Worker tick.");
            }

            var delayMs = _simulatorManager.IntervalMs;
            await Task.Delay(delayMs, stoppingToken);
        }
    }
}
