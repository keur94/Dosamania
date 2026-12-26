namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Releases stale unbilled orders, unpaid bills, and orphaned dining tables past the configured timeout.
/// </summary>
public interface ITableCleanupService
{
    /// <summary>
    /// Finds and cleans up stale unbilled dining table orders and unpaid bills older than the configured timeout.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The number of stale orders or bills removed.</returns>
    Task<int> ReleaseStaleUnbilledTablesAsync(CancellationToken cancellationToken = default);
}
