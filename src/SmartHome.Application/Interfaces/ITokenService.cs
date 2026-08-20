using SmartHome.Domain.Entities;

namespace SmartHome.Application.Interfaces;

public interface ITokenService
{
    string GenerateToken(User user, out DateTime expiresAt);
}
