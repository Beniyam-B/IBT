using AddisEats.Api.Events;

namespace AddisEats.Api.Ai;

public static class AiExtensions
{
    public static IServiceCollection AddAddisEatsAi(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<AiOptions>(config.GetSection(AiOptions.SectionName));
        services.AddSingleton<AiUsage>();
        services.AddSingleton<ComplaintStore>();
        services.AddSingleton<ClassificationCache>();
        services.AddSingleton<AiStandin>();   // development stand-in only

        // a typed client from IHttpClientFactory, with the timeout set explicitly: the default is one hundred seconds
        var timeout = config.GetValue("Ai:TimeoutSeconds", 10);
        services.AddHttpClient<HostedAiClient>(c => c.Timeout = TimeSpan.FromSeconds(timeout));
        services.AddSingleton<FakeAiClient>();
        services.AddSingleton<AiFlag>();
        services.AddScoped<IAiClient, FeatureFlaggedAiClient>();   // every AI call passes the flag

        services.AddScoped<ComplaintClassifier>();
        services.AddScoped<IEventHandler<ComplaintRaised>, ComplaintClassificationHandler>();
        return services;
    }
}