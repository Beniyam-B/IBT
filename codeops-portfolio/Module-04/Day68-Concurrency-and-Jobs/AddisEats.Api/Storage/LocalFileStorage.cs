namespace AddisEats.Api.Storage;

public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IConfiguration config)
    {
        // Outside the project folder, so it is never served as a static file and never committed.
        var configured = config["Storage:Root"];
        var folder = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AddisEats", "uploads")
            : configured;
        _root = Path.GetFullPath(folder);
        Directory.CreateDirectory(_root);
    }

    // Defence in depth: resolve the path first, then check it is still inside the root.
    private string Resolve(string storedName)
    {
        var full = Path.GetFullPath(Path.Combine(_root, storedName));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid file reference.");
        return full;
    }

    public async Task<string> SaveAsync(Stream content, string storedName, CancellationToken ct)
    {
        await using var target = File.Create(Resolve(storedName));
        await content.CopyToAsync(target, ct);
        return storedName;
    }

    public Task<Stream?> OpenAsync(string storedName, CancellationToken ct)
    {
        var path = Resolve(storedName);
        if (!File.Exists(path)) return Task.FromResult<Stream?>(null);
        return Task.FromResult<Stream?>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true));
    }

    public Task DeleteAsync(string storedName, CancellationToken ct)
    {
        var path = Resolve(storedName);
        if (File.Exists(path)) File.Delete(path);   // deleting a file that is already gone is a no-op: the sweeper is safe to repeat
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<StoredFile>> ListAsync(CancellationToken ct)
    {
        IReadOnlyList<StoredFile> files = Directory.EnumerateFiles(_root)
            .Select(p => new StoredFile(Path.GetFileName(p), File.GetLastWriteTimeUtc(p)))
            .ToList();
        return Task.FromResult(files);
    }
}