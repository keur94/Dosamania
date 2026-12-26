using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;

namespace DosamaniaApi.Services;

public class CategoriesService : ICategoriesService
{
    private readonly DosamaniaDbContext _db;

    public CategoriesService(DosamaniaDbContext db)
    {
        _db = db;
    }

    public async Task<List<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _db.Categories
            .OrderBy(c => c.SortOrder)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                SortOrder = c.SortOrder,
                ProductCount = c.Products.Count(p => p.IsActive)
            })
            .ToListAsync(cancellationToken);

        return categories;
    }

    public async Task<CategoryDto?> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _db.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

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

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<CategoryDto>.Success(new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            SortOrder = category.SortOrder,
            ProductCount = 0
        });
    }

    public async Task<ServiceResult<CategoryDto>> UpdateCategoryAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _db.Categories.FindAsync(new object[] { id }, cancellationToken);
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

        await _db.SaveChangesAsync(cancellationToken);

        var productCount = await _db.Products
            .CountAsync(p => p.CategoryId == id && p.IsActive, cancellationToken);

        return ServiceResult<CategoryDto>.Success(new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            SortOrder = category.SortOrder,
            ProductCount = productCount
        });
    }

    public async Task<ServiceResult> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _db.Categories.FindAsync(new object[] { id }, cancellationToken);
        if (category == null)
        {
            return ServiceResult.NotFound();
        }

        var hasProducts = await _db.Products.AnyAsync(p => p.CategoryId == id, cancellationToken);
        if (hasProducts)
        {
            return ServiceResult.Failure("Cannot delete category with associated dishes. Please reassign or delete the dishes first.");
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }
}
