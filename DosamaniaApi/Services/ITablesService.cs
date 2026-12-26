using DosamaniaApi.DTOs;
using DosamaniaApi.Models;

namespace DosamaniaApi.Services;

public interface ITablesService
{
    Task<List<TableDto>> GetAllTablesAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult> UpdateTableStatusAsync(int id, string status, CancellationToken cancellationToken = default);
    Task AllocateTableForReopenedOrderAsync(DiningTable originalTable, Order order, CancellationToken cancellationToken = default);
}
