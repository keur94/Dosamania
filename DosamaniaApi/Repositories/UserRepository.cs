using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;

namespace DosamaniaApi.Repositories;

public class UserRepository : IUserRepository
{
    private readonly DosamaniaDbContext _db;

    public UserRepository(DosamaniaDbContext db)
    {
        _db = db;
    }

    public Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _db.Users
            .OrderBy(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.Users.FindAsync([id], cancellationToken);
    }

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        var normalized = username.Trim().ToLower();
        return _db.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == normalized, cancellationToken);
    }

    public Task<bool> UsernameExistsAsync(string username, int? excludingUserId = null, CancellationToken cancellationToken = default)
    {
        var normalized = username.Trim().ToLower();
        var query = _db.Users.Where(u => u.Username.ToLower() == normalized);
        if (excludingUserId.HasValue)
        {
            query = query.Where(u => u.Id != excludingUserId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public Task<int> CountByRoleAsync(string role, bool activeOnly = false, int? excludingUserId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Users.Where(u => u.Role == role);
        if (activeOnly)
        {
            query = query.Where(u => u.IsActive);
        }

        if (excludingUserId.HasValue)
        {
            query = query.Where(u => u.Id != excludingUserId.Value);
        }

        return query.CountAsync(cancellationToken);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        _db.Users.Add(user);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        _db.Users.Update(user);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(User user, CancellationToken cancellationToken = default)
    {
        _db.Users.Remove(user);
        return Task.CompletedTask;
    }
}
