using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services;

public interface IMaintenanceService
{
    Task<ResetTransactionsResultDto> ResetTransactionsAsync(CancellationToken cancellationToken = default);
    Task<ResetTransactionsResultDto> ResetTodayTransactionsAsync(string? date = null, CancellationToken cancellationToken = default);
}
