using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;

namespace DosamaniaApi.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly DosamaniaDbContext _db;

    public CategoryRepository(DosamaniaDbContext db)
    {
        _db = db;
    }

    public Task<List<Category>> GetAllWithProductsAsync(CancellationToken cancellationToken = default)
    {
        return _db.Categories
            .Include(c => c.Products)
            .OrderBy(c => c.SortOrder)
            .ToListAsync(cancellationToken);
    }

    public Task<Category?> GetByIdAsync(int id, bool includeProducts = false, CancellationToken cancellationToken = default)
    {
        IQueryable<Category> query = _db.Categories;
        if (includeProducts)
        {
            query = query.Include(c => c.Products);
        }

        return query.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        _db.Categories.Add(category);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Category category, CancellationToken cancellationToken = default)
    {
        _db.Categories.Update(category);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Category category, CancellationToken cancellationToken = default)
    {
        _db.Categories.Remove(category);
        return Task.CompletedTask;
    }
}
