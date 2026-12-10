using AddisEats.Api.Auth;
using AddisEats.Api.Models;
using AddisEats.Api.Services.OrderServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

// A hub is a second front door into the API. [Authorize] refuses a connection that carries no valid token,
// and every group join below is authorized again, with the same resource handlers the controllers use (Day 62).
[Authorize]
public class OrderHub(IOrderService orders, IAuthorizationService auth, ILogger<OrderHub> log) : Hub
{
    public async Task Watch(int orderId)
    {
        var result = orders.GetById(orderId);

        // Same answer whether the order is missing or belongs to someone else: a hub must not reveal which ids exist.
        if (!result.IsSuccess || result.Value is null) throw new HubException("Not permitted.");

        var can = await auth.AuthorizeAsync(Context.User!, result.Value, new OperationAuthorizationRequirement { Name = nameof(OrderOp.Read) });
        if (!can.Succeeded)
        {
            log.LogInformation("Hub: watch refused for order {OrderId} (user {UserId})", orderId, Context.UserIdentifier);
            throw new HubException("Not permitted.");   // HubException is the one exception type whose message reaches the client
        }

        var group = Context.User!.IsInRole(Roles.Restaurant) ? OrderGroups.Restaurant(orderId) : OrderGroups.Customer(orderId);
        await Groups.AddToGroupAsync(Context.ConnectionId, group);
        log.LogInformation("Hub: connection joined {Group}", group);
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