using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;

namespace DosamaniaApi.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly DosamaniaDbContext _db;

    public ProductRepository(DosamaniaDbContext db)
    {
        _db = db;
    }

    public Task<List<Product>> GetAllAsync(int? categoryId = null, bool includeInactive = false, CancellationToken cancellationToken = default)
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

        return query
            .OrderBy(p => p.Category.SortOrder)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Product?> GetByIdAsync(int id, bool includeCategory = false, CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = _db.Products;
        if (includeCategory)
        {
            query = query.Include(p => p.Category);
        }

        return query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public Task<Dictionary<int, Product>> GetByIdsMapAsync(IEnumerable<int> productIds, CancellationToken cancellationToken = default)
    {
        var ids = productIds.Distinct().ToList();
        return _db.Products
            .Include(p => p.Category)
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
    }

    public Task<bool> AnyByCategoryIdAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return _db.Products.AnyAsync(p => p.CategoryId == categoryId, cancellationToken);
    }

    public Task<int> CountActiveByCategoryIdAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return _db.Products.CountAsync(p => p.CategoryId == categoryId && p.IsActive, cancellationToken);
    }

    public Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        _db.Products.Add(product);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        _db.Products.Update(product);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Product product, CancellationToken cancellationToken = default)
    {
        _db.Products.Remove(product);
        return Task.CompletedTask;
    }
}
