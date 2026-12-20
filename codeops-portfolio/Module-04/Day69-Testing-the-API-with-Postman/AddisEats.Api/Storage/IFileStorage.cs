namespace AddisEats.Api.Storage;

public record StoredFile(string Name, DateTime LastWriteUtc);

// The only place that knows about disks. Module 7 swaps the implementation with one registration line.
public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string storedName, CancellationToken ct);
    Task<Stream?> OpenAsync(string storedName, CancellationToken ct);
    Task DeleteAsync(string storedName, CancellationToken ct);
    Task<IReadOnlyList<StoredFile>> ListAsync(CancellationToken ct);   // for the sweeper
}