using System.Text.RegularExpressions;

namespace AddisEats.Api.Notifications;

public static class Clean
{
    // No control characters: a newline in a subject could add headers to the message.
    public static string Header(string? value) =>
        new string((value ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();

    // For plain text: strip markup instead of encoding it, because "&lt;" looks broken to a reader.
    public static string Text(string? value)
    {
        var s = Regex.Replace(value ?? "", @"<(script|style)\b[^>]*>[\s\S]*?</\1\s*>", "", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, "<[^>]*>", "");
        return Header(s);
    }
}