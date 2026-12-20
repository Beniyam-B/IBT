namespace AddisEats.Api.Jobs;

public static class JobExtensions
{
    public static IServiceCollection AddAddisEatsJobs(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JobOptions>(config.GetSection(JobOptions.SectionName));
        // An explicit shutdown budget: the host waits this long for background work to stop, then gives up.
        services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(10));
        services.AddSingleton<JobStats>();
        services.AddSingleton<JobQueue>();
        services.AddSingleton<IJobQueue>(sp => sp.GetRequiredService<JobQueue>());
        services.AddScoped<AddisEats.Api.Notifications.OrderNotificationProcessor>();
        services.AddSingleton<OrphanedFileSweeper>();
        services.AddHostedService(sp => sp.GetRequiredService<OrphanedFileSweeper>());
        services.AddSingleton<RequestCounter>();
        services.AddSingleton<RestaurantDigestService>();
        services.AddHostedService(sp => sp.GetRequiredService<RestaurantDigestService>());
        services.AddHostedService<NotificationWorker>();
        return services;
    }
}