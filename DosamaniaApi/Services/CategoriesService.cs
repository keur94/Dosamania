using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class CategoriesService : ICategoriesService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CategoriesService(
        ICategoryRepository categoryRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<List<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetAllWithProductsAsync(cancellationToken);
        return categories.Select(c => c.ToDto()).ToList();
    }

    public async Task<CategoryDto?> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, includeProducts: true, cancellationToken);
        return category?.ToDto();
    }

    public async Task<ServiceResult<CategoryDto>> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ServiceResult<CategoryDto>.Failure("Category name is required");
        }

        var category = new Category
        {
            Name = request.Name.Trim(),
            SortOrder = request.SortOrder
        };

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<CategoryDto>.Success(category.ToDto(activeProductCount: 0));
    }

    public async Task<ServiceResult<CategoryDto>> UpdateCategoryAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, includeProducts: false, cancellationToken);
        if (category == null)
        {
            return ServiceResult<CategoryDto>.NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ServiceResult<CategoryDto>.Failure("Category name is required");
        }

        category.Name = request.Name.Trim();
        category.SortOrder = request.SortOrder;

        await _categoryRepository.UpdateAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var productCount = await _productRepository.CountActiveByCategoryIdAsync(id, cancellationToken);

        return ServiceResult<CategoryDto>.Success(category.ToDto(activeProductCount: productCount));
    }

    public async Task<ServiceResult> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, includeProducts: false, cancellationToken);
        if (category == null)
        {
            return ServiceResult.NotFound();
        }

        var hasProducts = await _productRepository.AnyByCategoryIdAsync(id, cancellationToken);
        if (hasProducts)
        {
            return ServiceResult.Failure("Cannot delete category with associated dishes. Please reassign or delete the dishes first.");
        }

        await _categoryRepository.DeleteAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }
}
