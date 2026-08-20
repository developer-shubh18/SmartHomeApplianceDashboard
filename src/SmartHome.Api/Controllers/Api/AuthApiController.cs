using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Controllers.Api;

/// <summary>
/// Authentication & Identity API for JWT token issuance and user profile retrieval.
/// Base Route: /api/auth
/// </summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthApiController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthApiController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Authenticates a user and returns a signed JWT Bearer token with Role and Tenant claims.
    /// Demo Accounts:
    /// • admin@smarthome.io / Admin@123 (Admin, Tenant 1)
    /// • user@smarthome.io / User@123 (HomeOwner, Tenant 1)
    /// • guest@smarthome.io / Guest@123 (Guest, Tenant 2)
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        var response = await _authService.LoginAsync(request, cancellationToken);
        return Ok(response);
    }

    /// <summary>
    /// Retrieves current authenticated user profile and permissions from JWT claims.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUserProfile(CancellationToken cancellationToken)
    {
        var profile = await _authService.GetCurrentUserProfileAsync(cancellationToken);
        return Ok(profile);
    }
}
