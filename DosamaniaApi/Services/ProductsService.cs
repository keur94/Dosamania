using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;

namespace DosamaniaApi.Services;

public class ProductsService : IProductsService
{
    private readonly DosamaniaDbContext _db;
    private readonly ICategoriesService _categoriesService;

    public ProductsService(DosamaniaDbContext db, ICategoriesService categoriesService)
    {
        _db = db;
        _categoriesService = categoriesService;
    }

    public async Task<List<ProductDto>> GetAllProductsAsync(int? categoryId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        var products = await query
            .OrderBy(p => p.Category.SortOrder)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        return products.Select(p => p.ToDto()).ToList();
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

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

        var category = await _db.Categories.FindAsync(new object[] { request.CategoryId }, cancellationToken);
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

        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);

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
        var product = await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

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

        var category = await _db.Categories.FindAsync(new object[] { request.CategoryId }, cancellationToken);
        if (category == null)
        {
            return ServiceResult<ProductDto>.Failure("Invalid category selected");
        }

        product.Name = request.Name.Trim();
        product.Price = request.Price;
        product.CategoryId = request.CategoryId;
        product.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
        product.IsActive = request.IsActive;

        await _db.SaveChangesAsync(cancellationToken);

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
        var product = await _db.Products.FindAsync(new object[] { id }, cancellationToken);
        if (product == null)
        {
            return ServiceResult.NotFound();
        }

        product.IsActive = false;
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<List<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _categoriesService.GetAllCategoriesAsync(cancellationToken);
    }
}
