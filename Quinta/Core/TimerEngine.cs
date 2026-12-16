
namespace Quinta.Core;

/// <summary>
/// Timer logic independent from UI.
/// The UI polls GetSnapshot().
/// </summary>
public sealed class TimerEngine
{
    private readonly IClock _clock;

    private TimerMode _mode = TimerMode.Countdown;
    private TimerRunState _state = TimerRunState.Ready;

    private TimeSpan _initialDuration = TimeSpan.FromMinutes(10);
    private TimeSpan _remainingAtAnchor = TimeSpan.FromMinutes(10);
    private TimeSpan _elapsedAtAnchor;

    private TimeSpan _anchor;
    private DateTime _targetLocalTime;

    public TimerEngine() : this(SystemClock.Instance)
    {
    }

    public TimerEngine(IClock clock)
    {
        _clock = clock;
    }

    public TimerMode Mode => _mode;
    public TimerRunState State => _state;

    public void ConfigureCountdown(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration));

        _mode = TimerMode.Countdown;

        _initialDuration = duration;
        _remainingAtAnchor = duration;
        _elapsedAtAnchor = TimeSpan.Zero;

        _state = TimerRunState.Ready;
    }

    /// <summary>
    /// Restores a countdown saved earlier (crash recovery) with an arbitrary
    /// remaining time and run state. A running countdown restarts counting now.
    /// </summary>
    public void RestoreCountdown(TimeSpan duration, TimeSpan remaining, TimerRunState state)
    {
        ConfigureCountdown(duration);

        _remainingAtAnchor = remaining;
        if (state == TimerRunState.Running)
            _anchor = _clock.Monotonic;

        _state = state;
    }

    public void ConfigureStopwatch()
    {
        _mode = TimerMode.Stopwatch;

        _elapsedAtAnchor = TimeSpan.Zero;
        _remainingAtAnchor = TimeSpan.Zero;
        _initialDuration = TimeSpan.Zero;

        _state = TimerRunState.Ready;
    }

    /// <summary>
    /// Target uses local system time.
    /// A past target is overtime by default.
    /// </summary>
    public void ConfigureTargetTime(DateTime targetLocalTime)
    {
        _mode = TimerMode.TargetTime;

        _targetLocalTime = DateTime.SpecifyKind(
            targetLocalTime,
            DateTimeKind.Local);

        _remainingAtAnchor = _targetLocalTime - _clock.LocalNow;

        _initialDuration = _remainingAtAnchor > TimeSpan.Zero
            ? _remainingAtAnchor
            : TimeSpan.Zero;

        _state = TimerRunState.Ready;
    }

    public void StartOrResume()
    {
        if (_state == TimerRunState.Running)
            return;

        if (_mode == TimerMode.TargetTime)
        {
            _remainingAtAnchor = _targetLocalTime - _clock.LocalNow;
        }

        _anchor = _clock.Monotonic;
        _state = TimerRunState.Running;
    }

    public void Pause()
    {
        if (_state != TimerRunState.Running)
            return;

        if (_mode == TimerMode.Countdown)
        {
            _remainingAtAnchor = CountdownRemaining();
        }
        else if (_mode == TimerMode.Stopwatch)
        {
            _elapsedAtAnchor = StopwatchElapsed();
        }
        else
        {
            _remainingAtAnchor = _targetLocalTime - _clock.LocalNow;
        }

        _state = TimerRunState.Paused;
    }

    public void Reset()
    {
        if (_mode == TimerMode.Countdown)
        {
            // Always restore the originally configured duration.
            _remainingAtAnchor = _initialDuration;
            _elapsedAtAnchor = TimeSpan.Zero;
        }
        else if (_mode == TimerMode.Stopwatch)
        {
            _elapsedAtAnchor = TimeSpan.Zero;
        }
        else
        {
            // Target time remains fixed.
            _remainingAtAnchor = _targetLocalTime - _clock.LocalNow;
        }

        _state = TimerRunState.Ready;
    }

    public void AdjustTime(TimeSpan adjustment)
    {
        if (_mode == TimerMode.Stopwatch)
        {
            var elapsed = _state == TimerRunState.Running
                ? StopwatchElapsed()
                : _elapsedAtAnchor;

            _elapsedAtAnchor = elapsed + adjustment;

            if (_elapsedAtAnchor < TimeSpan.Zero)
                _elapsedAtAnchor = TimeSpan.Zero;

            if (_state == TimerRunState.Running)
                _anchor = _clock.Monotonic;

            return;
        }

        var remaining = _state == TimerRunState.Running
            ? (_mode == TimerMode.TargetTime
                ? _targetLocalTime - _clock.LocalNow
                : CountdownRemaining())
            : _remainingAtAnchor;

        remaining += adjustment;

        _remainingAtAnchor = remaining;

        if (_mode == TimerMode.TargetTime)
        {
            // Manual adjustment shifts the target clock time.
            _targetLocalTime = _clock.LocalNow + remaining;
        }

        if (_state == TimerRunState.Running)
            _anchor = _clock.Monotonic;

        // IMPORTANT:
        // AdjustTime never changes _initialDuration.
        // Reset will always restore the configured duration.
    }

    public TimerSnapshot GetSnapshot()
    {
        TimeSpan remaining;
        TimeSpan elapsed;
        double? progress = null;

        if (_mode == TimerMode.Stopwatch)
        {
            elapsed = _state == TimerRunState.Running
                ? StopwatchElapsed()
                : _elapsedAtAnchor;

            remaining = elapsed;
        }
        else
        {
            remaining = _state == TimerRunState.Running
                ? (_mode == TimerMode.TargetTime
                    ? _targetLocalTime - _clock.LocalNow
                    : CountdownRemaining())
                : _remainingAtAnchor;

            elapsed = _initialDuration > TimeSpan.Zero
                ? _initialDuration - remaining
                : TimeSpan.Zero;

            progress = _initialDuration > TimeSpan.Zero
                ? Math.Clamp(
                    elapsed.TotalSeconds / _initialDuration.TotalSeconds,
                    0d,
                    1d)
                : (remaining <= TimeSpan.Zero ? 1d : 0d);
        }

        return new TimerSnapshot(
            _mode,
            _state,
            remaining,
            elapsed,
            progress,
            _mode != TimerMode.Stopwatch && remaining < TimeSpan.Zero);
    }

    private TimeSpan CountdownRemaining()
    {
        return _remainingAtAnchor -
               (_clock.Monotonic - _anchor);
    }

    private TimeSpan StopwatchElapsed()
    {
        return _elapsedAtAnchor +
               (_clock.Monotonic - _anchor);
    }
}
