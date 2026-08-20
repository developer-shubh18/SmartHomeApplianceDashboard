-- 001_InitialSchema.sql
-- Create core tables: Rooms, Appliances, ApplianceAuditLog with Multi-Tenancy

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Rooms' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.Rooms (
        Id        INT IDENTITY(1,1) PRIMARY KEY,
        TenantId  INT NOT NULL DEFAULT 1,
        Name      NVARCHAR(100) NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_Rooms_Tenant_Name UNIQUE (TenantId, Name)
    );
    CREATE NONCLUSTERED INDEX IX_Rooms_TenantId ON dbo.Rooms(TenantId);
END;

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Appliances' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.Appliances (
        Id          INT IDENTITY(1,1) PRIMARY KEY,
        TenantId    INT NOT NULL DEFAULT 1,
        Name        NVARCHAR(150) NOT NULL,
        RoomId      INT NOT NULL CONSTRAINT FK_Appliances_Rooms REFERENCES dbo.Rooms(Id) ON DELETE CASCADE,
        IsOn        BIT NOT NULL DEFAULT 0,
        PowerWatts  INT NOT NULL CONSTRAINT CHK_Appliances_PowerWatts CHECK (PowerWatts BETWEEN 1 AND 10000),
        CreatedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );

    CREATE NONCLUSTERED INDEX IX_Appliances_TenantId ON dbo.Appliances(TenantId);
    CREATE NONCLUSTERED INDEX IX_Appliances_RoomId ON dbo.Appliances(RoomId);
    CREATE NONCLUSTERED INDEX IX_Appliances_IsOn ON dbo.Appliances(IsOn) INCLUDE (PowerWatts);
END;

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ApplianceAuditLog' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.ApplianceAuditLog (
        Id           INT IDENTITY(1,1) PRIMARY KEY,
        TenantId     INT NOT NULL DEFAULT 1,
        ApplianceId  INT NOT NULL,
        Action       NVARCHAR(50) NOT NULL,
        ChangedAt    DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        Details      NVARCHAR(500) NULL
    );

    CREATE NONCLUSTERED INDEX IX_AuditLog_TenantId ON dbo.ApplianceAuditLog(TenantId);
    CREATE NONCLUSTERED INDEX IX_AuditLog_ApplianceId ON dbo.ApplianceAuditLog(ApplianceId);
    CREATE NONCLUSTERED INDEX IX_AuditLog_ChangedAt ON dbo.ApplianceAuditLog(ChangedAt DESC);
END;
