using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services;

public class MaintenanceService : IMaintenanceService
{
    private readonly DosamaniaDbContext _db;
    private readonly IPosRealtimeNotifier _notifier;

    public MaintenanceService(DosamaniaDbContext db, IPosRealtimeNotifier notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    public Task<ResetTransactionsResultDto> ResetTransactionsAsync(CancellationToken cancellationToken = default)
    {
        return ClearTransactionsAsync(start: null, end: null, cancellationToken);
    }

    public Task<ResetTransactionsResultDto> ResetTodayTransactionsAsync(string? date = null, CancellationToken cancellationToken = default)
    {
        var targetDate = (!string.IsNullOrWhiteSpace(date) && DateTime.TryParse(date, out var parsed))
            ? parsed.Date
            : DateTime.UtcNow.Date;

        return ClearTransactionsAsync(targetDate, targetDate.AddDays(1), cancellationToken);
    }

    private async Task<ResetTransactionsResultDto> ClearTransactionsAsync(DateTime? start, DateTime? end, CancellationToken cancellationToken)
    {
        var ordersQuery = _db.Orders.AsQueryable();
        var expensesQuery = _db.Expenses.AsQueryable();

        if (start.HasValue && end.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.CreatedAt >= start.Value && o.CreatedAt < end.Value);
            expensesQuery = expensesQuery.Where(e => e.Date >= start.Value && e.Date < end.Value);
        }

        var orders = await ordersQuery.ToListAsync(cancellationToken);
        var orderIds = orders.Select(o => o.Id).ToList();

        var bills = (start.HasValue && end.HasValue)
            ? await _db.Bills
                .Where(b => (b.CreatedAt >= start.Value && b.CreatedAt < end.Value) || orderIds.Contains(b.OrderId))
                .ToListAsync(cancellationToken)
            : await _db.Bills.ToListAsync(cancellationToken);

        var orderItems = (start.HasValue && end.HasValue)
            ? await _db.OrderItems.Where(oi => orderIds.Contains(oi.OrderId)).ToListAsync(cancellationToken)
            : await _db.OrderItems.ToListAsync(cancellationToken);

        var expenses = await expensesQuery.ToListAsync(cancellationToken);

        _db.Bills.RemoveRange(bills);
        _db.OrderItems.RemoveRange(orderItems);
        _db.Orders.RemoveRange(orders);
        _db.Expenses.RemoveRange(expenses);

        var removedOrderIds = orderIds.ToHashSet();
        var removedBillIds = bills.Select(b => b.Id).ToHashSet();

        var remainingReferencedTableIds = new HashSet<int>();
        var remainingOpenTableIds = new HashSet<int>();

        if (start.HasValue && end.HasValue)
        {
            var remainingOrderTables = await _db.Orders
                .Where(o => o.DiningTableId != null && !removedOrderIds.Contains(o.Id))
                .Select(o => new { TableId = o.DiningTableId!.Value, o.Status })
                .ToListAsync(cancellationToken);

            foreach (var entry in remainingOrderTables)
            {
                remainingReferencedTableIds.Add(entry.TableId);
                if (entry.Status == "Open")
                {
                    remainingOpenTableIds.Add(entry.TableId);
                }
            }

            var remainingBillTableIds = await _db.Bills
                .Where(b => b.DiningTableId != null && !removedBillIds.Contains(b.Id))
                .Select(b => b.DiningTableId!.Value)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (var tid in remainingBillTableIds)
            {
                remainingReferencedTableIds.Add(tid);
            }
        }

        var allTables = await _db.DiningTables.ToListAsync(cancellationToken);
        var extraTables = allTables
            .Where(t => (t.Id > 14 || t.Name.Contains("(Reopened")) && !remainingReferencedTableIds.Contains(t.Id))
            .ToList();
        _db.DiningTables.RemoveRange(extraTables);

        var extraTableIds = extraTables.Select(t => t.Id).ToHashSet();
        var resetTablesCount = 0;
        foreach (var t in allTables)
        {
            if (extraTableIds.Contains(t.Id)) continue;
            if (!remainingOpenTableIds.Contains(t.Id))
            {
                t.Status = "Free";
                resetTablesCount++;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync("TransactionsReset", cancellationToken: cancellationToken);

        var scopeLabel = start.HasValue
            ? $"Transactions for {start.Value:yyyy-MM-dd} removed successfully. Previous days preserved."
            : "All order, billing, expense, and session data removed successfully.";

        return new ResetTransactionsResultDto
        {
            Message = $"{scopeLabel} Tables are now Free. Menu items and categories preserved intact.",
            Cleared = new ClearedCountsDto
            {
                BillsCount = bills.Count,
                OrdersCount = orders.Count,
                OrderItemsCount = orderItems.Count,
                ExpensesCount = expenses.Count,
                ExtraTablesRemoved = extraTables.Count,
                TablesResetCount = resetTablesCount
            }
        };
    }
}
