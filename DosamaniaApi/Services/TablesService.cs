using System.Text.RegularExpressions;
using DosamaniaApi.DTOs;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class TablesService : ITablesService
{
    private readonly ITableRepository _tableRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITableCleanupService _cleanupService;
    private readonly IPosRealtimeNotifier _notifier;

    public TablesService(
        ITableRepository tableRepository,
        IOrderRepository orderRepository,
        IUnitOfWork unitOfWork,
        ITableCleanupService cleanupService,
        IPosRealtimeNotifier notifier)
    {
        _tableRepository = tableRepository;
        _orderRepository = orderRepository;
        _unitOfWork = unitOfWork;
        _cleanupService = cleanupService;
        _notifier = notifier;
    }

    public async Task<List<TableDto>> GetAllTablesAsync(CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);
        return await _tableRepository.GetActiveTableSummariesAsync(cancellationToken);
    }

    public async Task<ServiceResult> UpdateTableStatusAsync(int id, string status, CancellationToken cancellationToken = default)
    {
        var table = await _tableRepository.GetByIdAsync(id, cancellationToken);
        if (table == null)
        {
            return ServiceResult.NotFound();
        }

        table.Status = status;
        await _tableRepository.UpdateAsync(table, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync("TableStatusUpdated", diningTableId: table.Id, tableName: table.Name, cancellationToken: cancellationToken);
        return ServiceResult.Success();
    }

    public async Task AllocateTableForReopenedOrderAsync(DiningTable originalTable, Order order, CancellationToken cancellationToken = default)
    {
        // 1. Strip any " (Reopened)" or " (Reopened N)" suffix to find base table name
        var baseName = Regex.Replace(
            originalTable.Name,
            @"\s*\(Reopened(?:\s+\d+)?\)$",
            string.Empty,
            RegexOptions.IgnoreCase
        ).Trim();

        // 2. Find the primary physical table (e.g. "Table 02")
        var baseTable = await _tableRepository.GetBaseByNameAsync(baseName, cancellationToken) ?? originalTable;

        // 3. Check if base table is occupied by ANOTHER open order (excluding this order itself)
        bool isBaseOccupied = await _orderRepository.HasOpenOrderForTableAsync(
            baseTable.Id,
            excludingOrderId: order.Id,
            cancellationToken: cancellationToken);

        if (!isBaseOccupied)
        {
            baseTable.Status = "Occupied";
            order.DiningTableId = baseTable.Id;

            if (originalTable.Id != baseTable.Id && originalTable.Name.Contains("(Reopened"))
            {
                originalTable.Status = "Closed";
            }
            return;
        }

        // 4. Base table is occupied by another open order; find or create a temporary reopened table.
        int candidateIndex = 1;
        while (true)
        {
            var candidateName = candidateIndex == 1
                ? $"{baseName} (Reopened)"
                : $"{baseName} (Reopened {candidateIndex})";

            var candidateTable = await _tableRepository.GetByNameAsync(candidateName, cancellationToken);

            if (candidateTable != null)
            {
                bool hasOtherOpenOrder = await _orderRepository.HasOpenOrderForTableAsync(
                    candidateTable.Id,
                    excludingOrderId: order.Id,
                    cancellationToken: cancellationToken);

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
                await _tableRepository.AddAsync(newTempTable, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                order.DiningTableId = newTempTable.Id;
                return;
            }
        }
    }
}
