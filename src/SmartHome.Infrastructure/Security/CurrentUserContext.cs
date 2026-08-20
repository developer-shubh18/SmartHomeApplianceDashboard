using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Enums;

namespace SmartHome.Infrastructure.Security;

public class CurrentUserContext : ICurrentUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public int? UserId
    {
        get
        {
            var sub = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User?.FindFirst("sub")?.Value;
            return int.TryParse(sub, out var id) ? id : null;
        }
    }

    public string? Email => User?.FindFirst(ClaimTypes.Email)?.Value ?? User?.FindFirst("email")?.Value;

    public string? Role => User?.FindFirst(ClaimTypes.Role)?.Value ?? User?.FindFirst("role")?.Value;

    public int TenantId
    {
        get
        {
            // 1. Try claim 'tenant_id'
            var claim = User?.FindFirst("tenant_id")?.Value;
            if (int.TryParse(claim, out var tenantId) && tenantId > 0)
            {
                return tenantId;
            }

            // 2. Try header 'X-Tenant-Id'
            if (_httpContextAccessor.HttpContext?.Request.Headers.TryGetValue("X-Tenant-Id", out var headerVal) == true)
            {
                if (int.TryParse(headerVal.FirstOrDefault(), out var headerTenantId) && headerTenantId > 0)
                {
                    return headerTenantId;
                }
            }

            // 3. Default to Tenant 1
            return 1;
        }
    }

    public bool IsAdmin => string.Equals(Role, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase);
    public bool IsHomeOwner => string.Equals(Role, UserRole.HomeOwner.ToString(), StringComparison.OrdinalIgnoreCase);
    public bool IsGuest => string.Equals(Role, UserRole.Guest.ToString(), StringComparison.OrdinalIgnoreCase);
}
