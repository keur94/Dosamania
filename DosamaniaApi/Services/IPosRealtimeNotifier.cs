namespace DosamaniaApi.Services;

public interface IPosRealtimeNotifier
{
    Task NotifyAsync(
        string eventType,
        int? orderId = null,
        int? billId = null,
        int? diningTableId = null,
        string? tableName = null,
        CancellationToken cancellationToken = default);
}
