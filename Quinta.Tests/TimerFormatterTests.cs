namespace Quinta.Tests;

public class TimerFormatterTests
{
    [Theory]
    [InlineData(600.0, "10:00")]
    [InlineData(599.9, "10:00")]
    [InlineData(599.0, "09:59")]
    [InlineData(0.2, "00:01")]
    [InlineData(0.0, "00:00")]
    [InlineData(-0.2, "-00:01")]
    [InlineData(-65.0, "-01:05")]
    [InlineData(3599.5, "01:00:00")]
    [InlineData(3600.0, "01:00:00")]
    [InlineData(5025.0, "01:23:45")]
    public void RoundedAwayFromZero(double seconds, string expected)
    {
        Assert.Equal(expected, TimerFormatter.Format(TimeSpan.FromSeconds(seconds), roundAwayFromZero: true));
    }

    [Theory]
    [InlineData(599.9, "09:59")]
    [InlineData(0.9, "00:00")]
    [InlineData(-0.2, "00:00")]
    [InlineData(-1.5, "-00:01")]
    [InlineData(3599.5, "59:59")]
    public void TruncatedByDefault(double seconds, string expected)
    {
        Assert.Equal(expected, TimerFormatter.Format(TimeSpan.FromSeconds(seconds)));
    }

    [Theory]
    [InlineData(TimerMode.Countdown, "00:02")]
    [InlineData(TimerMode.TargetTime, "00:02")]
    [InlineData(TimerMode.Stopwatch, "00:01")]
    public void Snapshot_RoundsExceptForTheStopwatch(TimerMode mode, string expected)
    {
        var snapshot = new TimerSnapshot(mode, TimerRunState.Running, TimeSpan.FromSeconds(1.9), TimeSpan.Zero, null, false);

        Assert.Equal(expected, TimerFormatter.Format(snapshot));
    }

    [Fact]
    public void Countdown_ShowsFullDurationAtStartAndMinusOneInOvertime()
    {
        var clock = new FakeClock();
        var engine = new TimerEngine(clock);
        engine.ConfigureCountdown(TimeSpan.FromMinutes(10));
        engine.StartOrResume();

        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal("10:00", TimerFormatter.Format(engine.GetSnapshot()));

        clock.Advance(TimeSpan.FromSeconds(599.5));
        Assert.Equal("00:01", TimerFormatter.Format(engine.GetSnapshot()));

        clock.Advance(TimeSpan.FromSeconds(0.5));
        Assert.Equal("-00:01", TimerFormatter.Format(engine.GetSnapshot()));
    }
}
