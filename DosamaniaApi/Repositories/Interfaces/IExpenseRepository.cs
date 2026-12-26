using DosamaniaApi.Models;

namespace DosamaniaApi.Repositories.Interfaces;

/// <summary>
/// Encapsulates database access for restaurant expenses.
/// </summary>
public interface IExpenseRepository
{
    /// <summary>
    /// Retrieves expenses optionally bounded by a date range, ordered descending by date.
    /// </summary>
    /// <param name="start">Inclusive start date filter.</param>
    /// <param name="end">Exclusive end date filter.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching expense entities.</returns>
    Task<List<Expense>> GetAllAsync(DateTime? start = null, DateTime? end = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an expense by its unique identifier.
    /// </summary>
    /// <param name="id">The expense identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching expense, or <c>null</c> if not found.</returns>
    Task<Expense?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Calculates the sum of expense amounts within the given date range.
    /// </summary>
    /// <param name="start">Inclusive start date.</param>
    /// <param name="end">Exclusive end date.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The total expense amount.</returns>
    Task<decimal> GetTotalAmountAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new expense to the data context.
    /// </summary>
    /// <param name="expense">The expense entity to add.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task AddAsync(Expense expense, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an expense entity for update.
    /// </summary>
    /// <param name="expense">The expense entity to update.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task UpdateAsync(Expense expense, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an expense entity for deletion.
    /// </summary>
    /// <param name="expense">The expense entity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteAsync(Expense expense, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks multiple expense entities for deletion.
    /// </summary>
    /// <param name="expenses">The expense entities to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteRangeAsync(IEnumerable<Expense> expenses, CancellationToken cancellationToken = default);
}
