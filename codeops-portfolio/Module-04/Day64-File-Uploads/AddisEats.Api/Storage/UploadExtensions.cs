namespace AddisEats.Api.Storage;

public static class UploadExtensions
{
    public static IServiceCollection AddAddisEatsUploads(this IServiceCollection services)
    {
        services.AddScoped<IFileStorage, LocalFileStorage>();
        return services;
    }
}