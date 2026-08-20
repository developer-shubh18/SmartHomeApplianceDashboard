-- 002_SeedData.sql
-- Seed initial rooms and default appliances if empty

IF NOT EXISTS (SELECT 1 FROM dbo.Rooms)
BEGIN
    INSERT INTO dbo.Rooms (Name) VALUES
        (N'Living Room'),
        (N'Bedroom'),
        (N'Kitchen'),
        (N'Laundry'),
        (N'Home Office');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Appliances)
BEGIN
    DECLARE @LivingRoomId INT = (SELECT Id FROM dbo.Rooms WHERE Name = N'Living Room');
    DECLARE @BedRoomId    INT = (SELECT Id FROM dbo.Rooms WHERE Name = N'Bedroom');
    DECLARE @KitchenId    INT = (SELECT Id FROM dbo.Rooms WHERE Name = N'Kitchen');
    DECLARE @LaundryId    INT = (SELECT Id FROM dbo.Rooms WHERE Name = N'Laundry');
    DECLARE @OfficeId     INT = (SELECT Id FROM dbo.Rooms WHERE Name = N'Home Office');

    INSERT INTO dbo.Appliances (Name, RoomId, IsOn, PowerWatts) VALUES
        (N'Smart OLED TV 65"',       @LivingRoomId, 1, 140),
        (N'Living Room Soundbar',    @LivingRoomId, 1, 45),
        (N'Inverter Air Conditioner', @BedRoomId,    0, 1200),
        (N'Smart Refrigerator',      @KitchenId,    1, 180),
        (N'Induction Cooktop',       @KitchenId,    0, 2200),
        (N'Front-Load Washing Machine', @LaundryId, 0, 500),
        (N'Workstation PC & Dual 4K', @OfficeId,    1, 350);
END;
