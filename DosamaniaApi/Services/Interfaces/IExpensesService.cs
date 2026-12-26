using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Provides business operations for restaurant expense tracking.
/// </summary>
public interface IExpensesService
{
    /// <summary>
    /// Retrieves expenses optionally filtered by a single date or date range.
    /// </summary>
    /// <param name="date">Optional single date string.</param>
    /// <param name="startDate">Optional range start date string.</param>
    /// <param name="endDate">Optional range end date string.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching expense DTOs ordered descending by date.</returns>
    Task<List<ExpenseDto>> GetAllExpensesAsync(string? date, string? startDate, string? endDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new expense entry.
    /// </summary>
    /// <param name="request">The expense creation payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The created expense DTO.</returns>
    Task<ExpenseDto> CreateExpenseAsync(CreateExpenseRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an expense entry by identifier.
    /// </summary>
    /// <param name="id">The expense identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result indicating success or not-found.</returns>
    Task<ServiceResult> DeleteExpenseAsync(int id, CancellationToken cancellationToken = default);
}
