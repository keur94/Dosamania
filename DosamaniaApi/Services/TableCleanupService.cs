using Microsoft.Extensions.Options;
using DosamaniaApi.Options;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class TableCleanupService : ITableCleanupService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IBillRepository _billRepository;
    private readonly ITableRepository _tableRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<TableCleanupService> _logger;
    private readonly IPosRealtimeNotifier _notifier;
    private readonly PosOptions _posOptions;

    public TableCleanupService(
        IOrderRepository orderRepository,
        IBillRepository billRepository,
        ITableRepository tableRepository,
        IUnitOfWork unitOfWork,
        ILogger<TableCleanupService> logger,
        IPosRealtimeNotifier notifier,
        IOptions<PosOptions> posOptions)
    {
        _orderRepository = orderRepository;
        _billRepository = billRepository;
        _tableRepository = tableRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _notifier = notifier;
        _posOptions = posOptions.Value;
    }

    public async Task<int> ReleaseStaleUnbilledTablesAsync(CancellationToken cancellationToken = default)
    {
        var timeoutHours = Math.Max(1, _posOptions.StaleTableTimeoutHours);
        var cutoff = DateTime.UtcNow.AddHours(-timeoutHours);
        int cleanedCount = 0;
        var affectedTableIds = new HashSet<int>();

        // 1. Find all dining table orders that have not been billed/paid within the timeout window
        var candidateOrders = await _orderRepository.GetUnbilledDiningOrdersAsync(cancellationToken);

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

            if (order.Bill != null && !order.Bill.IsPaid)
            {
                await _billRepository.DeleteAsync(order.Bill, cancellationToken);
            }

            await _orderRepository.DeleteItemsRangeAsync(order.OrderItems, cancellationToken);
            await _orderRepository.DeleteAsync(order, cancellationToken);
            cleanedCount++;
        }

        // 2. Find any orphan unpaid bills for dining tables older than the timeout window
        var staleUnpaidBills = await _billRepository.GetStaleUnpaidDiningBillsAsync(cutoff, cancellationToken);

        foreach (var bill in staleUnpaidBills)
        {
            if (bill.DiningTableId.HasValue)
            {
                affectedTableIds.Add(bill.DiningTableId.Value);
            }

            if (bill.Order != null && (bill.Order.Bill == null || !bill.Order.Bill.IsPaid))
            {
                await _orderRepository.DeleteItemsRangeAsync(bill.Order.OrderItems, cancellationToken);
                await _orderRepository.DeleteAsync(bill.Order, cancellationToken);
            }

            await _billRepository.DeleteAsync(bill, cancellationToken);
            cleanedCount++;
        }

        // 3. Reset affected dining tables and any occupied tables without valid active orders to Free
        var allTables = await _tableRepository.GetAllAsync(cancellationToken);
        foreach (var table in allTables)
        {
            if (affectedTableIds.Contains(table.Id) ||
                (table.Status != "Free" && table.Status != "Closed") ||
                (table.Name.Contains("(Reopened") && table.Status != "Closed"))
            {
                bool hasActiveOrder = await _orderRepository.HasOpenOrderForTableAsync(
                    table.Id,
                    updatedAfter: cutoff,
                    cancellationToken: cancellationToken);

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
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Auto-released {CleanedCount} stale unbilled orders/bills older than {TimeoutHours} hours. Freed tables: {TableIds}",
                cleanedCount,
                timeoutHours,
                string.Join(", ", affectedTableIds));
            await _notifier.NotifyAsync("TablesAutoReleased", cancellationToken: cancellationToken);
        }

        return cleanedCount;
    }
}
