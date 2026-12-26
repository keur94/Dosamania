using DosamaniaApi.Models;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Generates signed JWT access tokens for authenticated users.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Issues a signed JWT for the supplied user.
    /// </summary>
    /// <param name="user">The authenticated user entity.</param>
    /// <param name="expiresAt">Outputs the UTC expiration timestamp of the issued token.</param>
    /// <returns>The serialized JWT token string.</returns>
    string GenerateToken(User user, out DateTime expiresAt);
}
