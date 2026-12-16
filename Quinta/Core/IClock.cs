using System.Diagnostics;

namespace Quinta.Core;

/// <summary>
/// Time source used by <see cref="TimerEngine"/>. The real app uses
/// <see cref="SystemClock"/>; tests use a fake clock they can move by hand.
/// </summary>
public interface IClock
{
    /// <summary>
    /// Monotonic time (never jumps with system clock changes). Only
    /// differences between two readings are meaningful.
    /// </summary>
    TimeSpan Monotonic { get; }

    /// <summary>Local wall-clock time, used by the target-time mode.</summary>
    DateTime LocalNow { get; }
}

/// <summary>Real clock: <see cref="Stopwatch"/> for elapsed time, <see cref="DateTime.Now"/> for wall time.</summary>
public sealed class SystemClock : IClock
{
    public static readonly SystemClock Instance = new();

    private static readonly long Origin = Stopwatch.GetTimestamp();

    private SystemClock()
    {
    }

    public TimeSpan Monotonic => Stopwatch.GetElapsedTime(Origin);

    public DateTime LocalNow => DateTime.Now;
}
