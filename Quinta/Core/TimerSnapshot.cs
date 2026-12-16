namespace Quinta.Core;

public sealed record TimerSnapshot(TimerMode Mode, TimerRunState State, TimeSpan Remaining, TimeSpan Elapsed, double? Progress, bool IsOvertime);
