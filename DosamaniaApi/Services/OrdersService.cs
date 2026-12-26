using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;

namespace DosamaniaApi.Services;

public class OrdersService : IOrdersService
{
    private readonly DosamaniaDbContext _db;
    private readonly ITableCleanupService _cleanupService;
    private readonly ITablesService _tablesService;
    private readonly IPosRealtimeNotifier _notifier;

    public OrdersService(
        DosamaniaDbContext db,
        ITableCleanupService cleanupService,
        ITablesService tablesService,
        IPosRealtimeNotifier notifier)
    {
        _db = db;
        _cleanupService = cleanupService;
        _tablesService = tablesService;
        _notifier = notifier;
    }

    public async Task<List<OrderDto>> GetAllOrdersAsync(string? status, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);

        var query = _db.Orders
            .Include(o => o.DiningTable)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(o => o.Status == status);
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

        return orders.Select(o => o.ToDto()).ToList();
    }

    public async Task<OrderDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders
            .Include(o => o.DiningTable)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        return order?.ToDto();
    }

    public async Task<OrderDto?> GetActiveOrderByTableAsync(int tableId, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);

        var order = await _db.Orders
            .Include(o => o.DiningTable)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .Where(o => o.DiningTableId == tableId && o.Status == "Open")
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return order?.ToDto();
    }

    public async Task<OrderDto?> GetActiveTakeawayOrderAsync(CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders
            .Include(o => o.DiningTable)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .Where(o => o.DiningTableId == null && o.Status == "Open")
            .OrderByDescending(o => o.UpdatedAt ?? o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return order?.ToDto();
    }

    public async Task<ServiceResult<OrderDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);

        if (request.DiningTableId.HasValue)
        {
            var isAlreadyOccupied = await _db.Orders
                .AnyAsync(o => o.DiningTableId == request.DiningTableId && o.Status == "Open", cancellationToken);

            if (isAlreadyOccupied)
            {
                return ServiceResult<OrderDto>.Failure("Table is already occupied with an active order. Please add items to existing order.");
            }

            var table = await _db.DiningTables.FindAsync(new object[] { request.DiningTableId.Value }, cancellationToken);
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

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(cancellationToken);

        await _db.Entry(order).Reference(o => o.DiningTable).LoadAsync(cancellationToken);

        var dto = order.ToDto();
        await _notifier.NotifyAsync("OrderCreated", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);

        return ServiceResult<OrderDto>.Success(dto);
    }

    public async Task<ServiceResult<OrderDto>> AddItemAsync(int orderId, AddOrderItemRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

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
            var product = await _db.Products.FindAsync(new object[] { request.ProductId.Value }, cancellationToken);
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
        await _db.SaveChangesAsync(cancellationToken);

        var updatedOrder = await GetFullOrderAsync(orderId, cancellationToken);
        var dto = updatedOrder.ToDto();
        await _notifier.NotifyAsync("OrderItemsUpdated", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);
        return ServiceResult<OrderDto>.Success(dto);
    }

    public async Task<ServiceResult<OrderDto?>> UpdateItemAsync(int orderId, int itemId, UpdateOrderItemRequest request, CancellationToken cancellationToken = default)
    {
        var item = await _db.OrderItems
            .FirstOrDefaultAsync(oi => oi.Id == itemId && oi.OrderId == orderId, cancellationToken);

        if (item == null)
        {
            return ServiceResult<OrderDto?>.NotFound("Order item not found.");
        }

        var order = await _db.Orders.FindAsync(new object[] { orderId }, cancellationToken);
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

        await _db.SaveChangesAsync(cancellationToken);

        var updatedOrder = await GetFullOrderAsync(orderId, cancellationToken);
        var dto = updatedOrder.ToDto();
        await _notifier.NotifyAsync("OrderItemsUpdated", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);
        return ServiceResult<OrderDto?>.Success(dto);
    }

    public async Task<ServiceResult<OrderDto?>> RemoveItemAsync(int orderId, int itemId, CancellationToken cancellationToken = default)
    {
        var item = await _db.OrderItems
            .FirstOrDefaultAsync(oi => oi.Id == itemId && oi.OrderId == orderId, cancellationToken);

        if (item == null)
        {
            return ServiceResult<OrderDto?>.NotFound("Order item not found.");
        }

        var order = await _db.Orders.FindAsync(new object[] { orderId }, cancellationToken);
        if (order != null && order.Status == "Closed")
        {
            return ServiceResult<OrderDto?>.Failure("Cannot modify a closed order.");
        }

        return await DeleteOrderItemAndMaybeReleaseOrderAsync(order, item, cancellationToken);
    }

    private async Task<ServiceResult<OrderDto?>> DeleteOrderItemAndMaybeReleaseOrderAsync(Order? order, OrderItem item, CancellationToken cancellationToken)
    {
        int orderId = item.OrderId;
        _db.OrderItems.Remove(item);

        bool hasRemainingItems = await _db.OrderItems
            .AnyAsync(oi => oi.OrderId == orderId && oi.Id != item.Id, cancellationToken);

        if (!hasRemainingItems && order != null)
        {
            bool hasBill = await _db.Bills.AnyAsync(b => b.OrderId == orderId, cancellationToken);
            string tableName = "Takeaway";
            int? diningTableId = order.DiningTableId;

            if (!hasBill)
            {
                if (diningTableId.HasValue)
                {
                    var table = await _db.DiningTables.FindAsync(new object[] { diningTableId.Value }, cancellationToken);
                    if (table != null)
                    {
                        tableName = table.Name;
                        await ReleaseTableIfNoOtherOpenOrderAsync(table, orderId, cancellationToken);
                    }
                }

                _db.Orders.Remove(order);
                await _db.SaveChangesAsync(cancellationToken);
                await _notifier.NotifyAsync("OrderItemsUpdated", orderId: orderId, diningTableId: diningTableId, tableName: tableName, cancellationToken: cancellationToken);
                return ServiceResult<OrderDto?>.Success(null);
            }
        }

        if (order != null)
        {
            order.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);

        var updatedOrder = await GetFullOrderAsync(orderId, cancellationToken);
        var dto = updatedOrder.ToDto();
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
            bool hasOtherOpenOrder = await _db.Orders
                .AnyAsync(o => o.DiningTableId == table.Id && o.Status == "Open" && o.Id != excludingOrderId, cancellationToken);
            table.Status = hasOtherOpenOrder ? "Occupied" : "Free";
        }
    }

    public async Task<ServiceResult<OrderDto>> CompleteOrderAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders.FindAsync(new object[] { orderId }, cancellationToken);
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
            var table = await _db.DiningTables.FindAsync(new object[] { order.DiningTableId.Value }, cancellationToken);
            if (table != null)
            {
                await ReleaseTableIfNoOtherOpenOrderAsync(table, order.Id, cancellationToken);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        var updatedOrder = await GetFullOrderAsync(orderId, cancellationToken);
        var dto = updatedOrder.ToDto();
        await _notifier.NotifyAsync("BillRequested", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);
        return ServiceResult<OrderDto>.Success(dto);
    }

    public async Task<ServiceResult<OrderDto>> ReopenOrderAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders
            .Include(o => o.DiningTable)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .Include(o => o.Bill)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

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
            _db.Bills.Remove(order.Bill);
        }

        if (order.DiningTableId.HasValue)
        {
            var originalTable = await _db.DiningTables.FindAsync(new object[] { order.DiningTableId.Value }, cancellationToken);
            if (originalTable != null)
            {
                await _tablesService.AllocateTableForReopenedOrderAsync(originalTable, order, cancellationToken);
            }
        }

        order.Status = "Open";
        order.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _db.Entry(order).Reference(o => o.DiningTable).LoadAsync(cancellationToken);

        var dto = order.ToDto();
        await _notifier.NotifyAsync("OrderSentToCaptain", orderId: dto.Id, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);

        return ServiceResult<OrderDto>.Success(dto);
    }

    private async Task<Order> GetFullOrderAsync(int orderId, CancellationToken cancellationToken)
    {
        return await _db.Orders
            .Include(o => o.DiningTable)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .FirstAsync(o => o.Id == orderId, cancellationToken);
    }
}
