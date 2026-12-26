using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Provides destructive maintenance operations for clearing transactional POS data.
/// </summary>
public interface IMaintenanceService
{
    /// <summary>
    /// Removes all orders, order items, bills, expenses, and extra temporary tables while resetting base tables to Free.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A summary of the cleared record counts.</returns>
    Task<ResetTransactionsResultDto> ResetTransactionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes transactional data for the specified date (or today UTC) while preserving other days.
    /// </summary>
    /// <param name="date">Optional target date string.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A summary of the cleared record counts.</returns>
    Task<ResetTransactionsResultDto> ResetTodayTransactionsAsync(string? date = null, CancellationToken cancellationToken = default);
}
