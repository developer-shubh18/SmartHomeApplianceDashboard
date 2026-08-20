using Microsoft.AspNetCore.SignalR;
using SmartHome.Application.Interfaces;

namespace SmartHome.Api.Hubs;

/// <summary>
/// Strongly-typed SignalR Real-Time Telemetry & Appliance State Hub.
/// Route: /hubs/appliances
/// </summary>
public class ApplianceHub : Hub<IApplianceHubClient>
{
    private readonly ILogger<ApplianceHub> _logger;

    public ApplianceHub(ILogger<ApplianceHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("SignalR client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("SignalR client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Join a specific room's telemetry subscription group.
    /// </summary>
    public async Task JoinRoomGroup(string roomName)
    {
        if (!string.IsNullOrWhiteSpace(roomName))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Room_{roomName.Trim()}");
            _logger.LogDebug("Client {ConnectionId} joined room group: {Room}", Context.ConnectionId, roomName);
        }
    }

    /// <summary>
    /// Leave a specific room's telemetry subscription group.
    /// </summary>
    public async Task LeaveRoomGroup(string roomName)
    {
        if (!string.IsNullOrWhiteSpace(roomName))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Room_{roomName.Trim()}");
            _logger.LogDebug("Client {ConnectionId} left room group: {Room}", Context.ConnectionId, roomName);
        }
    }
}
