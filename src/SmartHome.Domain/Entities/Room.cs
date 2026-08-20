namespace SmartHome.Domain.Entities;

public class Room
{
    public int Id { get; set; }
    public int TenantId { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Room() { }

    public Room(int id, string name, int tenantId = 1)
    {
        Id = id;
        Name = name;
        TenantId = tenantId > 0 ? tenantId : 1;
        CreatedAt = DateTime.UtcNow;
    }

    public Room(string name, int tenantId = 1)
    {
        Name = name;
        TenantId = tenantId > 0 ? tenantId : 1;
        CreatedAt = DateTime.UtcNow;
    }
}
