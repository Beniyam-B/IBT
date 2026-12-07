using AddisEats.Api.Events;

namespace AddisEats.Api.Ai;

public static class AiExtensions
{
    public static IServiceCollection AddAddisEatsAi(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<ComplaintStore>();
        return services;
    }
}