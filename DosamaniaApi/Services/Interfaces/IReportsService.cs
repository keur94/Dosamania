using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Generates daily and date-range sales, revenue, and expense analytics reports.
/// </summary>
public interface IReportsService
{
    /// <summary>
    /// Computes the daily revenue, payment-method, expense, and dish summary for the target date.
    /// </summary>
    /// <param name="date">Optional target date string (defaults to today UTC).</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The daily summary DTO.</returns>
    Task<DailySummaryDto> GetDailySummaryAsync(string? date, CancellationToken cancellationToken = default);

    /// <summary>
    /// Computes aggregated revenue, dine-in vs. takeaway breakdown, trending dishes, and daily breakdown across a date range.
    /// </summary>
    /// <param name="startDate">Optional range start date string.</param>
    /// <param name="endDate">Optional range end date string.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The date-range report DTO.</returns>
    Task<DateRangeReportDto> GetRangeReportAsync(string? startDate, string? endDate, CancellationToken cancellationToken = default);
}
