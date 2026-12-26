namespace DosamaniaApi.Services;

public interface ITableCleanupService
{
    Task<int> ReleaseStaleUnbilledTablesAsync(CancellationToken cancellationToken = default);
}
