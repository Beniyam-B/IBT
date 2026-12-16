using AddisEats.Api.Notifications;

namespace AddisEats.Api.Jobs;

public static class DigestSchedule
{
    // The next time it is `hour`:00 in Addis Ababa, as a UTC instant. It is worked out afresh each time from the clock,
    // so a late run never drifts the schedule, and a restart cannot run it twice for the same day (the job is keyed by date).
    public static DateTime NextRunUtc(DateTime nowUtc, int hour)
    {
        var local = Formatting.ToAddis(nowUtc);
        var target = local.Date.AddHours(hour);
        if (local >= target) target = target.AddDays(1);
        return Formatting.ToUtc(target);
    }
}