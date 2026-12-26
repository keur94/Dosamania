using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.DTOs;
using DosamaniaApi.Models;

namespace DosamaniaApi.Services;

public class TablesService : ITablesService
{
    private readonly DosamaniaDbContext _db;
    private readonly ITableCleanupService _cleanupService;
    private readonly IPosRealtimeNotifier _notifier;

    public TablesService(DosamaniaDbContext db, ITableCleanupService cleanupService, IPosRealtimeNotifier notifier)
    {
        _db = db;
        _cleanupService = cleanupService;
        _notifier = notifier;
    }

    public async Task<List<TableDto>> GetAllTablesAsync(CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);

        return await _db.DiningTables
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

    public async Task<ServiceResult> UpdateTableStatusAsync(int id, string status, CancellationToken cancellationToken = default)
    {
        var table = await _db.DiningTables.FindAsync(new object[] { id }, cancellationToken);
        if (table == null)
        {
            return ServiceResult.NotFound();
        }

        table.Status = status;
        await _db.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync("TableStatusUpdated", diningTableId: table.Id, tableName: table.Name, cancellationToken: cancellationToken);
        return ServiceResult.Success();
    }

    public async Task AllocateTableForReopenedOrderAsync(DiningTable originalTable, Order order, CancellationToken cancellationToken = default)
    {
        // 1. Strip any " (Reopened)" or " (Reopened N)" suffix to find base table name
        var baseName = System.Text.RegularExpressions.Regex.Replace(
            originalTable.Name,
            @"\s*\(Reopened(?:\s+\d+)?\)$",
            string.Empty,
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
        ).Trim();

        // 2. Find the primary physical table (e.g. "Table 02")
        var baseTable = await _db.DiningTables
            .FirstOrDefaultAsync(t => t.Name == baseName && !t.Name.Contains("(Reopened"), cancellationToken)
            ?? originalTable;

        // 3. Check if base table is occupied by ANOTHER open order (excluding this order itself)
        bool isBaseOccupied = await _db.Orders
            .AnyAsync(o => o.DiningTableId == baseTable.Id && o.Status == "Open" && o.Id != order.Id, cancellationToken);

        if (!isBaseOccupied)
        {
            baseTable.Status = "Occupied";
            order.DiningTableId = baseTable.Id;

            // If the order previously pointed to a temporary reopened table, close that temporary table
            if (originalTable.Id != baseTable.Id && originalTable.Name.Contains("(Reopened"))
            {
                originalTable.Status = "Closed";
            }
            return;
        }

        // 4. Base table is occupied by another open order!
        // We find or create a reopened table that is NOT occupied by another open order.
        int candidateIndex = 1;
        while (true)
        {
            var candidateName = candidateIndex == 1
                ? $"{baseName} (Reopened)"
                : $"{baseName} (Reopened {candidateIndex})";

            var candidateTable = await _db.DiningTables
                .FirstOrDefaultAsync(t => t.Name == candidateName, cancellationToken);

            if (candidateTable != null)
            {
                bool hasOtherOpenOrder = await _db.Orders
                    .AnyAsync(o => o.DiningTableId == candidateTable.Id && o.Status == "Open" && o.Id != order.Id, cancellationToken);

                if (!hasOtherOpenOrder)
                {
                    candidateTable.Status = "Occupied";
                    order.DiningTableId = candidateTable.Id;
                    return;
                }

                candidateIndex++;
            }
            else
            {
                var newTempTable = new DiningTable
                {
                    Name = candidateName,
                    Status = "Occupied"
                };
                _db.DiningTables.Add(newTempTable);
                await _db.SaveChangesAsync(cancellationToken);
                order.DiningTableId = newTempTable.Id;
                return;
            }
        }
    }
}
