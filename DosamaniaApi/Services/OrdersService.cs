using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class OrdersService : IOrdersService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly ITableRepository _tableRepository;
    private readonly IBillRepository _billRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITableCleanupService _cleanupService;
    private readonly ITablesService _tablesService;
    private readonly IPosRealtimeNotifier _notifier;

    public OrdersService(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        ITableRepository tableRepository,
        IBillRepository billRepository,
        IUnitOfWork unitOfWork,
        ITableCleanupService cleanupService,
        ITablesService tablesService,
        IPosRealtimeNotifier notifier)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _tableRepository = tableRepository;
        _billRepository = billRepository;
        _unitOfWork = unitOfWork;
        _cleanupService = cleanupService;
        _tablesService = tablesService;
        _notifier = notifier;
    }

    public async Task<List<OrderDto>> GetAllOrdersAsync(string? status, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);
        var orders = await _orderRepository.GetAllWithDetailsAsync(status, cancellationToken);
        return orders.Select(o => o.ToDto()).ToList();
    }

    public async Task<OrderDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(id, includeDetails: true, cancellationToken);
        return order?.ToDto();
    }

    public async Task<OrderDto?> GetActiveOrderByTableAsync(int tableId, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);
        var order = await _orderRepository.GetActiveByTableIdAsync(tableId, cancellationToken);
        return order?.ToDto();
    }

    public async Task<OrderDto?> GetActiveTakeawayOrderAsync(CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetActiveTakeawayAsync(cancellationToken);
        return order?.ToDto();
    }

    public async Task<ServiceResult<OrderDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);

        if (request.DiningTableId.HasValue)
        {
            var isAlreadyOccupied = await _orderRepository.HasOpenOrderForTableAsync(
                request.DiningTableId.Value,
                cancellationToken: cancellationToken);

            if (isAlreadyOccupied)
            {
                return ServiceResult<OrderDto>.Failure("Table is already occupied with an active order. Please add items to existing order.");
            }

            var table = await _tableRepository.GetByIdAsync(request.DiningTableId.Value, cancellationToken);
            if (table != null)
            {
                table.Status = "Occupied";
            }
        }

        var order = new Order
        {
            DiningTableId = request.DiningTableId,
            Status = "Open",
            CreatedAt = DateTime.UtcNow
        };

        await _orderRepository.AddAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _orderRepository.LoadDiningTableAsync(order, cancellationToken);

        var dto = order.ToDto();
        await _notifier.NotifyAsync("OrderCreated", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);

        return ServiceResult<OrderDto>.Success(dto);
    }

    public async Task<ServiceResult<OrderDto>> AddItemAsync(int orderId, AddOrderItemRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdWithItemsAsync(orderId, cancellationToken);
        if (order == null)
        {
            return ServiceResult<OrderDto>.NotFound("Order not found.");
        }

        if (order.Status == "Closed")
        {
            return ServiceResult<OrderDto>.Failure("Cannot modify a closed order.");
        }

        if (request.Quantity <= 0)
        {
            return ServiceResult<OrderDto>.Failure("Quantity must be greater than zero.");
        }

        if (request.ProductId.HasValue)
        {
            var product = await _productRepository.GetByIdAsync(request.ProductId.Value, includeCategory: false, cancellationToken);
            if (product == null)
            {
                return ServiceResult<OrderDto>.NotFound("Product not found.");
            }

            var existingItem = order.OrderItems
                .OrderBy(oi => oi.Id)
                .FirstOrDefault(oi => oi.ProductId == request.ProductId.Value &&
                                      (oi.Note ?? string.Empty) == (request.Note ?? string.Empty) &&
                                      oi.IsParcel == request.IsParcel);

            if (existingItem != null)
            {
                existingItem.Quantity += request.Quantity;
            }
            else
            {
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = request.ProductId.Value,
                    Quantity = request.Quantity,
                    UnitPrice = product.Price,
                    Note = request.Note,
                    IsParcel = request.IsParcel,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }
        else
        {
            var customName = request.CustomName?.Trim();
            if (string.IsNullOrWhiteSpace(customName))
            {
                return ServiceResult<OrderDto>.Failure("Custom item name is required.");
            }
            if (!request.CustomPrice.HasValue || request.CustomPrice.Value < 0)
            {
                return ServiceResult<OrderDto>.Failure("Custom item price must be 0 or greater.");
            }

            var normalizedNote = request.Note ?? string.Empty;
            var existingCustom = order.OrderItems
                .OrderBy(oi => oi.Id)
                .FirstOrDefault(oi => oi.ProductId == null &&
                                      string.Equals(oi.CustomName?.Trim(), customName, StringComparison.OrdinalIgnoreCase) &&
                                      oi.UnitPrice == request.CustomPrice.Value &&
                                      (oi.Note ?? string.Empty) == normalizedNote &&
                                      oi.IsParcel == request.IsParcel);

            if (existingCustom != null)
            {
                existingCustom.Quantity += request.Quantity;
            }
            else
            {
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = null,
                    CustomName = customName,
                    Quantity = request.Quantity,
                    UnitPrice = request.CustomPrice.Value,
                    Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
                    IsParcel = request.IsParcel,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        order.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedOrder = await _orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        var dto = updatedOrder!.ToDto();
        await _notifier.NotifyAsync("OrderItemsUpdated", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);
        return ServiceResult<OrderDto>.Success(dto);
    }

    public async Task<ServiceResult<OrderDto?>> UpdateItemAsync(int orderId, int itemId, UpdateOrderItemRequest request, CancellationToken cancellationToken = default)
    {
        var item = await _orderRepository.GetItemAsync(orderId, itemId, cancellationToken);
        if (item == null)
        {
            return ServiceResult<OrderDto?>.NotFound("Order item not found.");
        }

        var order = await _orderRepository.GetByIdAsync(orderId, includeDetails: false, cancellationToken);
        if (order != null && order.Status == "Closed")
        {
            return ServiceResult<OrderDto?>.Failure("Cannot modify a closed order.");
        }

        if (request.Quantity <= 0)
        {
            return await DeleteOrderItemAndMaybeReleaseOrderAsync(order, item, cancellationToken);
        }

        item.Quantity = request.Quantity;
        if (request.Note != null)
        {
            item.Note = request.Note;
        }
        if (request.IsParcel.HasValue)
        {
            item.IsParcel = request.IsParcel.Value;
        }
        if (request.DeliveredQuantity.HasValue)
        {
            item.DeliveredQuantity = Math.Clamp(request.DeliveredQuantity.Value, 0, item.Quantity);
        }
        else
        {
            item.DeliveredQuantity = Math.Min(item.DeliveredQuantity, item.Quantity);
        }

        if (order != null)
        {
            order.UpdatedAt = DateTime.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedOrder = await _orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        var dto = updatedOrder!.ToDto();
        await _notifier.NotifyAsync("OrderItemsUpdated", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);
        return ServiceResult<OrderDto?>.Success(dto);
    }

    public async Task<ServiceResult<OrderDto?>> RemoveItemAsync(int orderId, int itemId, CancellationToken cancellationToken = default)
    {
        var item = await _orderRepository.GetItemAsync(orderId, itemId, cancellationToken);
        if (item == null)
        {
            return ServiceResult<OrderDto?>.NotFound("Order item not found.");
        }

        var order = await _orderRepository.GetByIdAsync(orderId, includeDetails: false, cancellationToken);
        if (order != null && order.Status == "Closed")
        {
            return ServiceResult<OrderDto?>.Failure("Cannot modify a closed order.");
        }

        return await DeleteOrderItemAndMaybeReleaseOrderAsync(order, item, cancellationToken);
    }

    public async Task<ServiceResult<OrderDto>> CompleteOrderAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(orderId, includeDetails: false, cancellationToken);
        if (order == null)
        {
            return ServiceResult<OrderDto>.NotFound();
        }

        if (order.Status == "Closed")
        {
            return ServiceResult<OrderDto>.Failure("Order is already closed.");
        }

        order.Status = "Completed";
        order.UpdatedAt = DateTime.UtcNow;

        if (order.DiningTableId.HasValue)
        {
            var table = await _tableRepository.GetByIdAsync(order.DiningTableId.Value, cancellationToken);
            if (table != null)
            {
                await ReleaseTableIfNoOtherOpenOrderAsync(table, order.Id, cancellationToken);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedOrder = await _orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        var dto = updatedOrder!.ToDto();
        await _notifier.NotifyAsync("BillRequested", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);
        return ServiceResult<OrderDto>.Success(dto);
    }

    public async Task<ServiceResult<OrderDto>> ReopenOrderAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        if (order == null)
        {
            return ServiceResult<OrderDto>.NotFound("Order not found.");
        }

        if (order.Bill != null && order.Bill.IsPaid)
        {
            return ServiceResult<OrderDto>.Failure("Cannot reopen an order with a paid bill.");
        }

        if (order.Bill != null)
        {
            await _billRepository.DeleteAsync(order.Bill, cancellationToken);
        }

        if (order.DiningTableId.HasValue)
        {
            var originalTable = await _tableRepository.GetByIdAsync(order.DiningTableId.Value, cancellationToken);
            if (originalTable != null)
            {
                await _tablesService.AllocateTableForReopenedOrderAsync(originalTable, order, cancellationToken);
            }
        }

        order.Status = "Open";
        order.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _orderRepository.LoadDiningTableAsync(order, cancellationToken);

        var dto = order.ToDto();
        await _notifier.NotifyAsync("OrderSentToCaptain", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);

        return ServiceResult<OrderDto>.Success(dto);
    }

    private async Task<ServiceResult<OrderDto?>> DeleteOrderItemAndMaybeReleaseOrderAsync(Order? order, OrderItem item, CancellationToken cancellationToken)
    {
        int orderId = item.OrderId;
        await _orderRepository.DeleteItemAsync(item, cancellationToken);

        bool hasRemainingItems = await _orderRepository.HasOtherItemsAsync(orderId, item.Id, cancellationToken);

        if (!hasRemainingItems && order != null)
        {
            bool hasBill = await _billRepository.ExistsForOrderAsync(orderId, cancellationToken);
            string tableName = "Takeaway";
            int? diningTableId = order.DiningTableId;

            if (!hasBill)
            {
                if (diningTableId.HasValue)
                {
                    var table = await _tableRepository.GetByIdAsync(diningTableId.Value, cancellationToken);
                    if (table != null)
                    {
                        tableName = table.Name;
                        await ReleaseTableIfNoOtherOpenOrderAsync(table, orderId, cancellationToken);
                    }
                }

                await _orderRepository.DeleteAsync(order, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _notifier.NotifyAsync("OrderItemsUpdated", orderId: orderId, diningTableId: diningTableId, tableName: tableName, cancellationToken: cancellationToken);
                return ServiceResult<OrderDto?>.Success(null);
            }
        }

        if (order != null)
        {
            order.UpdatedAt = DateTime.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedOrder = await _orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        var dto = updatedOrder!.ToDto();
        await _notifier.NotifyAsync("OrderItemsUpdated", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);
        return ServiceResult<OrderDto?>.Success(dto);
    }

    private async Task ReleaseTableIfNoOtherOpenOrderAsync(DiningTable table, int excludingOrderId, CancellationToken cancellationToken)
    {
        if (table.Name.Contains("(Reopened"))
        {
            table.Status = "Closed";
        }
        else
        {
            bool hasOtherOpenOrder = await _orderRepository.HasOpenOrderForTableAsync(
                table.Id,
                excludingOrderId: excludingOrderId,
                cancellationToken: cancellationToken);
            table.Status = hasOtherOpenOrder ? "Occupied" : "Free";
        }
    }
}
