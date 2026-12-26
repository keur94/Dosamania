using DosamaniaApi.Models;

namespace DosamaniaApi.Repositories.Interfaces;

/// <summary>
/// Encapsulates database access for application user accounts.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Retrieves all user accounts ordered by identifier.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of user entities.</returns>
    Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a user account by its unique identifier.
    /// </summary>
    /// <param name="id">The user identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching user, or <c>null</c> if not found.</returns>
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a user account by username (case-insensitive).
    /// </summary>
    /// <param name="username">The username to search for.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching user, or <c>null</c> if not found.</returns>
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a username is already in use, optionally excluding a specific user ID.
    /// </summary>
    /// <param name="username">The username to check.</param>
    /// <param name="excludingUserId">Optional user ID to exclude from the uniqueness check.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns><c>true</c> if the username already exists; otherwise, <c>false</c>.</returns>
    Task<bool> UsernameExistsAsync(string username, int? excludingUserId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts users assigned to a role, optionally filtering by active status and excluding a specific user ID.
    /// </summary>
    /// <param name="role">The role name to count.</param>
    /// <param name="activeOnly">Whether to count only active users.</param>
    /// <param name="excludingUserId">Optional user ID to exclude.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching user count.</returns>
    Task<int> CountByRoleAsync(string role, bool activeOnly = false, int? excludingUserId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new user account to the data context.
    /// </summary>
    /// <param name="user">The user entity to add.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task AddAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a user entity for update.
    /// </summary>
    /// <param name="user">The user entity to update.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a user entity for deletion.
    /// </summary>
    /// <param name="user">The user entity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteAsync(User user, CancellationToken cancellationToken = default);
}
