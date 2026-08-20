namespace SmartHome.Application.Interfaces;

public interface ICurrentUserContext
{
    int? UserId { get; }
    string? Email { get; }
    string? Role { get; }
    int TenantId { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    bool IsHomeOwner { get; }
    bool IsGuest { get; }
}
