namespace Quinta.Tests;

/// <summary>Clock that only moves when the test says so.</summary>
public sealed class FakeClock : IClock
{
    public TimeSpan Monotonic { get; private set; } = TimeSpan.FromHours(1);

    public DateTime LocalNow { get; private set; } = new(2026, 12, 16, 20, 0, 0, DateTimeKind.Local);

    public void Advance(TimeSpan amount)
    {
        Monotonic += amount;
        LocalNow += amount;
    }

    public void AdvanceSeconds(double seconds) => Advance(TimeSpan.FromSeconds(seconds));
}
