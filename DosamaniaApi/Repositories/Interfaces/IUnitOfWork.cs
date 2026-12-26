namespace DosamaniaApi.Repositories.Interfaces;

/// <summary>
/// Coordinates saving pending changes across one or more repositories within a single scoped unit of work.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persists all pending entity changes to the underlying database.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The number of state entries written to the database.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
