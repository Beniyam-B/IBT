using AddisEats.Api.Common;

namespace AddisEats.Api.Storage;

public record PhotoOutcome(PhotoRecord? Photo, int Status = 200, string? Code = null, string? Title = null);

public class PhotoService(IFileStorage storage, PhotoStore store)
{
    // Allow-list: extension -> the content type we serve it as.
    private static readonly Dictionary<string, string> Types = new()
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png", [".webp"] = "image/webp"
    };

    public async Task<PhotoOutcome> StoreAsync(IFormFile? file, string kind, int id, CancellationToken ct)
    {
        if (file is null) return Fail("FILE_MISSING", "Send the image in a form field named 'file'.");
        if (file.Length == 0) return Fail("FILE_EMPTY", "The file is empty.");
        if (file.Length > RequestLimits.MaxPhotoBytes) return Fail("FILE_TOO_LARGE", "The maximum size is 5 MB.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Types.TryGetValue(ext, out var mime))
            return Fail("FILE_TYPE_NOT_ALLOWED", "Only JPEG, PNG and WebP images are accepted.");

        // The declared type is a claim: it catches honest mistakes, never attacks.
        var declared = file.ContentType ?? "";
        var declaredOk = string.Equals(declared, mime, StringComparison.OrdinalIgnoreCase)
            || (mime == "image/jpeg" && string.Equals(declared, "image/jpg", StringComparison.OrdinalIgnoreCase));
        if (!declaredOk) return Fail("FILE_CONTENT_TYPE_MISMATCH", "The declared content type does not match the file extension.");

        // The bytes are the only thing that verifies.
        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAtLeastAsync(header.AsMemory(), header.Length, throwOnEndOfStream: false, ct);
        if (!MatchesSignature(ext, header, read))
            return Fail("FILE_SIGNATURE_MISMATCH", "The file content is not a valid image of the declared type.");
        stream.Position = 0;   // rewind: the signature check consumed the first 12 bytes

        // The stored name is ours: a GUID plus an extension taken from the allow-list, never from the client.
        var stored = $"{Guid.NewGuid():N}{(ext == ".jpeg" ? ".jpg" : ext)}";
        await storage.SaveAsync(stream, stored, ct);   // file first, row second: a failure leaves an orphan file, not a dangling row

        var record = new PhotoRecord(stored, SafeName(file.FileName), mime, file.Length, DateTime.UtcNow);
        PhotoRecord? old;
        try { old = store.Replace(kind, id, record); }
        catch { await storage.DeleteAsync(stored, CancellationToken.None); throw; }   // the row failed: do not leave the file behind

        if (old is not null) await storage.DeleteAsync(old.StoredName, ct);   // replacement removes the previous file
        return new PhotoOutcome(record);
    }

    private static bool MatchesSignature(string ext, byte[] h, int read) => ext switch
    {
        ".jpg" or ".jpeg" => read >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
        ".png" => read >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A,
        ".webp" => read >= 12 && h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50,
        _ => false
    };

    // Display text only: no folders, no control characters, at most 100 characters.
    private static string SafeName(string name)
    {
        var n = new string(Path.GetFileName(name).Where(c => !char.IsControl(c)).ToArray());
        return n.Length > 100 ? n[..100] : n;
    }

    private static PhotoOutcome Fail(string code, string title) => new(null, 400, code, title);
}