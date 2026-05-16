-- ============================================================
-- Appliance Dashboard - MS SQL Schema & CRUD Queries
-- ============================================================

-- 1. DATABASE
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'ApplianceDashboard')
    CREATE DATABASE ApplianceDashboard;
GO
USE ApplianceDashboard;
GO

-- 2. TABLES

-- Rooms lookup table (1-to-many with Appliances)
CREATE TABLE IF NOT EXISTS Rooms (
    Id   INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE
);

-- Appliances table
CREATE TABLE IF NOT EXISTS Appliances (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Name        NVARCHAR(150)  NOT NULL,
    RoomId      INT            NOT NULL REFERENCES Rooms(Id) ON DELETE CASCADE,
    IsOn        BIT            NOT NULL DEFAULT 0,
    PowerWatts  INT            NOT NULL CHECK (PowerWatts BETWEEN 1 AND 10000),
    CreatedAt   DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt   DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);

-- Audit log table (tracks every toggle / update)
CREATE TABLE IF NOT EXISTS ApplianceAuditLog (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    ApplianceId  INT           NOT NULL REFERENCES Appliances(Id) ON DELETE CASCADE,
    Action       NVARCHAR(50)  NOT NULL,   -- 'CREATED','UPDATED','DELETED','TOGGLED'
    ChangedAt    DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

-- 3. SEED DATA
INSERT INTO Rooms (Name) VALUES ('Living Room'),('Bedroom'),('Kitchen'),('Laundry');

INSERT INTO Appliances (Name, RoomId, IsOn, PowerWatts) VALUES
    ('Smart TV',        1, 1, 120),
    ('Air Conditioner', 2, 0, 1500),
    ('Refrigerator',    3, 1, 200),
    ('Washing Machine', 4, 0, 500);

-- 4. CRUD QUERIES (used by ADO.NET repository)

-- READ ALL (join with Rooms)
-- SELECT a.Id, a.Name, r.Name AS Room, a.IsOn, a.PowerWatts
-- FROM Appliances a INNER JOIN Rooms r ON a.RoomId = r.Id;

-- READ BY ID
-- SELECT a.Id, a.Name, r.Name AS Room, a.IsOn, a.PowerWatts
-- FROM Appliances a INNER JOIN Rooms r ON a.RoomId = r.Id
-- WHERE a.Id = @Id;

-- CREATE
-- INSERT INTO Appliances (Name, RoomId, IsOn, PowerWatts)
-- VALUES (@Name, @RoomId, @IsOn, @PowerWatts);
-- SELECT SCOPE_IDENTITY();

-- UPDATE
-- UPDATE Appliances SET Name=@Name, RoomId=@RoomId, IsOn=@IsOn,
--   PowerWatts=@PowerWatts, UpdatedAt=GETUTCDATE()
-- WHERE Id=@Id;

-- DELETE
-- DELETE FROM Appliances WHERE Id=@Id;

-- TOGGLE
-- UPDATE Appliances SET IsOn = ~IsOn, UpdatedAt=GETUTCDATE() WHERE Id=@Id;

-- AGGREGATE - total active power
-- SELECT SUM(PowerWatts) FROM Appliances WHERE IsOn=1;
