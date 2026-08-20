using SmartHome.Application.DTOs;

namespace SmartHome.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetCurrentUserProfileAsync(CancellationToken cancellationToken = default);
}
