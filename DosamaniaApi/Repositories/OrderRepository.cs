using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.DTOs;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;

namespace DosamaniaApi.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly DosamaniaDbContext _db;

    public OrderRepository(DosamaniaDbContext db)
    {
        _db = db;
    }

    public Task<List<Order>> GetAllWithDetailsAsync(string? status = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Orders
            .Include(o => o.DiningTable)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(o => o.Status == status);
        }

        return query
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Order>> GetByDateRangeAsync(DateTime? start = null, DateTime? end = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Orders.AsQueryable();
        if (start.HasValue && end.HasValue)
        {
            query = query.Where(o => o.CreatedAt >= start.Value && o.CreatedAt < end.Value);
        }

        return query.ToListAsync(cancellationToken);
    }

    public Task<Order?> GetByIdAsync(int id, bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        IQueryable<Order> query = _db.Orders;
        if (includeDetails)
        {
            query = query
                .Include(o => o.DiningTable)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
                .Include(o => o.Bill);
        }

        return query.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public Task<Order?> GetByIdWithItemsAsync(int id, CancellationToken cancellationToken = default)
    {
        return _db.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public Task<Order?> GetActiveByTableIdAsync(int tableId, CancellationToken cancellationToken = default)
    {
        return _db.Orders
            .Include(o => o.DiningTable)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .Where(o => o.DiningTableId == tableId && o.Status == "Open")
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<Order?> GetActiveTakeawayAsync(CancellationToken cancellationToken = default)
    {
        return _db.Orders
            .Include(o => o.DiningTable)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p!.Category)
            .Where(o => o.DiningTableId == null && o.Status == "Open")
            .OrderByDescending(o => o.UpdatedAt ?? o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> HasOpenOrderForTableAsync(int tableId, int? excludingOrderId = null, DateTime? updatedAfter = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Orders
            .Where(o => o.DiningTableId == tableId && o.Status == "Open");

        if (excludingOrderId.HasValue)
        {
            query = query.Where(o => o.Id != excludingOrderId.Value);
        }

        if (updatedAfter.HasValue)
        {
            query = query.Where(o => (o.UpdatedAt ?? o.CreatedAt) > updatedAfter.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public Task<List<Order>> GetUnbilledDiningOrdersAsync(CancellationToken cancellationToken = default)
    {
        return _db.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.Bill)
            .Include(o => o.DiningTable)
            .Where(o => o.DiningTableId != null &&
                        (o.Status == "Open" || o.Status == "Completed") &&
                        (o.Bill == null || !o.Bill.IsPaid))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<(int TableId, string Status)>> GetRemainingTableReferencesAsync(IEnumerable<int> excludedOrderIds, CancellationToken cancellationToken = default)
    {
        var excluded = excludedOrderIds.ToHashSet();
        var entries = await _db.Orders
            .Where(o => o.DiningTableId != null && !excluded.Contains(o.Id))
            .Select(o => new { TableId = o.DiningTableId!.Value, o.Status })
            .ToListAsync(cancellationToken);

        return entries.Select(e => (e.TableId, e.Status)).ToList();
    }

    public Task<int> CountByDateRangeAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default)
    {
        return _db.Orders
            .Where(o => o.CreatedAt >= start && o.CreatedAt < end)
            .CountAsync(cancellationToken);
    }

    public Task<OrderItem?> GetItemAsync(int orderId, int itemId, CancellationToken cancellationToken = default)
    {
        return _db.OrderItems
            .FirstOrDefaultAsync(oi => oi.Id == itemId && oi.OrderId == orderId, cancellationToken);
    }

    public Task<bool> HasOtherItemsAsync(int orderId, int excludingItemId, CancellationToken cancellationToken = default)
    {
        return _db.OrderItems
            .AnyAsync(oi => oi.OrderId == orderId && oi.Id != excludingItemId, cancellationToken);
    }

    public Task<List<OrderItem>> GetItemsByOrderIdsAsync(IEnumerable<int>? orderIds = null, CancellationToken cancellationToken = default)
    {
        if (orderIds == null)
        {
            return _db.OrderItems.ToListAsync(cancellationToken);
        }

        var ids = orderIds.ToList();
        return _db.OrderItems
            .Where(oi => ids.Contains(oi.OrderId))
            .ToListAsync(cancellationToken);
    }

    public Task<List<TopDishDto>> GetTopDishesAsync(DateTime start, DateTime end, int limit, bool includeExtendedMetrics, CancellationToken cancellationToken = default)
    {
        var query = _db.OrderItems
            .Include(oi => oi.Product).ThenInclude(p => p!.Category)
            .Include(oi => oi.Order)
            .Where(oi => oi.Order.CreatedAt >= start && oi.Order.CreatedAt < end);

        if (!includeExtendedMetrics)
        {
            return query
                .GroupBy(oi => new
                {
                    ProductId = oi.ProductId ?? 0,
                    Name = oi.ProductId == null ? (oi.CustomName ?? "Custom Item") : oi.Product!.Name,
                    CategoryName = oi.ProductId == null ? "CUSTOM" : oi.Product!.Category.Name
                })
                .Select(g => new TopDishDto
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.Name,
                    CategoryName = g.Key.CategoryName,
                    TotalQuantity = g.Sum(x => x.Quantity),
                    TotalRevenue = g.Sum(x => x.Quantity * x.UnitPrice)
                })
                .OrderByDescending(d => d.TotalQuantity)
                .Take(limit)
                .ToListAsync(cancellationToken);
        }

        return query
            .GroupBy(oi => new
            {
                ProductId = oi.ProductId ?? 0,
                Name = oi.ProductId == null ? (oi.CustomName ?? "Custom Item") : oi.Product!.Name,
                CategoryName = oi.ProductId == null ? "CUSTOM" : oi.Product!.Category.Name,
                ImageUrl = oi.ProductId == null ? null : oi.Product!.ImageUrl
            })
            .Select(g => new TopDishDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.Name,
                CategoryName = g.Key.CategoryName,
                ImageUrl = g.Key.ImageUrl,
                TotalQuantity = g.Sum(x => x.Quantity),
                TotalRevenue = g.Sum(x => x.Quantity * x.UnitPrice),
                DineInQuantity = g.Where(x => !x.IsParcel).Sum(x => x.Quantity),
                ParcelQuantity = g.Where(x => x.IsParcel).Sum(x => x.Quantity)
            })
            .OrderByDescending(d => d.TotalQuantity)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public Task<List<CategoryRevenueDto>> GetCategoryBreakdownAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default)
    {
        return _db.OrderItems
            .Include(oi => oi.Product).ThenInclude(p => p!.Category)
            .Include(oi => oi.Order)
            .Where(oi => oi.Order.CreatedAt >= start && oi.Order.CreatedAt < end)
            .GroupBy(oi => oi.ProductId == null ? "CUSTOM" : oi.Product!.Category.Name)
            .Select(g => new CategoryRevenueDto
            {
                CategoryName = g.Key,
                Revenue = g.Sum(x => x.Quantity * x.UnitPrice),
                ItemCount = g.Sum(x => x.Quantity)
            })
            .OrderByDescending(c => c.Revenue)
            .ToListAsync(cancellationToken);
    }

    public Task<List<HourlyOrderDto>> GetHourlyOrdersAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default)
    {
        return _db.Orders
            .Where(o => o.CreatedAt >= start && o.CreatedAt < end)
            .GroupBy(o => o.CreatedAt.Hour)
            .Select(g => new HourlyOrderDto
            {
                Hour = g.Key,
                OrderCount = g.Count(),
                Revenue = 0
            })
            .OrderBy(h => h.Hour)
            .ToListAsync(cancellationToken);
    }

    public Task LoadDiningTableAsync(Order order, CancellationToken cancellationToken = default)
    {
        return _db.Entry(order).Reference(o => o.DiningTable).LoadAsync(cancellationToken);
    }

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        _db.Orders.Add(order);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        _db.Orders.Update(order);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Order order, CancellationToken cancellationToken = default)
    {
        _db.Orders.Remove(order);
        return Task.CompletedTask;
    }

    public Task DeleteRangeAsync(IEnumerable<Order> orders, CancellationToken cancellationToken = default)
    {
        _db.Orders.RemoveRange(orders);
        return Task.CompletedTask;
    }

    public Task DeleteItemAsync(OrderItem item, CancellationToken cancellationToken = default)
    {
        _db.OrderItems.Remove(item);
        return Task.CompletedTask;
    }

    public Task DeleteItemsRangeAsync(IEnumerable<OrderItem> items, CancellationToken cancellationToken = default)
    {
        _db.OrderItems.RemoveRange(items);
        return Task.CompletedTask;
    }
}
