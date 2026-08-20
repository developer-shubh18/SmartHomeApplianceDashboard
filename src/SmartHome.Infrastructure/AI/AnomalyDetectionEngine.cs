using SmartHome.Application.DTOs;
using SmartHome.Domain.Entities;
using SmartHome.Domain.Enums;

namespace SmartHome.Infrastructure.AI;

public static class AnomalyDetectionEngine
{
    public static ApplianceAnomaly? DetectAnomaly(DeviceTelemetryDto telemetry, int expectedNominalWatts, int tenantId = 1)
    {
        if (expectedNominalWatts <= 0)
        {
            expectedNominalWatts = 100;
        }

        // 1. Critical Overload Detection (draws > 2500W or > 180% of nominal)
        if (telemetry.Watts >= 2500 || telemetry.Watts >= (expectedNominalWatts * 1.8))
        {
            return new ApplianceAnomaly(
                telemetry.ApplianceId,
                telemetry.ApplianceName,
                AnomalyType.Overload,
                AnomalySeverity.Critical,
                telemetry.Watts,
                expectedNominalWatts,
                $"Critical electrical overload detected on '{telemetry.ApplianceName}'. Drawing {telemetry.Watts}W against {expectedNominalWatts}W nominal rating.",
                tenantId
            );
        }

        // 2. Power Spike Detection (draws > 140% of nominal)
        if (telemetry.Watts >= (expectedNominalWatts * 1.4))
        {
            return new ApplianceAnomaly(
                telemetry.ApplianceId,
                telemetry.ApplianceName,
                AnomalyType.PowerSpike,
                AnomalySeverity.High,
                telemetry.Watts,
                expectedNominalWatts,
                $"Unusual power spike on '{telemetry.ApplianceName}'. Current draw: {telemetry.Watts}W (Expected: ~{expectedNominalWatts}W).",
                tenantId
            );
        }

        // 3. Phantom Power Load (Device in standby/off but drawing excessive wattage)
        if (!telemetry.IsOn && telemetry.Watts > 25)
        {
            return new ApplianceAnomaly(
                telemetry.ApplianceId,
                telemetry.ApplianceName,
                AnomalyType.PhantomLoad,
                AnomalySeverity.Low,
                telemetry.Watts,
                0,
                $"Standby phantom power drain detected on '{telemetry.ApplianceName}'. Consuming {telemetry.Watts}W while in standby/OFF mode.",
                tenantId
            );
        }

        return null;
    }
}
