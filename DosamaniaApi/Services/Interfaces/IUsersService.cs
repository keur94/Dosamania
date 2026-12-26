using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Provides administrative management operations for application users.
/// </summary>
public interface IUsersService
{
    /// <summary>
    /// Retrieves all user accounts ordered by identifier.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of user detail DTOs.</returns>
    Task<List<UserDetailDto>> GetUsersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a single user account by identifier.
    /// </summary>
    /// <param name="id">The user identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the user detail DTO, or not found.</returns>
    Task<ServiceResult<UserDetailDto>> GetUserByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new user account after validating username uniqueness and role rules.
    /// </summary>
    /// <param name="dto">The user creation payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the newly created user detail DTO.</returns>
    Task<ServiceResult<UserDetailDto>> CreateUserAsync(CreateUserDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing user account while enforcing last-active-SuperAdmin protections.
    /// </summary>
    /// <param name="id">The user identifier to update.</param>
    /// <param name="dto">The user update payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated user detail DTO.</returns>
    Task<ServiceResult<UserDetailDto>> UpdateUserAsync(int id, UpdateUserDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a user account while preventing deletion of the sole SuperAdmin.
    /// </summary>
    /// <param name="id">The user identifier to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the deleted username message payload.</returns>
    Task<ServiceResult<string>> DeleteUserAsync(int id, CancellationToken cancellationToken = default);
}
