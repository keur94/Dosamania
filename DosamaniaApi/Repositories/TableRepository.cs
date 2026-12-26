using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.DTOs;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;

namespace DosamaniaApi.Repositories;

public class TableRepository : ITableRepository
{
    private readonly DosamaniaDbContext _db;

    public TableRepository(DosamaniaDbContext db)
    {
        _db = db;
    }

    public Task<List<TableDto>> GetActiveTableSummariesAsync(CancellationToken cancellationToken = default)
    {
        return _db.DiningTables
            .Where(t => t.Status != "Closed" &&
                        (!t.Name.Contains("(Reopened") || t.Orders.Any(o => o.Status == "Open")))
            .OrderBy(t => t.Id)
            .Select(t => new TableDto
            {
                Id = t.Id,
                Name = t.Name,
                Status = t.Status,
                ActiveOrderId = t.Orders
                    .Where(o => o.Status == "Open")
                    .Select(o => (int?)o.Id)
                    .FirstOrDefault(),
                ActiveItemCount = t.Orders
                    .Where(o => o.Status == "Open")
                    .SelectMany(o => o.OrderItems)
                    .Sum(oi => oi.Quantity),
                ActiveTotal = t.Orders
                    .Where(o => o.Status == "Open")
                    .SelectMany(o => o.OrderItems)
                    .Sum(oi => oi.Quantity * oi.UnitPrice),
                StartedAt = t.Orders
                    .Where(o => o.Status == "Open")
                    .SelectMany(o => o.OrderItems)
                    .OrderBy(oi => oi.CreatedAt)
                    .Select(oi => (DateTime?)oi.CreatedAt)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
    }

    public Task<List<DiningTable>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _db.DiningTables.ToListAsync(cancellationToken);
    }

    public async Task<DiningTable?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.DiningTables.FindAsync([id], cancellationToken);
    }

    public Task<DiningTable?> GetBaseByNameAsync(string baseName, CancellationToken cancellationToken = default)
    {
        return _db.DiningTables
            .FirstOrDefaultAsync(t => t.Name == baseName && !t.Name.Contains("(Reopened"), cancellationToken);
    }

    public Task<DiningTable?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return _db.DiningTables.FirstOrDefaultAsync(t => t.Name == name, cancellationToken);
    }

    public Task AddAsync(DiningTable table, CancellationToken cancellationToken = default)
    {
        _db.DiningTables.Add(table);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(DiningTable table, CancellationToken cancellationToken = default)
    {
        _db.DiningTables.Update(table);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(DiningTable table, CancellationToken cancellationToken = default)
    {
        _db.DiningTables.Remove(table);
        return Task.CompletedTask;
    }

    public Task DeleteRangeAsync(IEnumerable<DiningTable> tables, CancellationToken cancellationToken = default)
    {
        _db.DiningTables.RemoveRange(tables);
        return Task.CompletedTask;
    }
}
