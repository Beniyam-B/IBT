namespace AddisEats.Api.Notifications;

public static class SmsMath
{
    // Plain ASCII fits the 160-character alphabet (a simplification of GSM-7). Any other script, such as
    // Amharic, forces UCS-2, which allows only 70 characters per message and 67 per part when joined.
    public static (int Characters, string Encoding, int Segments) Measure(string text)
    {
        var ucs2 = text.Any(c => c > 0x7F);
        var single = ucs2 ? 70 : 160;
        var multi = ucs2 ? 67 : 153;
        var length = text.Length;
        var segments = length <= single ? 1 : (int)Math.Ceiling(length / (double)multi);
        return (length, ucs2 ? "UCS-2" : "GSM-7", segments);
    }
}