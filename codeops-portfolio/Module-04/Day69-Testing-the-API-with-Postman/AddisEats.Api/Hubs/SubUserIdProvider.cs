using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

// Our tokens keep "sub" as written (MapInboundClaims = false), so SignalR's default lookup of the
// NameIdentifier claim would find nothing and Clients.User(...) would reach nobody.
public class SubUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst("sub")?.Value;
}