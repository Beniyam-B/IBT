using AddisEats.Api.Storage;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Jobs;

// A file whose row never got written (a crash between the two writes) is an orphan and costs disk for ever.
public class OrphanedFileSweeper(IServiceScopeFactory scopes, PhotoStore photos, IOptions<JobOptions> options, ILogger<OrphanedFileSweeper> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            try { await SweepAsync(stopping); }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) { log.LogError(ex, "The sweep failed; trying again next time"); }   // one failure must not end the loop
            try { await Task.Delay(TimeSpan.FromMinutes(options.Value.SweepEveryMinutes), stopping); }   // the stopping token reaches every await
            catch (OperationCanceledException) { break; }
        }
    }

    // Safe to repeat: it only ever deletes files nothing refers to.
    public async Task<IReadOnlyList<string>> SweepAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();   // IFileStorage is scoped
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
        var known = photos.StoredNames().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var cutoff = DateTime.UtcNow.AddMinutes(-options.Value.SweepGraceMinutes);   // a younger file may be mid-upload

        var deleted = new List<string>();
        foreach (var file in await storage.ListAsync(ct))
        {
            if (known.Contains(file.Name) || file.LastWriteUtc > cutoff) continue;
            await storage.DeleteAsync(file.Name, ct);
            deleted.Add(file.Name);
        }
        log.LogInformation("Sweep finished: {Deleted} orphaned file(s) deleted", deleted.Count);   // names are never logged
        return deleted;
    }
}