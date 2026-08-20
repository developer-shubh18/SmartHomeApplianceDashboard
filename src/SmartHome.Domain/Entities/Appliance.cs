using SmartHome.Domain.Exceptions;

namespace SmartHome.Domain.Entities;

public class Appliance
{
    public int Id { get; set; }
    public int TenantId { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public int RoomId { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public bool IsOn { get; set; }
    public int PowerWatts { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Appliance() { }

    public Appliance(string name, string roomName, bool isOn, int powerWatts, int roomId = 0, int tenantId = 1)
    {
        TenantId = tenantId > 0 ? tenantId : 1;
        SetName(name);
        SetRoom(roomName, roomId);
        SetPowerWatts(powerWatts);
        IsOn = isOn;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Toggle()
    {
        IsOn = !IsOn;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(string name, string roomName, bool isOn, int powerWatts, int roomId = 0)
    {
        SetName(name);
        SetRoom(roomName, roomId);
        SetPowerWatts(powerWatts);
        IsOn = isOn;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Appliance name cannot be empty.");
        Name = name.Trim();
    }

    public void SetRoom(string roomName, int roomId = 0)
    {
        if (string.IsNullOrWhiteSpace(roomName))
            throw new DomainException("Room name cannot be empty.");
        RoomName = roomName.Trim();
        if (roomId > 0)
            RoomId = roomId;
    }

    public void SetPowerWatts(int powerWatts)
    {
        if (powerWatts <= 0 || powerWatts > 10000)
            throw new DomainException("Power consumption must be between 1 and 10,000 Watts.");
        PowerWatts = powerWatts;
    }
}
