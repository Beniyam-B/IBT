namespace AddisEats.Api.Jobs;

// A job used to demonstrate one mistake and its fix.
public record DemoJob(CancellationToken Carried) : IJob
{
    public string Name => "demo";

    public async Task RunAsync(IServiceProvider services, CancellationToken ct)
    {
        await Task.Delay(300, Carried);   // BUG-V1: the request's own token has long finished by the time the worker gets here
        services.GetRequiredService<JobStats>().Note("demo job did its work");
    }
}