using DosamaniaApi.DTOs;
using DosamaniaApi.Models;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Provides dining table state queries, status updates, and reopened-order allocation.
/// </summary>
public interface ITablesService
{
    /// <summary>
    /// Retrieves active dining tables with their current open-order counts, totals, and start times.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of active table DTOs.</returns>
    Task<List<TableDto>> GetAllTablesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the status of a dining table and broadcasts a real-time notification.
    /// </summary>
    /// <param name="id">The dining table identifier.</param>
    /// <param name="status">The new table status.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result indicating success or not-found.</returns>
    Task<ServiceResult> UpdateTableStatusAsync(int id, string status, CancellationToken cancellationToken = default);

    /// <summary>
    /// Assigns the base table or a temporary reopened table to a reopened order without conflicting with other open orders.
    /// </summary>
    /// <param name="originalTable">The table previously associated with the order.</param>
    /// <param name="order">The order being reopened.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task AllocateTableForReopenedOrderAsync(DiningTable originalTable, Order order, CancellationToken cancellationToken = default);
}
