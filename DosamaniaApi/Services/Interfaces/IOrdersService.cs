using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Orchestrates dine-in and takeaway order lifecycle operations.
/// </summary>
public interface IOrdersService
{
    /// <summary>
    /// Retrieves orders optionally filtered by status.
    /// </summary>
    /// <param name="status">Optional order status filter.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of order DTOs ordered descending by creation time.</returns>
    Task<List<OrderDto>> GetAllOrdersAsync(string? status, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a single order by identifier.
    /// </summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The order DTO, or <c>null</c> if not found.</returns>
    Task<OrderDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the active open order for a given dining table.
    /// </summary>
    /// <param name="tableId">The dining table identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The active order DTO, or <c>null</c> if the table has no open order.</returns>
    Task<OrderDto?> GetActiveOrderByTableAsync(int tableId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the latest active open takeaway order.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The active takeaway order DTO, or <c>null</c> if none exists.</returns>
    Task<OrderDto?> GetActiveTakeawayOrderAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new dine-in or takeaway order.
    /// </summary>
    /// <param name="request">The order creation payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the created order DTO.</returns>
    Task<ServiceResult<OrderDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a menu product or custom item to an existing open order.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="request">The order item payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated order DTO.</returns>
    Task<ServiceResult<OrderDto>> AddItemAsync(int orderId, AddOrderItemRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing order item (or removes it when quantity is zero or less).
    /// </summary>
    /// <param name="orderId">The parent order identifier.</param>
    /// <param name="itemId">The order item identifier.</param>
    /// <param name="request">The updated item details.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated order DTO, or <c>null</c> if the empty order was removed.</returns>
    Task<ServiceResult<OrderDto?>> UpdateItemAsync(int orderId, int itemId, UpdateOrderItemRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes an item from an open order and releases the order/table if no items remain.
    /// </summary>
    /// <param name="orderId">The parent order identifier.</param>
    /// <param name="itemId">The order item identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated order DTO, or <c>null</c> if the empty order was removed.</returns>
    Task<ServiceResult<OrderDto?>> RemoveItemAsync(int orderId, int itemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an open order as completed and releases its table when no other open orders remain.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the completed order DTO.</returns>
    Task<ServiceResult<OrderDto>> CompleteOrderAsync(int orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reopens a completed or unbilled order and reallocates an available dining table if needed.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the reopened order DTO.</returns>
    Task<ServiceResult<OrderDto>> ReopenOrderAsync(int orderId, CancellationToken cancellationToken = default);
}
