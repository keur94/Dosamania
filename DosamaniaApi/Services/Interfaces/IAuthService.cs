using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Handles authentication and current-user identity workflows.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Validates user credentials and issues a JWT login response.
    /// </summary>
    /// <param name="request">The login credentials payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the login response or an error message and failure reason.</returns>
    Task<ServiceResult<LoginResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the active profile for the currently authenticated user.
    /// </summary>
    /// <param name="userId">The authenticated user's identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing user details, or unauthorized/not-found failure if inactive or missing.</returns>
    Task<ServiceResult<UserDetailDto>> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);
}
