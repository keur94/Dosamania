using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services;

public interface ICategoriesService
{
    Task<List<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default);
    Task<CategoryDto?> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<CategoryDto>> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<CategoryDto>> UpdateCategoryAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default);
}
