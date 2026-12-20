using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Auth;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddAddisEatsAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(o =>
        {
            o.AddPolicy("VerifiedRestaurant", p => p.RequireRole(Roles.Restaurant).RequireClaim("verified", "true"));
            // every endpoint needs a token unless it says [AllowAnonymous]
            o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        });
        services.AddSingleton<IAuthorizationHandler, OrderCustomerHandler>();
        services.AddSingleton<IAuthorizationHandler, OrderRestaurantHandler>();
        services.AddSingleton<IAuthorizationHandler, MenuItemOwnerHandler>();
        return services;
    }
}