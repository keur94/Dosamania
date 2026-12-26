using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services;

public interface IReportsService
{
    Task<DailySummaryDto> GetDailySummaryAsync(string? date, CancellationToken cancellationToken = default);
    Task<DateRangeReportDto> GetRangeReportAsync(string? startDate, string? endDate, CancellationToken cancellationToken = default);
}
