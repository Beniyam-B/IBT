using System.Collections.Concurrent;

namespace AddisEats.Api.Storage;

// The "row": what we know about a stored photo. In memory until Module 5 gives us a database.
public record PhotoRecord(string StoredName, string OriginalName, string ContentType, long Length, DateTime UploadedUtc);

public class PhotoStore
{
    private readonly ConcurrentDictionary<string, PhotoRecord> _rows = new();
    private static string Key(string kind, int id) => $"{kind}:{id}";

    public PhotoRecord? Get(string kind, int id) => _rows.TryGetValue(Key(kind, id), out var r) ? r : null;

    // Returns the record that was replaced, so the caller can delete its file.
    public PhotoRecord? Replace(string kind, int id, PhotoRecord record)
    {
        PhotoRecord? old = null;
        _rows.AddOrUpdate(Key(kind, id), record, (_, existing) => { old = existing; return record; });
        return old;
    }

    // every file name the database knows about: anything else on disk is an orphan
    public IReadOnlyCollection<string> StoredNames() => _rows.Values.Select(r => r.StoredName).ToList();
}