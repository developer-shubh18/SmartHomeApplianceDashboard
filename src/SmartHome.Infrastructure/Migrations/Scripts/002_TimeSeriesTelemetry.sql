-- 002_TimeSeriesTelemetry.sql
-- High-throughput Time-Series Telemetry Table & Composite Indices

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DeviceTelemetry' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.DeviceTelemetry (
        Id           BIGINT IDENTITY(1,1) PRIMARY KEY,
        TenantId     INT NOT NULL DEFAULT 1,
        ApplianceId  INT NOT NULL CONSTRAINT FK_Telemetry_Appliances REFERENCES dbo.Appliances(Id) ON DELETE CASCADE,
        Watts        INT NOT NULL,
        Voltage      FLOAT NOT NULL DEFAULT 230.0,
        CurrentAmps  FLOAT NOT NULL DEFAULT 0.0,
        RecordedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );

    -- Composite analytical index for fast historical time-series queries
    CREATE NONCLUSTERED INDEX IX_DeviceTelemetry_Tenant_Appliance_Time 
    ON dbo.DeviceTelemetry (TenantId, ApplianceId, RecordedAt DESC)
    INCLUDE (Watts, Voltage, CurrentAmps);

    CREATE NONCLUSTERED INDEX IX_DeviceTelemetry_Tenant_Time
    ON dbo.DeviceTelemetry (TenantId, RecordedAt DESC)
    INCLUDE (Watts);
END;
