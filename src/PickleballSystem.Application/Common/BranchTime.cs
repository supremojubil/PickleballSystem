namespace PickleballSystem.Application.Common;

/// <summary>Conversions between branch-local wall-clock time and UTC.</summary>
public static class BranchTime {
    public static TimeZoneInfo? FindTimeZone(string timeZoneId) {
        try {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException) {
            return null;
        }
        catch (InvalidTimeZoneException) {
            return null;
        }
    }

    /// <summary>
    /// Local time to UTC. A local time that does not exist (the skipped hour when clocks
    /// go forward) is moved one hour ahead instead of throwing.
    /// </summary>
    public static DateTime ToUtc(DateTime localTime, TimeZoneInfo timeZone) {
        var unspecified = DateTime.SpecifyKind(localTime, DateTimeKind.Unspecified);

        if (timeZone.IsInvalidTime(unspecified)) {
            unspecified = unspecified.AddHours(1);
        }

        var utc = TimeZoneInfo.ConvertTimeToUtc(unspecified, timeZone);
        return DateTime.SpecifyKind(utc, DateTimeKind.Utc);
    }

    /// <summary>UTC to local wall-clock time (returned with Kind = Unspecified).</summary>
    public static DateTime ToLocal(DateTime utcTime, TimeZoneInfo timeZone) {
        var utc = DateTime.SpecifyKind(utcTime, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);
        return DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
    }

    /// <summary>A close time of 23:59 or later means the branch is open until midnight.</summary>
    public static int ClosingMinutes(TimeOnly closeTime) {
        var minutes = closeTime.Hour * 60 + closeTime.Minute;
        return minutes >= 23 * 60 + 59 ? 24 * 60 : minutes;
    }
}
