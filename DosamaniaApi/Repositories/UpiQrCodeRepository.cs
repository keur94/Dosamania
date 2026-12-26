using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;

namespace DosamaniaApi.Repositories;

public class UpiQrCodeRepository : IUpiQrCodeRepository
{
    private readonly DosamaniaDbContext _db;

    public UpiQrCodeRepository(DosamaniaDbContext db)
    {
        _db = db;
    }

    public Task<List<UpiQrCode>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _db.UpiQrCodes
            .OrderByDescending(q => q.IsSelected)
            .ThenByDescending(q => q.IsActive)
            .ThenBy(q => q.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<UpiQrCode?> GetSelectedActiveAsync(CancellationToken cancellationToken = default)
    {
        return _db.UpiQrCodes
            .Where(q => q.IsActive && q.IsSelected)
            .OrderByDescending(q => q.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<UpiQrCode?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.UpiQrCodes.FindAsync([id], cancellationToken);
    }

    public Task<bool> NameExistsAsync(string name, int? excludingId = null, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLower();
        var query = _db.UpiQrCodes.Where(q => q.Name.ToLower() == normalized);
        if (excludingId.HasValue)
        {
            query = query.Where(q => q.Id != excludingId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public Task<bool> HasSelectedActiveAsync(CancellationToken cancellationToken = default)
    {
        return _db.UpiQrCodes.AnyAsync(q => q.IsActive && q.IsSelected, cancellationToken);
    }

    public Task<List<UpiQrCode>> GetSelectedAsync(int? excludingId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.UpiQrCodes.Where(q => q.IsSelected);
        if (excludingId.HasValue)
        {
            query = query.Where(q => q.Id != excludingId.Value);
        }

        return query.ToListAsync(cancellationToken);
    }

    public Task AddAsync(UpiQrCode qrCode, CancellationToken cancellationToken = default)
    {
        _db.UpiQrCodes.Add(qrCode);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(UpiQrCode qrCode, CancellationToken cancellationToken = default)
    {
        _db.UpiQrCodes.Update(qrCode);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(UpiQrCode qrCode, CancellationToken cancellationToken = default)
    {
        _db.UpiQrCodes.Remove(qrCode);
        return Task.CompletedTask;
    }
}
