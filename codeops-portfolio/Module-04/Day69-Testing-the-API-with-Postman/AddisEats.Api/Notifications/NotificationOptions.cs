namespace AddisEats.Api.Notifications;

public class NotificationOptions
{
    public const string SectionName = "Notifications";

    public string From { get; set; } = "Addis Eats <orders@addiseats.example>";
    public string ReplyTo { get; set; } = "support@addiseats.example";   // a real reply-to, not noreply
    public string OutboxRoot { get; set; } = "";                         // empty = %LOCALAPPDATA%\AddisEats\outbox
    public int MaxAttempts { get; set; } = 5;
    public double RetryBaseSeconds { get; set; } = 1;                    // waits 1, 2, 4, 8 seconds between attempts

    public string EnsureOutbox()
    {
        var folder = string.IsNullOrWhiteSpace(OutboxRoot)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AddisEats", "outbox")
            : OutboxRoot;
        var full = Path.GetFullPath(folder);
        Directory.CreateDirectory(full);
        return full;
    }
}