using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

// A hub is a second front door into the API. [Authorize] refuses a connection that carries no valid token.
[Authorize]
public class OrderHub(ILogger<OrderHub> log) : Hub
{
    public async Task Watch(int orderId)
    {
        // UNSAFE-WATCH: joins whatever group the caller names, with no authorization (exercise 5 fixes this)
        await Groups.AddToGroupAsync(Context.ConnectionId, OrderGroups.Customer(orderId));
    }

    // A new hub instance is created per message, so nothing is kept in fields: state lives in groups and the database.
    public override async Task OnConnectedAsync()
    {
        log.LogInformation("Hub connected {ConnectionId} (user {UserId})", Context.ConnectionId, Context.UserIdentifier);
        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        log.LogInformation("Hub disconnected {ConnectionId}", Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}