using DosamaniaApi.Models;

namespace DosamaniaApi.Repositories.Interfaces;

/// <summary>
/// Encapsulates database access for menu products.
/// </summary>
public interface IProductRepository
{
    /// <summary>
    /// Retrieves products filtered by category and active status, including their categories.
    /// </summary>
    /// <param name="categoryId">Optional category identifier filter.</param>
    /// <param name="includeInactive">Whether inactive products should be included.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching products ordered by category sort order and identifier.</returns>
    Task<List<Product>> GetAllAsync(int? categoryId = null, bool includeInactive = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a product by its unique identifier, optionally including its category.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="includeCategory">Whether to eagerly load the product's category.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching product, or <c>null</c> if not found.</returns>
    Task<Product?> GetByIdAsync(int id, bool includeCategory = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a dictionary of products with their categories for the specified identifiers.
    /// </summary>
    /// <param name="productIds">The product identifiers to load.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A dictionary keyed by product identifier.</returns>
    Task<Dictionary<int, Product>> GetByIdsMapAsync(IEnumerable<int> productIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether any product belongs to the specified category.
    /// </summary>
    /// <param name="categoryId">The category identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns><c>true</c> if at least one product references the category; otherwise, <c>false</c>.</returns>
    Task<bool> AnyByCategoryIdAsync(int categoryId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts active products belonging to the specified category.
    /// </summary>
    /// <param name="categoryId">The category identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The count of active products in the category.</returns>
    Task<int> CountActiveByCategoryIdAsync(int categoryId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new product to the data context.
    /// </summary>
    /// <param name="product">The product entity to add.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task AddAsync(Product product, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a product entity for update.
    /// </summary>
    /// <param name="product">The product entity to update.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task UpdateAsync(Product product, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a product entity for deletion.
    /// </summary>
    /// <param name="product">The product entity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteAsync(Product product, CancellationToken cancellationToken = default);
}
