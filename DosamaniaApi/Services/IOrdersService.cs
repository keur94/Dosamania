using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services;

public interface IOrdersService
{
    Task<List<OrderDto>> GetAllOrdersAsync(string? status, CancellationToken cancellationToken = default);
    Task<OrderDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OrderDto?> GetActiveOrderByTableAsync(int tableId, CancellationToken cancellationToken = default);
    Task<OrderDto?> GetActiveTakeawayOrderAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDto>> AddItemAsync(int orderId, AddOrderItemRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDto?>> UpdateItemAsync(int orderId, int itemId, UpdateOrderItemRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDto?>> RemoveItemAsync(int orderId, int itemId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDto>> CompleteOrderAsync(int orderId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDto>> ReopenOrderAsync(int orderId, CancellationToken cancellationToken = default);
}
