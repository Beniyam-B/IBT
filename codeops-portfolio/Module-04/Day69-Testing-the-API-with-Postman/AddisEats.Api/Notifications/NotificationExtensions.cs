using AddisEats.Api.Events;

namespace AddisEats.Api.Notifications;

public static class NotificationExtensions
{
    public static IServiceCollection AddAddisEatsNotifications(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<NotificationOptions>(config.GetSection(NotificationOptions.SectionName));
        services.AddSingleton<SendFaults>();
        services.AddScoped<IEmailSender, FileEmailSender>();   // development: files. Module 7: a real provider, this one line changes.
        services.AddSingleton<TemplateRenderer>();
        services.AddSingleton<NotificationStore>();
        services.AddScoped<INotificationChannel, EmailChannel>();   // add a channel = add one line; nothing that raises a notification changes
        services.AddScoped<ISmsSender, FileSmsSender>();   // development: files. Module 7: a real SMS provider.
        services.AddScoped<INotificationChannel, SmsChannel>();
        services.AddScoped<NotificationDispatcher>();
        services.AddSingleton<PreferenceStore>();
        services.AddHttpContextAccessor();
        services.AddSingleton<InMemoryEventBus>();
        services.AddSingleton<IEventBus>(sp => sp.GetRequiredService<InMemoryEventBus>());
        services.AddHostedService<EventDispatcherService>();
        services.AddScoped<IEventHandler<OrderPlaced>, OrderNotificationHandler>();
        services.AddScoped<IEventHandler<OrderStatusChanged>, OrderNotificationHandler>();
        services.AddScoped<IEventHandler<OrderCancelled>, OrderNotificationHandler>();
        return services;
    }
}