using SmartHome.Application.DTOs;
using SmartHome.Application.Exceptions;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;
using SmartHome.Domain.Enums;
using SmartHome.Infrastructure.Security;

namespace SmartHome.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly ITokenService _tokenService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly List<User> _users;

    public AuthService(ITokenService tokenService, ICurrentUserContext currentUserContext)
    {
        _tokenService = tokenService;
        _currentUserContext = currentUserContext;

        // Pre-configured presentation demo accounts
        _users = new List<User>
        {
            new(1, "admin@smarthome.io", PasswordHasher.HashPassword("Admin@123"), "System Administrator", UserRole.Admin, tenantId: 1),
            new(2, "user@smarthome.io",  PasswordHasher.HashPassword("User@123"),  "Home Owner (Household 1)", UserRole.HomeOwner, tenantId: 1),
            new(3, "guest@smarthome.io", PasswordHasher.HashPassword("Guest@123"), "Guest Visitor (Household 2)", UserRole.Guest, tenantId: 2)
        };
    }

    public Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationException("Email/Password", "Email and password are required.");
        }

        var user = _users.FirstOrDefault(u => u.Email.Equals(request.Email.Trim(), StringComparison.OrdinalIgnoreCase));
        if (user is null || !PasswordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new ValidationException("Authentication", "Invalid email or password.");
        }

        var token = _tokenService.GenerateToken(user, out var expiresAt);

        var response = new LoginResponseDto(
            token,
            user.Email,
            user.FullName,
            user.Role.ToString(),
            user.TenantId,
            expiresAt
        );

        return Task.FromResult(response);
    }

    public Task<UserProfileDto> GetCurrentUserProfileAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUserContext.IsAuthenticated || !_currentUserContext.UserId.HasValue)
        {
            throw new NotFoundException("User", "Anonymous");
        }

        var user = _users.FirstOrDefault(u => u.Id == _currentUserContext.UserId.Value);
        if (user is null)
        {
            throw new NotFoundException("User", _currentUserContext.UserId.Value);
        }

        var profile = new UserProfileDto(
            user.Id,
            user.Email,
            user.FullName,
            user.Role.ToString(),
            user.TenantId
        );

        return Task.FromResult(profile);
    }
}
