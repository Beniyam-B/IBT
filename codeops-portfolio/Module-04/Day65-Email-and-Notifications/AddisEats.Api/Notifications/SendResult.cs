namespace AddisEats.Api.Notifications;

public enum SendFailure { None, Transient, Permanent }

// A rejected address or a slow provider is an expected outcome, not an exception.
public record SendResult(bool Ok, string? ProviderId = null, SendFailure Failure = SendFailure.None, string? Error = null)
{
    public static SendResult Success(string providerId) => new(true, providerId);
    public static SendResult Transient(string error) => new(false, null, SendFailure.Transient, error);   // worth retrying
    public static SendResult Permanent(string error) => new(false, null, SendFailure.Permanent, error);   // will fail identically forever
}