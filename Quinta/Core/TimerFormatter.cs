namespace Quinta.Core;

public static class TimerFormatter
{
    /// <summary>
    /// Formats a snapshot for display. Countdown and target-time values are
    /// rounded away from zero to the whole second, so a 10:00 countdown shows
    /// 10:00 at start, 00:01 during the last second and -00:01 as soon as it
    /// goes into overtime. The stopwatch keeps truncating.
    /// </summary>
    public static string Format(TimerSnapshot snapshot) =>
        Format(snapshot.Remaining, roundAwayFromZero: snapshot.Mode != TimerMode.Stopwatch);

    public static string Format(TimeSpan value, bool roundAwayFromZero = false)
    {
        var negative = value < TimeSpan.Zero;
        var absolute = value.Duration();

        long totalSeconds = roundAwayFromZero
            ? (absolute.Ticks + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond
            : absolute.Ticks / TimeSpan.TicksPerSecond;

        long hours = totalSeconds / 3600;
        long minutes = totalSeconds / 60 % 60;
        long seconds = totalSeconds % 60;

        var formatted = hours >= 1
            ? $"{hours:00}:{minutes:00}:{seconds:00}"
            : $"{minutes:00}:{seconds:00}";
        return negative && totalSeconds > 0 ? $"-{formatted}" : formatted;
    }
}
