using DosamaniaApi.DTOs;
using DosamaniaApi.Models;

namespace DosamaniaApi.Repositories.Interfaces;

/// <summary>
/// Encapsulates database access for dining tables.
/// </summary>
public interface ITableRepository
{
    /// <summary>
    /// Retrieves active dining tables along with their live open-order summary projections.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Projected table summaries ordered by identifier.</returns>
    Task<List<TableDto>> GetActiveTableSummariesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all dining tables from the database.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>All dining table entities.</returns>
    Task<List<DiningTable>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a dining table by its unique identifier.
    /// </summary>
    /// <param name="id">The table identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching dining table, or <c>null</c> if not found.</returns>
    Task<DiningTable?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds a primary (non-reopened) dining table by exact name.
    /// </summary>
    /// <param name="baseName">The base table name.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching base table, or <c>null</c> if not found.</returns>
    Task<DiningTable?> GetBaseByNameAsync(string baseName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds a dining table by its exact name.
    /// </summary>
    /// <param name="name">The table name.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching table, or <c>null</c> if not found.</returns>
    Task<DiningTable?> GetByNameAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new dining table to the data context.
    /// </summary>
    /// <param name="table">The dining table entity to add.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task AddAsync(DiningTable table, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a dining table entity for update.
    /// </summary>
    /// <param name="table">The dining table entity to update.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task UpdateAsync(DiningTable table, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a dining table entity for deletion.
    /// </summary>
    /// <param name="table">The dining table entity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteAsync(DiningTable table, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks multiple dining table entities for deletion.
    /// </summary>
    /// <param name="tables">The dining table entities to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteRangeAsync(IEnumerable<DiningTable> tables, CancellationToken cancellationToken = default);
}
