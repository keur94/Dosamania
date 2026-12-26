using DosamaniaApi.Models;

namespace DosamaniaApi.Repositories.Interfaces;

/// <summary>
/// Encapsulates database access for customer bills.
/// </summary>
public interface IBillRepository
{
    /// <summary>
    /// Retrieves bills with full order and table details, optionally filtered by date range.
    /// </summary>
    /// <param name="start">Inclusive start date filter.</param>
    /// <param name="end">Exclusive end date filter.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Bills ordered descending by creation time.</returns>
    Task<List<Bill>> GetAllWithDetailsAsync(DateTime? start = null, DateTime? end = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves bills created within a date range (optionally including order and table references).
    /// </summary>
    /// <param name="start">Inclusive start date.</param>
    /// <param name="end">Exclusive end date.</param>
    /// <param name="includeOrderAndTable">Whether to include order and dining table navigation properties.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Matching bill entities.</returns>
    Task<List<Bill>> GetByDateRangeAsync(DateTime start, DateTime end, bool includeOrderAndTable = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves bills for maintenance cleanup by optional date range and associated order identifiers.
    /// </summary>
    /// <param name="start">Optional inclusive start date.</param>
    /// <param name="end">Optional exclusive end date.</param>
    /// <param name="orderIds">Optional order identifiers whose bills should also be matched.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Matching bill entities.</returns>
    Task<List<Bill>> GetForCleanupAsync(DateTime? start = null, DateTime? end = null, IEnumerable<int>? orderIds = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a bill by its unique identifier with optional order/item/table includes.
    /// </summary>
    /// <param name="id">The bill identifier.</param>
    /// <param name="includeFullOrderDetails">Whether to eagerly load order items, products, categories, and dining table.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching bill, or <c>null</c> if not found.</returns>
    Task<Bill?> GetByIdAsync(int id, bool includeFullOrderDetails = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a bill including its order and order items for editing.
    /// </summary>
    /// <param name="id">The bill identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching bill, or <c>null</c> if not found.</returns>
    Task<Bill?> GetByIdWithOrderItemsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a bill already exists for the specified order.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns><c>true</c> if a bill exists; otherwise, <c>false</c>.</returns>
    Task<bool> ExistsForOrderAsync(int orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves stale unpaid dining-table bills created on or before the cutoff timestamp.
    /// </summary>
    /// <param name="cutoffUtc">The UTC cutoff timestamp.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Matching stale unpaid bills with order and items loaded.</returns>
    Task<List<Bill>> GetStaleUnpaidDiningBillsAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves distinct dining table identifiers referenced by bills not in the excluded IDs list.
    /// </summary>
    /// <param name="excludedBillIds">Bill identifiers to exclude.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Distinct referenced dining table identifiers.</returns>
    Task<List<int>> GetRemainingTableIdsAsync(IEnumerable<int> excludedBillIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new bill to the data context.
    /// </summary>
    /// <param name="bill">The bill entity to add.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task AddAsync(Bill bill, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a bill entity for update.
    /// </summary>
    /// <param name="bill">The bill entity to update.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task UpdateAsync(Bill bill, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a bill entity for deletion.
    /// </summary>
    /// <param name="bill">The bill entity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteAsync(Bill bill, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks multiple bill entities for deletion.
    /// </summary>
    /// <param name="bills">The bill entities to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteRangeAsync(IEnumerable<Bill> bills, CancellationToken cancellationToken = default);
}
