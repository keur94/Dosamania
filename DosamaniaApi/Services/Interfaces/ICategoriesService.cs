using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Provides business operations for menu categories.
/// </summary>
public interface ICategoriesService
{
    /// <summary>
    /// Retrieves all menu categories ordered by sort order with active product counts.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of category DTOs.</returns>
    Task<List<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a single category by its identifier.
    /// </summary>
    /// <param name="id">The category identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The category DTO, or <c>null</c> if not found.</returns>
    Task<CategoryDto?> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new menu category.
    /// </summary>
    /// <param name="request">The category creation payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the created category DTO.</returns>
    Task<ServiceResult<CategoryDto>> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing menu category.
    /// </summary>
    /// <param name="id">The category identifier.</param>
    /// <param name="request">The category update payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated category DTO.</returns>
    Task<ServiceResult<CategoryDto>> UpdateCategoryAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a category if no products are associated with it.
    /// </summary>
    /// <param name="id">The category identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result indicating success or failure.</returns>
    Task<ServiceResult> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default);
}
