using Microsoft.AspNetCore.SignalR;
using DosamaniaApi.DTOs;
using DosamaniaApi.Hubs;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class PosRealtimeNotifier : IPosRealtimeNotifier
{
    public const string ConnectionIdHeader = "X-SignalR-Connection-Id";

    private readonly IHubContext<PosHub> _hubContext;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<PosRealtimeNotifier> _logger;

    public PosRealtimeNotifier(
        IHubContext<PosHub> hubContext,
        IHttpContextAccessor httpContextAccessor,
        ILogger<PosRealtimeNotifier> logger)
    {
        _hubContext = hubContext;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task NotifyAsync(
        string eventType,
        int? orderId = null,
        int? billId = null,
        int? diningTableId = null,
        string? tableName = null,
        CancellationToken cancellationToken = default)
    {
        var originConnectionId = _httpContextAccessor.HttpContext?
            .Request.Headers[ConnectionIdHeader].FirstOrDefault();

        var payload = new PosSyncEvent(
            EventType: eventType,
            OrderId: orderId,
            BillId: billId,
            DiningTableId: diningTableId,
            TableName: tableName,
            OriginConnectionId: string.IsNullOrWhiteSpace(originConnectionId) ? null : originConnectionId.Trim(),
            OccurredAtUtc: DateTime.UtcNow
        );

        try
        {
            await _hubContext.Clients.All.SendAsync("PosStateChanged", payload, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to broadcast SignalR event {EventType}", eventType);
        }
    }
}
