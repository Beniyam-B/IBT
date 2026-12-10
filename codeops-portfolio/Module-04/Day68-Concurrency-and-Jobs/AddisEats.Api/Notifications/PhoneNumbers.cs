namespace AddisEats.Api.Notifications;

public static class PhoneNumbers
{
    // The Day 58 rule accepts 09, 07 and +251 forms; a provider wants exactly one of them.
    public static string? ToE164(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var d = new string(raw.Where(c => char.IsDigit(c) || c == '+').ToArray());
        if (d.StartsWith("+251") && d.Length == 13) return d;
        if (d.StartsWith("251") && d.Length == 12) return "+" + d;
        if (d.StartsWith("0") && d.Length == 10 && (d[1] == '9' || d[1] == '7')) return "+251" + d[1..];
        return null;
    }
}