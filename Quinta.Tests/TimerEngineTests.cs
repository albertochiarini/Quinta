namespace Quinta.Tests;

public class TimerEngineTests
{
    private readonly FakeClock _clock = new();

    private TimerEngine CreateCountdown(TimeSpan duration)
    {
        var engine = new TimerEngine(_clock);
        engine.ConfigureCountdown(duration);
        return engine;
    }

    private static TimeSpan Min(double minutes) => TimeSpan.FromMinutes(minutes);

    private static TimeSpan Sec(double seconds) => TimeSpan.FromSeconds(seconds);

    // ---- Countdown -------------------------------------------------------

    [Fact]
    public void NewEngine_IsTenMinuteCountdownReady()
    {
        var snapshot = new TimerEngine(_clock).GetSnapshot();

        Assert.Equal(TimerMode.Countdown, snapshot.Mode);
        Assert.Equal(TimerRunState.Ready, snapshot.State);
        Assert.Equal(Min(10), snapshot.Remaining);
    }

    [Fact]
    public void ConfigureCountdown_SetsReadyWithFullDuration()
    {
        var snapshot = CreateCountdown(Min(5)).GetSnapshot();

        Assert.Equal(TimerRunState.Ready, snapshot.State);
        Assert.Equal(Min(5), snapshot.Remaining);
        Assert.Equal(TimeSpan.Zero, snapshot.Elapsed);
        Assert.Equal(0d, snapshot.Progress);
        Assert.False(snapshot.IsOvertime);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void ConfigureCountdown_RejectsZeroOrNegativeDuration(int seconds)
    {
        var engine = new TimerEngine(_clock);

        Assert.Throws<ArgumentOutOfRangeException>(() => engine.ConfigureCountdown(Sec(seconds)));
    }

    [Fact]
    public void Ready_DoesNotCountDown()
    {
        var engine = CreateCountdown(Min(5));

        _clock.Advance(Min(2));

        Assert.Equal(Min(5), engine.GetSnapshot().Remaining);
    }

    [Fact]
    public void Running_CountsDownWithTheClock()
    {
        var engine = CreateCountdown(Min(5));

        engine.StartOrResume();
        _clock.AdvanceSeconds(90);
        var snapshot = engine.GetSnapshot();

        Assert.Equal(TimerRunState.Running, snapshot.State);
        Assert.Equal(Sec(210), snapshot.Remaining);
        Assert.Equal(Sec(90), snapshot.Elapsed);
        Assert.Equal(0.3, snapshot.Progress!.Value, precision: 6);
    }

    [Fact]
    public void Pause_FreezesRemainingAndResumeContinues()
    {
        var engine = CreateCountdown(Min(5));
        engine.StartOrResume();
        _clock.AdvanceSeconds(90);

        engine.Pause();
        _clock.AdvanceSeconds(60);
        Assert.Equal(TimerRunState.Paused, engine.State);
        Assert.Equal(Sec(210), engine.GetSnapshot().Remaining);

        engine.StartOrResume();
        _clock.AdvanceSeconds(30);
        Assert.Equal(Sec(180), engine.GetSnapshot().Remaining);
    }

    [Fact]
    public void StartOrResume_WhileRunning_DoesNotRestartTheCount()
    {
        var engine = CreateCountdown(Min(5));
        engine.StartOrResume();
        _clock.AdvanceSeconds(10);

        engine.StartOrResume();
        _clock.AdvanceSeconds(10);

        Assert.Equal(Sec(280), engine.GetSnapshot().Remaining);
    }

    [Fact]
    public void Pause_WhenNotRunning_DoesNothing()
    {
        var engine = CreateCountdown(Min(5));

        engine.Pause();

        Assert.Equal(TimerRunState.Ready, engine.State);
    }

    [Fact]
    public void PastZero_GoesIntoOvertime()
    {
        var engine = CreateCountdown(Min(1));
        engine.StartOrResume();

        _clock.AdvanceSeconds(61);
        var snapshot = engine.GetSnapshot();

        Assert.Equal(Sec(-1), snapshot.Remaining);
        Assert.True(snapshot.IsOvertime);
        Assert.Equal(1d, snapshot.Progress);
        Assert.Equal(TimerRunState.Running, snapshot.State);
    }

    [Fact]
    public void ExactlyZero_IsNotOvertime()
    {
        var engine = CreateCountdown(Min(1));
        engine.StartOrResume();

        _clock.AdvanceSeconds(60);

        Assert.False(engine.GetSnapshot().IsOvertime);
    }

    [Fact]
    public void Reset_RestoresConfiguredDurationEvenAfterAdjustments()
    {
        var engine = CreateCountdown(Min(5));
        engine.StartOrResume();
        _clock.AdvanceSeconds(100);
        engine.AdjustTime(Min(2));

        engine.Reset();
        _clock.AdvanceSeconds(10);
        var snapshot = engine.GetSnapshot();

        Assert.Equal(TimerRunState.Ready, snapshot.State);
        Assert.Equal(Min(5), snapshot.Remaining);
    }

    [Fact]
    public void AdjustTime_WhileRunning_ShiftsRemainingAndKeepsCounting()
    {
        var engine = CreateCountdown(Min(5));
        engine.StartOrResume();
        _clock.AdvanceSeconds(60);

        engine.AdjustTime(Sec(60));
        Assert.Equal(Min(5), engine.GetSnapshot().Remaining);

        _clock.AdvanceSeconds(30);
        Assert.Equal(Sec(270), engine.GetSnapshot().Remaining);
    }

    [Fact]
    public void AdjustTime_WhileReady_ChangesRemainingButNotTheDuration()
    {
        var engine = CreateCountdown(Min(5));

        engine.AdjustTime(Min(-2));
        Assert.Equal(Min(3), engine.GetSnapshot().Remaining);

        engine.Reset();
        Assert.Equal(Min(5), engine.GetSnapshot().Remaining);
    }

    [Fact]
    public void AdjustTime_AboveTheDuration_KeepsProgressAtZero()
    {
        var engine = CreateCountdown(Min(5));

        engine.AdjustTime(Min(1));

        Assert.Equal(0d, engine.GetSnapshot().Progress);
    }

    [Fact]
    public void AdjustTime_BelowZero_GoesIntoOvertime()
    {
        var engine = CreateCountdown(Min(1));

        engine.AdjustTime(Min(-2));

        var snapshot = engine.GetSnapshot();
        Assert.Equal(Min(-1), snapshot.Remaining);
        Assert.True(snapshot.IsOvertime);
    }

    [Fact]
    public void RestoreCountdown_Paused_KeepsRemainingFrozen()
    {
        var engine = new TimerEngine(_clock);

        engine.RestoreCountdown(Min(10), Min(3), TimerRunState.Paused);
        _clock.Advance(Min(1));
        var snapshot = engine.GetSnapshot();

        Assert.Equal(TimerRunState.Paused, snapshot.State);
        Assert.Equal(Min(3), snapshot.Remaining);
        Assert.Equal(Min(7), snapshot.Elapsed);
    }

    [Fact]
    public void RestoreCountdown_Running_CountsFromRestore()
    {
        var engine = new TimerEngine(_clock);

        engine.RestoreCountdown(Min(10), Min(3), TimerRunState.Running);
        _clock.Advance(Min(1));

        Assert.Equal(Min(2), engine.GetSnapshot().Remaining);
    }

    [Fact]
    public void RestoreCountdown_ThenReset_GoesBackToTheFullDuration()
    {
        var engine = new TimerEngine(_clock);
        engine.RestoreCountdown(Min(10), Min(3), TimerRunState.Paused);

        engine.Reset();

        Assert.Equal(Min(10), engine.GetSnapshot().Remaining);
    }

    // ---- Stopwatch -------------------------------------------------------

    [Fact]
    public void Stopwatch_CountsUpWithoutProgressOrOvertime()
    {
        var engine = new TimerEngine(_clock);
        engine.ConfigureStopwatch();
        engine.StartOrResume();

        _clock.AdvanceSeconds(75);
        var snapshot = engine.GetSnapshot();

        Assert.Equal(TimerMode.Stopwatch, snapshot.Mode);
        Assert.Equal(Sec(75), snapshot.Elapsed);
        Assert.Equal(Sec(75), snapshot.Remaining);
        Assert.Null(snapshot.Progress);
        Assert.False(snapshot.IsOvertime);
    }

    [Fact]
    public void Stopwatch_PauseResumeAccumulates()
    {
        var engine = new TimerEngine(_clock);
        engine.ConfigureStopwatch();
        engine.StartOrResume();
        _clock.AdvanceSeconds(20);
        engine.Pause();
        _clock.AdvanceSeconds(100);
        engine.StartOrResume();
        _clock.AdvanceSeconds(5);

        Assert.Equal(Sec(25), engine.GetSnapshot().Elapsed);
    }

    [Fact]
    public void Stopwatch_AdjustNeverGoesBelowZero()
    {
        var engine = new TimerEngine(_clock);
        engine.ConfigureStopwatch();
        engine.StartOrResume();
        _clock.AdvanceSeconds(30);

        engine.AdjustTime(Min(-10));
        Assert.Equal(TimeSpan.Zero, engine.GetSnapshot().Elapsed);

        _clock.AdvanceSeconds(4);
        Assert.Equal(Sec(4), engine.GetSnapshot().Elapsed);
    }

    [Fact]
    public void Stopwatch_ResetGoesBackToZero()
    {
        var engine = new TimerEngine(_clock);
        engine.ConfigureStopwatch();
        engine.StartOrResume();
        _clock.AdvanceSeconds(30);

        engine.Reset();

        Assert.Equal(TimerRunState.Ready, engine.State);
        Assert.Equal(TimeSpan.Zero, engine.GetSnapshot().Elapsed);
    }

    // ---- Target time -----------------------------------------------------

    [Fact]
    public void TargetTime_CountsDownToTheClockTime()
    {
        var engine = new TimerEngine(_clock);
        engine.ConfigureTargetTime(_clock.LocalNow + Min(30));
        Assert.Equal(Min(30), engine.GetSnapshot().Remaining);

        engine.StartOrResume();
        _clock.Advance(Min(10));

        Assert.Equal(Min(20), engine.GetSnapshot().Remaining);
    }

    [Fact]
    public void TargetTime_InThePast_IsOvertimeWithFullProgress()
    {
        var engine = new TimerEngine(_clock);

        engine.ConfigureTargetTime(_clock.LocalNow - Min(5));
        var snapshot = engine.GetSnapshot();

        Assert.Equal(Min(-5), snapshot.Remaining);
        Assert.True(snapshot.IsOvertime);
        Assert.Equal(1d, snapshot.Progress);
    }

    [Fact]
    public void TargetTime_PauseDoesNotMoveTheTarget()
    {
        var engine = new TimerEngine(_clock);
        engine.ConfigureTargetTime(_clock.LocalNow + Min(30));
        engine.StartOrResume();
        _clock.Advance(Min(5));

        engine.Pause();
        _clock.Advance(Min(5));
        Assert.Equal(Min(25), engine.GetSnapshot().Remaining);

        engine.StartOrResume();
        Assert.Equal(Min(20), engine.GetSnapshot().Remaining);
    }

    [Fact]
    public void TargetTime_AdjustShiftsTheTarget()
    {
        var engine = new TimerEngine(_clock);
        engine.ConfigureTargetTime(_clock.LocalNow + Min(30));
        engine.StartOrResume();
        _clock.Advance(Min(10));

        engine.AdjustTime(Min(5));
        _clock.Advance(Min(1));

        Assert.Equal(Min(24), engine.GetSnapshot().Remaining);
    }
}
