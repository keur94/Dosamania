using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class ProductsService : IProductsService
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ICategoriesService _categoriesService;
    private readonly IUnitOfWork _unitOfWork;

    public ProductsService(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        ICategoriesService categoriesService,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _categoriesService = categoriesService;
        _unitOfWork = unitOfWork;
    }

    public async Task<List<ProductDto>> GetAllProductsAsync(int? categoryId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.GetAllAsync(categoryId, includeInactive, cancellationToken);
        return products.Select(p => p.ToDto()).ToList();
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, includeCategory: true, cancellationToken);
        return product?.ToDto();
    }

    public async Task<ServiceResult<ProductDto>> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ServiceResult<ProductDto>.Failure("Dish name is required");
        }

        if (request.Price <= 0)
        {
            return ServiceResult<ProductDto>.Failure("Price must be greater than zero");
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, includeProducts: false, cancellationToken);
        if (category == null)
        {
            return ServiceResult<ProductDto>.Failure("Invalid category selected");
        }

        var product = new Product
        {
            Name = request.Name.Trim(),
            Price = request.Price,
            CategoryId = request.CategoryId,
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim(),
            IsActive = true
        };

        await _productRepository.AddAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProductDto>.Success(new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            CategoryId = product.CategoryId,
            CategoryName = category.Name,
            ImageUrl = product.ImageUrl,
            IsActive = product.IsActive
        });
    }

    public async Task<ServiceResult<ProductDto>> UpdateProductAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, includeCategory: true, cancellationToken);
        if (product == null)
        {
            return ServiceResult<ProductDto>.NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ServiceResult<ProductDto>.Failure("Dish name is required");
        }

        if (request.Price <= 0)
        {
            return ServiceResult<ProductDto>.Failure("Price must be greater than zero");
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, includeProducts: false, cancellationToken);
        if (category == null)
        {
            return ServiceResult<ProductDto>.Failure("Invalid category selected");
        }

        product.Name = request.Name.Trim();
        product.Price = request.Price;
        product.CategoryId = request.CategoryId;
        product.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
        product.IsActive = request.IsActive;

        await _productRepository.UpdateAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProductDto>.Success(new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            CategoryId = product.CategoryId,
            CategoryName = category.Name,
            ImageUrl = product.ImageUrl,
            IsActive = product.IsActive
        });
    }

    public async Task<ServiceResult> DeleteProductAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, includeCategory: false, cancellationToken);
        if (product == null)
        {
            return ServiceResult.NotFound();
        }

        product.IsActive = false;
        await _productRepository.UpdateAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<List<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _categoriesService.GetAllCategoriesAsync(cancellationToken);
    }
}
