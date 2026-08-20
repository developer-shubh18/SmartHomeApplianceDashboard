namespace SmartHome.Application.DTOs;

public record LoginRequestDto(
    string Email,
    string Password
);

public record LoginResponseDto(
    string Token,
    string Email,
    string FullName,
    string Role,
    int TenantId,
    DateTime ExpiresAt
);

public record UserProfileDto(
    int Id,
    string Email,
    string FullName,
    string Role,
    int TenantId
);
