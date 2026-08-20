using SmartHome.Domain.Enums;

namespace SmartHome.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.HomeOwner;
    public int TenantId { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User() { }

    public User(int id, string email, string passwordHash, string fullName, UserRole role, int tenantId)
    {
        Id = id;
        Email = email;
        PasswordHash = passwordHash;
        FullName = fullName;
        Role = role;
        TenantId = tenantId;
        CreatedAt = DateTime.UtcNow;
    }
}
