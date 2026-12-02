using System.Security.Claims;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AddisEats.Api.Auth;

public enum OrderOp { Read, Cancel, UpdateStatus }

internal static class Caller
{
    public static User? Find(ClaimsPrincipal p, UserStore users) =>
        int.TryParse(p.FindFirst("sub")?.Value, out var id) ? users.FindById(id) : null;
}

// A customer may read or cancel only their own order (matched by phone).
public class OrderCustomerHandler(UserStore users) : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext ctx, OperationAuthorizationRequirement req, Order order)
    {
        var u = Caller.Find(ctx.User, users);
        if (u is { Role: Roles.Customer } && u.Phone == order.CustomerPhone
            && req.Name is nameof(OrderOp.Read) or nameof(OrderOp.Cancel))
            ctx.Succeed(req);
        return Task.CompletedTask;
    }
}

// A restaurant may read, cancel and update the status of orders placed with it.
public class OrderRestaurantHandler(UserStore users) : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext ctx, OperationAuthorizationRequirement req, Order order)
    {
        var u = Caller.Find(ctx.User, users);
        if (u is { Role: Roles.Restaurant } && u.RestaurantId == order.RestaurantId)
            ctx.Succeed(req);
        return Task.CompletedTask;
    }
}

// Load, then authorize, then act. A missing order falls through so the action returns its normal 404.
[AttributeUsage(AttributeTargets.Method)]
public class OrderAccessAttribute(OrderOp op) : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext ctx, ActionExecutionDelegate next)
    {
        if (ctx.ActionArguments.TryGetValue("id", out var v) && v is int id)
        {
            var order = AddisEats.Api.Data.SeedData.Orders.FirstOrDefault(o => o.Id == id);
            if (order is not null)
            {
                var auth = ctx.HttpContext.RequestServices.GetRequiredService<IAuthorizationService>();
                var result = await auth.AuthorizeAsync(ctx.HttpContext.User, order,
                    new OperationAuthorizationRequirement { Name = op.ToString() });
                if (!result.Succeeded) { ctx.Result = new ForbidResult(); return; }   // 403, never 401
            }
        }
        await next();
    }
}

// A restaurant user may only act on their own restaurant (reads RestaurantId from the request body).
[AttributeUsage(AttributeTargets.Method)]
public class OwnsRestaurantAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext ctx, ActionExecutionDelegate next)
    {
        var users = ctx.HttpContext.RequestServices.GetRequiredService<UserStore>();
        var me = Caller.Find(ctx.HttpContext.User, users);
        foreach (var arg in ctx.ActionArguments.Values)
            if (arg?.GetType().GetProperty("RestaurantId")?.GetValue(arg) is int rid && me?.RestaurantId != rid)
            { ctx.Result = new ForbidResult(); return; }
        await next();
    }
}