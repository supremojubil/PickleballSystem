namespace PickleballSystem.Domain.Common;

/// <summary>
/// Helpers for the day/time windows of court rates.
/// All times are local time in the branch's time zone.
/// </summary>
public static class RateSchedule {
    public const int MinutesPerDay = 1440;

    /// <summary>
    /// Prices are calculated per 30-minute slice, so rate windows and bookings must
    /// start and end on 30-minute marks.
    /// </summary>
    public const int SliceMinutes = 30;

    private static readonly DayOfWeek[] MondayFirst =
    {
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    };

    public static int ToDayMask(IEnumerable<DayOfWeek> days) {
        var mask = 0;

        foreach (var day in days) {
            mask |= 1 << (int)day;
        }

        return mask;
    }

    public static bool IncludesDay(int mask, DayOfWeek day) {
        return (mask & (1 << (int)day)) != 0;
    }

    public static List<DayOfWeek> ToDays(int mask) {
        return MondayFirst.Where(day => IncludesDay(mask, day)).ToList();
    }

    public static int StartMinutes(TimeOnly time) {
        return time.Hour * 60 + time.Minute;
    }

    /// <summary>An end time of 00:00 means the end of the day (24:00).</summary>
    public static int EndMinutes(TimeOnly time) {
        var minutes = StartMinutes(time);
        return minutes == 0 ? MinutesPerDay : minutes;
    }
}
