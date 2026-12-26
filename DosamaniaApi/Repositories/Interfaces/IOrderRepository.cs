using DosamaniaApi.DTOs;
using DosamaniaApi.Models;

namespace DosamaniaApi.Repositories.Interfaces;

/// <summary>
/// Encapsulates database access for orders and order items.
/// </summary>
public interface IOrderRepository
{
    /// <summary>
    /// Retrieves orders with full details, optionally filtered by status.
    /// </summary>
    /// <param name="status">Optional order status filter.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Orders ordered descending by creation time.</returns>
    Task<List<Order>> GetAllWithDetailsAsync(string? status = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves orders created within the specified date range.
    /// </summary>
    /// <param name="start">Inclusive start date.</param>
    /// <param name="end">Exclusive end date.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Matching order entities.</returns>
    Task<List<Order>> GetByDateRangeAsync(DateTime? start = null, DateTime? end = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an order by identifier with optional navigation includes.
    /// </summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="includeDetails">Whether to eagerly load dining table, items, products, categories, and bill.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching order, or <c>null</c> if not found.</returns>
    Task<Order?> GetByIdAsync(int id, bool includeDetails = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an order by identifier including only its items (for item mutation workflows).
    /// </summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching order with items, or <c>null</c> if not found.</returns>
    Task<Order?> GetByIdWithItemsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the latest open order for a specific dining table.
    /// </summary>
    /// <param name="tableId">The dining table identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The active order with details, or <c>null</c> if none exists.</returns>
    Task<Order?> GetActiveByTableIdAsync(int tableId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the latest open takeaway order.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The active takeaway order with details, or <c>null</c> if none exists.</returns>
    Task<Order?> GetActiveTakeawayAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a dining table has an open order, optionally excluding a specific order.
    /// </summary>
    /// <param name="tableId">The dining table identifier.</param>
    /// <param name="excludingOrderId">Optional order identifier to exclude from the check.</param>
    /// <param name="updatedAfter">Optional cutoff timestamp requiring recent order activity.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns><c>true</c> if a matching open order exists; otherwise, <c>false</c>.</returns>
    Task<bool> HasOpenOrderForTableAsync(int tableId, int? excludingOrderId = null, DateTime? updatedAfter = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves dining-table orders that are open or completed and do not have a paid bill.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Candidate unbilled dining-table orders with items, bill, and table loaded.</returns>
    Task<List<Order>> GetUnbilledDiningOrdersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves table identifiers and statuses for orders not included in the specified removed order IDs.
    /// </summary>
    /// <param name="excludedOrderIds">Order identifiers to exclude.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>List of remaining table references and their order status.</returns>
    Task<List<(int TableId, string Status)>> GetRemainingTableReferencesAsync(IEnumerable<int> excludedOrderIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts orders created within the specified date range.
    /// </summary>
    /// <param name="start">Inclusive start date.</param>
    /// <param name="end">Exclusive end date.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The total number of matching orders.</returns>
    Task<int> CountByDateRangeAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an order item by its identifier and parent order identifier.
    /// </summary>
    /// <param name="orderId">The parent order identifier.</param>
    /// <param name="itemId">The order item identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching order item, or <c>null</c> if not found.</returns>
    Task<OrderItem?> GetItemAsync(int orderId, int itemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether an order has any remaining items other than the excluded item.
    /// </summary>
    /// <param name="orderId">The parent order identifier.</param>
    /// <param name="excludingItemId">The item identifier to exclude.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns><c>true</c> if at least one other item exists; otherwise, <c>false</c>.</returns>
    Task<bool> HasOtherItemsAsync(int orderId, int excludingItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves order items belonging to the specified order IDs (or all items if null).
    /// </summary>
    /// <param name="orderIds">Optional collection of order IDs to filter by.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Matching order item entities.</returns>
    Task<List<OrderItem>> GetItemsByOrderIdsAsync(IEnumerable<int>? orderIds = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves aggregated top-selling dish metrics within the specified date range.
    /// </summary>
    /// <param name="start">Inclusive start date.</param>
    /// <param name="end">Exclusive end date.</param>
    /// <param name="limit">Maximum number of dishes to return.</param>
    /// <param name="includeExtendedMetrics">Whether to include image URL and dine-in/parcel breakdown.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Top dishes ordered descending by total quantity.</returns>
    Task<List<TopDishDto>> GetTopDishesAsync(DateTime start, DateTime end, int limit, bool includeExtendedMetrics, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves aggregated revenue and item count per category within the specified date range.
    /// </summary>
    /// <param name="start">Inclusive start date.</param>
    /// <param name="end">Exclusive end date.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Category revenue metrics ordered descending by revenue.</returns>
    Task<List<CategoryRevenueDto>> GetCategoryBreakdownAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves hourly order counts within the specified date range.
    /// </summary>
    /// <param name="start">Inclusive start date.</param>
    /// <param name="end">Exclusive end date.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Hourly order metrics ordered ascending by hour.</returns>
    Task<List<HourlyOrderDto>> GetHourlyOrdersAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default);

    /// <summary>
    /// Explicitly loads the <see cref="Order.DiningTable"/> reference for an order.
    /// </summary>
    /// <param name="order">The tracked order entity.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task LoadDiningTableAsync(Order order, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new order to the data context.
    /// </summary>
    /// <param name="order">The order entity to add.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an order entity for update.
    /// </summary>
    /// <param name="order">The order entity to update.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task UpdateAsync(Order order, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an order entity for deletion.
    /// </summary>
    /// <param name="order">The order entity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteAsync(Order order, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks multiple order entities for deletion.
    /// </summary>
    /// <param name="orders">The order entities to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteRangeAsync(IEnumerable<Order> orders, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an order item entity for deletion.
    /// </summary>
    /// <param name="item">The order item entity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteItemAsync(OrderItem item, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks multiple order item entities for deletion.
    /// </summary>
    /// <param name="items">The order item entities to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteItemsRangeAsync(IEnumerable<OrderItem> items, CancellationToken cancellationToken = default);
}
