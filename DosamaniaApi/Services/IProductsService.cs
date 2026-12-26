using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services;

public interface IProductsService
{
    Task<List<ProductDto>> GetAllProductsAsync(int? categoryId, bool includeInactive, CancellationToken cancellationToken = default);
    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> UpdateProductAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteProductAsync(int id, CancellationToken cancellationToken = default);
    Task<List<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
}
