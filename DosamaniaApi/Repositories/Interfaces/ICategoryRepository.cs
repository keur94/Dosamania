using DosamaniaApi.Models;

namespace DosamaniaApi.Repositories.Interfaces;

/// <summary>
/// Encapsulates database access for menu categories.
/// </summary>
public interface ICategoryRepository
{
    /// <summary>
    /// Retrieves all categories ordered by <see cref="Category.SortOrder"/> including their products.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of categories with associated products.</returns>
    Task<List<Category>> GetAllWithProductsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a category by its unique identifier, optionally including its products.
    /// </summary>
    /// <param name="id">The category identifier.</param>
    /// <param name="includeProducts">Whether to eagerly load the category's products.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching category, or <c>null</c> if not found.</returns>
    Task<Category?> GetByIdAsync(int id, bool includeProducts = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new category to the data context.
    /// </summary>
    /// <param name="category">The category entity to add.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task AddAsync(Category category, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a category entity for update.
    /// </summary>
    /// <param name="category">The category entity to update.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task UpdateAsync(Category category, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a category entity for deletion.
    /// </summary>
    /// <param name="category">The category entity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteAsync(Category category, CancellationToken cancellationToken = default);
}
