using Microsoft.AspNetCore.Mvc.Filters;

namespace AddisEats.Api.Auth;

// The phone an order is placed under comes from the token, never from the body.
[AttributeUsage(AttributeTargets.Method)]
public class UseCallerPhoneAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext ctx, ActionExecutionDelegate next)
    {
        var users = ctx.HttpContext.RequestServices.GetRequiredService<UserStore>();
        var me = Caller.Find(ctx.HttpContext.User, users);
        if (me is not null)
            foreach (var arg in ctx.ActionArguments.Values)
            {
                var prop = arg?.GetType().GetProperty("Phone");
                if (prop?.SetMethod is not null && prop.PropertyType == typeof(string)) prop.SetValue(arg, me.Phone);
            }
        await next();
    }
}