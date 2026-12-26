using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Provides business operations for menu products.
/// </summary>
public interface IProductsService
{
    /// <summary>
    /// Retrieves products optionally filtered by category and active status.
    /// </summary>
    /// <param name="categoryId">Optional category identifier filter.</param>
    /// <param name="includeInactive">Whether to include deactivated products.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of matching product DTOs.</returns>
    Task<List<ProductDto>> GetAllProductsAsync(int? categoryId, bool includeInactive, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a single product by identifier.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The product DTO, or <c>null</c> if not found.</returns>
    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new menu product after validating price and category existence.
    /// </summary>
    /// <param name="request">The product creation payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the created product DTO.</returns>
    Task<ServiceResult<ProductDto>> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing menu product.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="request">The product update payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated product DTO.</returns>
    Task<ServiceResult<ProductDto>> UpdateProductAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft-deletes a product by marking it inactive.
    /// </summary>
    /// <param name="id">The product identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result indicating success or not-found.</returns>
    Task<ServiceResult> DeleteProductAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all menu categories for product filtering and selection.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of category DTOs.</returns>
    Task<List<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
}
