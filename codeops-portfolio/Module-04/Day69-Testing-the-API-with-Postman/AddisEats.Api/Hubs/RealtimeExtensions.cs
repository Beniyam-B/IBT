using AddisEats.Api.Events;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

public static class RealtimeExtensions
{
    public static IServiceCollection AddAddisEatsRealtime(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddSingleton<IUserIdProvider, SubUserIdProvider>();
        services.AddScoped<IEventHandler<OrderStatusChanged>, OrderHubNotifier>();   // registered before the notification handler, so the push runs first
        return services;
    }
}