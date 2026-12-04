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
        return services;
    }
}