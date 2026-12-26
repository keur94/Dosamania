using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.Models;

namespace DosamaniaApi.Services;

public class TableCleanupService : ITableCleanupService
{
    private readonly DosamaniaDbContext _db;
    private readonly ILogger<TableCleanupService> _logger;
    private readonly IPosRealtimeNotifier _notifier;

    public TableCleanupService(DosamaniaDbContext db, ILogger<TableCleanupService> logger, IPosRealtimeNotifier notifier)
    {
        _db = db;
        _logger = logger;
        _notifier = notifier;
    }

    public async Task<int> ReleaseStaleUnbilledTablesAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddHours(-10);
        int cleanedCount = 0;
        var affectedTableIds = new HashSet<int>();

        // 1. Find all dining table orders that have not been billed/paid within the last 10 hours
        var candidateOrders = await _db.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.Bill)
            .Include(o => o.DiningTable)
            .Where(o => o.DiningTableId != null &&
                        (o.Status == "Open" || o.Status == "Completed") &&
                        (o.Bill == null || !o.Bill.IsPaid))
            .ToListAsync(cancellationToken);

        var staleOrders = candidateOrders.Where(o =>
        {
            var lastItemTime = o.OrderItems.Any() ? o.OrderItems.Max(oi => oi.CreatedAt) : o.CreatedAt;
            var lastActivity = o.UpdatedAt.HasValue && o.UpdatedAt.Value > lastItemTime
                ? o.UpdatedAt.Value
                : lastItemTime;

            return lastActivity <= cutoff;
        }).ToList();

        foreach (var order in staleOrders)
        {
            if (order.DiningTableId.HasValue)
            {
                affectedTableIds.Add(order.DiningTableId.Value);
            }

            // Remove any unpaid bill attached to this stale order
            if (order.Bill != null && !order.Bill.IsPaid)
            {
                _db.Bills.Remove(order.Bill);
            }

            // Remove items and order
            _db.OrderItems.RemoveRange(order.OrderItems);
            _db.Orders.Remove(order);
            cleanedCount++;
        }

        // 2. Find any orphan unpaid bills for dining tables older than 10 hours
        var staleUnpaidBills = await _db.Bills
            .Include(b => b.Order).ThenInclude(o => o.OrderItems)
            .Where(b => b.DiningTableId != null && !b.IsPaid && b.CreatedAt <= cutoff)
            .ToListAsync(cancellationToken);

        foreach (var bill in staleUnpaidBills)
        {
            if (bill.DiningTableId.HasValue)
            {
                affectedTableIds.Add(bill.DiningTableId.Value);
            }

            if (bill.Order != null && (bill.Order.Bill == null || !bill.Order.Bill.IsPaid))
            {
                _db.OrderItems.RemoveRange(bill.Order.OrderItems);
                _db.Orders.Remove(bill.Order);
            }

            _db.Bills.Remove(bill);
            cleanedCount++;
        }

        // 3. Reset affected dining tables and any occupied tables without valid active orders to Free
        var allTables = await _db.DiningTables.ToListAsync(cancellationToken);
        foreach (var table in allTables)
        {
            if (affectedTableIds.Contains(table.Id) ||
                (table.Status != "Free" && table.Status != "Closed") ||
                (table.Name.Contains("(Reopened") && table.Status != "Closed"))
            {
                bool hasActiveOrder = await _db.Orders
                    .AnyAsync(o => o.DiningTableId == table.Id &&
                                   o.Status == "Open" &&
                                   (o.UpdatedAt ?? o.CreatedAt) > cutoff,
                              cancellationToken);

                if (!hasActiveOrder)
                {
                    var targetStatus = table.Name.Contains("(Reopened") ? "Closed" : "Free";
                    if (table.Status != targetStatus)
                    {
                        table.Status = targetStatus;
                        affectedTableIds.Add(table.Id);
                    }
                }
            }
        }

        if (cleanedCount > 0 || affectedTableIds.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Auto-released {CleanedCount} stale unbilled orders/bills older than 10 hours. Freed tables: {TableIds}",
                cleanedCount, string.Join(", ", affectedTableIds));
            await _notifier.NotifyAsync("TablesAutoReleased", cancellationToken: cancellationToken);
        }

        return cleanedCount;
    }
}
