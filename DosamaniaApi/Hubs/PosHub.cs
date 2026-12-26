using Microsoft.AspNetCore.SignalR;

namespace DosamaniaApi.Hubs;

public class PosHub : Hub
{
    private readonly ILogger<PosHub> _logger;

    public PosHub(ILogger<PosHub> logger)
    {
        _logger = logger;
    }

    public override Task OnConnectedAsync()
    {
        _logger.LogInformation("SignalR client connected: {ConnectionId}", Context.ConnectionId);
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("SignalR client disconnected: {ConnectionId}", Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    public Task Ping()
    {
        return Clients.Caller.SendAsync("Pong", DateTime.UtcNow);
    }
}
