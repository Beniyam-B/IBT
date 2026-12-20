namespace AddisEats.Api.Jobs;

// A job used to demonstrate one mistake and its fix. It carries data, never a token from the request:
// the worker passes its own token, the host's stopping token, which is cancelled only at shutdown.
public record DemoJob : IJob
{
    public string Name => "demo";

    public async Task RunAsync(IServiceProvider services, CancellationToken ct)
    {
        await Task.Delay(300, ct);
        services.GetRequiredService<JobStats>().Note("demo job did its work");
    }
}