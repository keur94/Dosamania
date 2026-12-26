namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Broadcasts real-time POS synchronization events to connected clients.
/// </summary>
public interface IPosRealtimeNotifier
{
    /// <summary>
    /// Sends a real-time sync notification describing a state change in the POS system.
    /// </summary>
    /// <param name="eventType">The event name to broadcast.</param>
    /// <param name="orderId">Optional affected order identifier.</param>
    /// <param name="billId">Optional affected bill identifier.</param>
    /// <param name="diningTableId">Optional affected dining table identifier.</param>
    /// <param name="tableName">Optional affected dining table display name.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task NotifyAsync(
        string eventType,
        int? orderId = null,
        int? billId = null,
        int? diningTableId = null,
        string? tableName = null,
        CancellationToken cancellationToken = default);
}
