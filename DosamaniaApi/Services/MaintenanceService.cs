using Microsoft.Extensions.Options;
using DosamaniaApi.DTOs;
using DosamaniaApi.Options;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class MaintenanceService : IMaintenanceService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IBillRepository _billRepository;
    private readonly IExpenseRepository _expenseRepository;
    private readonly ITableRepository _tableRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPosRealtimeNotifier _notifier;
    private readonly PosOptions _posOptions;

    public MaintenanceService(
        IOrderRepository orderRepository,
        IBillRepository billRepository,
        IExpenseRepository expenseRepository,
        ITableRepository tableRepository,
        IUnitOfWork unitOfWork,
        IPosRealtimeNotifier notifier,
        IOptions<PosOptions> posOptions)
    {
        _orderRepository = orderRepository;
        _billRepository = billRepository;
        _expenseRepository = expenseRepository;
        _tableRepository = tableRepository;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _posOptions = posOptions.Value;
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
        var orders = await _orderRepository.GetByDateRangeAsync(start, end, cancellationToken);
        var orderIds = orders.Select(o => o.Id).ToList();

        var bills = await _billRepository.GetForCleanupAsync(start, end, orderIds, cancellationToken);
        var orderItems = await _orderRepository.GetItemsByOrderIdsAsync(
            start.HasValue && end.HasValue ? orderIds : null,
            cancellationToken);
        var expenses = await _expenseRepository.GetAllAsync(start, end, cancellationToken);

        await _billRepository.DeleteRangeAsync(bills, cancellationToken);
        await _orderRepository.DeleteItemsRangeAsync(orderItems, cancellationToken);
        await _orderRepository.DeleteRangeAsync(orders, cancellationToken);
        await _expenseRepository.DeleteRangeAsync(expenses, cancellationToken);

        var removedBillIds = bills.Select(b => b.Id).ToList();
        var remainingReferencedTableIds = new HashSet<int>();
        var remainingOpenTableIds = new HashSet<int>();

        if (start.HasValue && end.HasValue)
        {
            var remainingOrderTables = await _orderRepository.GetRemainingTableReferencesAsync(orderIds, cancellationToken);
            foreach (var entry in remainingOrderTables)
            {
                remainingReferencedTableIds.Add(entry.TableId);
                if (entry.Status == "Open")
                {
                    remainingOpenTableIds.Add(entry.TableId);
                }
            }

            var remainingBillTableIds = await _billRepository.GetRemainingTableIdsAsync(removedBillIds, cancellationToken);
            foreach (var tid in remainingBillTableIds)
            {
                remainingReferencedTableIds.Add(tid);
            }
        }

        var allTables = await _tableRepository.GetAllAsync(cancellationToken);
        var seededCount = _posOptions.SeededTableCount;
        var extraTables = allTables
            .Where(t => (t.Id > seededCount || t.Name.Contains("(Reopened")) && !remainingReferencedTableIds.Contains(t.Id))
            .ToList();
        await _tableRepository.DeleteRangeAsync(extraTables, cancellationToken);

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

        await _unitOfWork.SaveChangesAsync(cancellationToken);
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
