using DosamaniaApi.Models;

namespace DosamaniaApi.Services;

public interface IJwtTokenService
{
    string GenerateToken(User user, out DateTime expiresAt);
}
