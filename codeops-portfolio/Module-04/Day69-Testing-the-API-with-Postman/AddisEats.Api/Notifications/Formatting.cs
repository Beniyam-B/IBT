using System.Globalization;

namespace AddisEats.Api.Notifications;

// Values reach a template already formatted: formatting is decided once, at the edge.
public static class Formatting
{
    private static readonly TimeZoneInfo Addis = FindAddis();

    private static TimeZoneInfo FindAddis()
    {
        foreach (var id in new[] { "Africa/Addis_Ababa", "E. Africa Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("EAT", TimeSpan.FromHours(3), "East Africa Time", "EAT");   // Ethiopia is UTC+3 all year
    }

    public static string Etb(decimal amount) => amount.ToString("N2", CultureInfo.InvariantCulture) + " ETB";

    public static DateTime ToAddis(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Addis);

    public static DateTime ToUtc(DateTime addisLocal) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(addisLocal, DateTimeKind.Unspecified), Addis);

    public static string When(DateTime utc) => ToAddis(utc).ToString("HH:mm, d MMMM yyyy", CultureInfo.InvariantCulture);

    // A reference a person can read over the phone. The integer id would leak how many orders we have taken.
    public static string Reference(int orderId, DateTime placedUtc) =>
        $"AE-{ToAddis(placedUtc).ToString("yyyy", CultureInfo.InvariantCulture)}-{orderId:D4}";
}