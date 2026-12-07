using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Auth;

// Only a verified restaurant may change the photo of a menu item that belongs to it.
public class MenuItemOwnerHandler(UserStore users) : AuthorizationHandler<OperationAuthorizationRequirement, MenuItem>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext ctx, OperationAuthorizationRequirement req, MenuItem item)
    {
        var u = Caller.Find(ctx.User, users);
        if (u is { Role: Roles.Restaurant, Verified: true } && u.RestaurantId == item.RestaurantId && req.Name == "UploadPhoto")
            ctx.Succeed(req);
        return Task.CompletedTask;
    }
}