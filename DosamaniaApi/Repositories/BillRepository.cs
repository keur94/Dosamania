using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;

namespace DosamaniaApi.Repositories;

public class BillRepository : IBillRepository
{
    private readonly DosamaniaDbContext _db;

    public BillRepository(DosamaniaDbContext db)
    {
        _db = db;
    }

    public Task<List<Bill>> GetAllWithDetailsAsync(DateTime? start = null, DateTime? end = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Bills
            .Include(b => b.Order).ThenInclude(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .Include(b => b.DiningTable)
            .AsQueryable();

        if (start.HasValue && end.HasValue)
        {
            query = query.Where(b => b.CreatedAt >= start.Value && b.CreatedAt < end.Value);
        }

        return query
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Bill>> GetByDateRangeAsync(DateTime start, DateTime end, bool includeOrderAndTable = false, CancellationToken cancellationToken = default)
    {
        IQueryable<Bill> query = _db.Bills;
        if (includeOrderAndTable)
        {
            query = query
                .Include(b => b.Order)
                .Include(b => b.DiningTable);
        }

        return query
            .Where(b => b.CreatedAt >= start && b.CreatedAt < end)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Bill>> GetForCleanupAsync(DateTime? start = null, DateTime? end = null, IEnumerable<int>? orderIds = null, CancellationToken cancellationToken = default)
    {
        if (start.HasValue && end.HasValue)
        {
            var ids = orderIds?.ToList() ?? [];
            return _db.Bills
                .Where(b => (b.CreatedAt >= start.Value && b.CreatedAt < end.Value) || ids.Contains(b.OrderId))
                .ToListAsync(cancellationToken);
        }

        return _db.Bills.ToListAsync(cancellationToken);
    }

    public Task<Bill?> GetByIdAsync(int id, bool includeFullOrderDetails = false, CancellationToken cancellationToken = default)
    {
        IQueryable<Bill> query = _db.Bills
            .Include(b => b.DiningTable);

        if (includeFullOrderDetails)
        {
            query = query
                .Include(b => b.Order).ThenInclude(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category);
        }
        else
        {
            query = query.Include(b => b.Order);
        }

        return query.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public Task<Bill?> GetByIdWithOrderItemsAsync(int id, CancellationToken cancellationToken = default)
    {
        return _db.Bills
            .Include(b => b.Order).ThenInclude(o => o.OrderItems)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public Task<bool> ExistsForOrderAsync(int orderId, CancellationToken cancellationToken = default)
    {
        return _db.Bills.AnyAsync(b => b.OrderId == orderId, cancellationToken);
    }

    public Task<List<Bill>> GetStaleUnpaidDiningBillsAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default)
    {
        return _db.Bills
            .Include(b => b.Order).ThenInclude(o => o.OrderItems)
            .Where(b => b.DiningTableId != null && !b.IsPaid && b.CreatedAt <= cutoffUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<List<int>> GetRemainingTableIdsAsync(IEnumerable<int> excludedBillIds, CancellationToken cancellationToken = default)
    {
        var excluded = excludedBillIds.ToHashSet();
        return _db.Bills
            .Where(b => b.DiningTableId != null && !excluded.Contains(b.Id))
            .Select(b => b.DiningTableId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(Bill bill, CancellationToken cancellationToken = default)
    {
        _db.Bills.Add(bill);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Bill bill, CancellationToken cancellationToken = default)
    {
        _db.Bills.Update(bill);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Bill bill, CancellationToken cancellationToken = default)
    {
        _db.Bills.Remove(bill);
        return Task.CompletedTask;
    }

    public Task DeleteRangeAsync(IEnumerable<Bill> bills, CancellationToken cancellationToken = default)
    {
        _db.Bills.RemoveRange(bills);
        return Task.CompletedTask;
    }
}
