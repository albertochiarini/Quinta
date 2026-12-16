namespace Quinta.Core;

/// <summary>
/// What happened to the timer when an item of the rundown was edited.
/// </summary>
public enum LiveEditResult
{
    /// <summary>The edited item is not on air: nothing to do on the timer.</summary>
    NotLive,

    /// <summary>On air, duration unchanged: only title/speaker need refreshing.</summary>
    TextOnly,

    /// <summary>On air and stopped: the new duration was loaded right away.</summary>
    DurationApplied,

    /// <summary>On air and running or paused: the new duration applies at the next GO or RESET.</summary>
    DurationDeferred
}

/// <summary>
/// Live state of the show, independent from the UI: the event, the item on
/// air and the timer engine, plus the rules that tie them together (GO,
/// transport, auto-advance, edits to the rundown while on air).
/// <para>
/// The item on air is independent from the selection in the rundown list:
/// only <see cref="Go"/>, <see cref="Cue"/>, auto-advance and restore change it.
/// </para>
/// <see cref="Changed"/> is raised after every change of the item on air or
/// of the timer state, so the UI can refresh and persist the live state.
/// </summary>
public sealed class ShowController
{
    private readonly TimerEngine _engine;
    private bool _zeroReachedForLiveItem;

    public ShowController() : this(SystemClock.Instance)
    {
    }

    public ShowController(IClock clock)
    {
        _engine = new TimerEngine(clock);
    }

    public event Action? Changed;

    public StageEvent Event { get; } = new();

    /// <summary>The item loaded in the engine ("in onda"), or null.</summary>
    public RundownItem? LiveItem { get; private set; }

    public TimerRunState State => _engine.State;

    public bool IsTimerActive => _engine.State is TimerRunState.Running or TimerRunState.Paused;

    public TimerSnapshot GetSnapshot() => _engine.GetSnapshot();

    public bool IsLive(RundownItem item) => LiveItem?.Id == item.Id;

    // ---- Event ------------------------------------------------------------

    /// <summary>
    /// Replaces the event with <paramref name="loaded"/> and cues its first
    /// item, stopped. Returns the cued item, or null for an empty rundown.
    /// </summary>
    public RundownItem? ApplyEvent(StageEvent loaded)
    {
        Event.SchemaVersion = StageEvent.CurrentSchemaVersion;
        Event.Name = loaded.Name;
        Event.AutoAdvance = loaded.AutoAdvance;
        Event.Rundown.Clear();
        Event.Rundown.AddRange(loaded.Rundown);

        _engine.Pause();
        LiveItem = null;
        _zeroReachedForLiveItem = false;

        if (Event.Rundown.Count == 0)
        {
            ClearLiveItem();
            return null;
        }

        Cue(Event.Rundown[0]);
        return Event.Rundown[0];
    }

    public void NewEvent(string name)
    {
        Event.SchemaVersion = StageEvent.CurrentSchemaVersion;
        Event.Name = name;
        Event.AutoAdvance = false;
        Event.Rundown.Clear();
        _engine.Pause();
        ClearLiveItem();
    }

    // ---- Item on air ------------------------------------------------------

    /// <summary>Loads an item and starts it.</summary>
    public void Go(RundownItem item) => Load(item, startImmediately: true);

    /// <summary>
    /// The question to ask before GO on <paramref name="item"/>, or null when
    /// GO can go ahead without confirmation. Replacing a running or paused
    /// timer always asks, also when it is the same item (restart).
    /// </summary>
    public string? GoConfirmationQuestion(RundownItem item)
    {
        if (!IsTimerActive)
            return null;

        string state = State == TimerRunState.Running ? "in corso" : "in pausa";
        if (LiveItem?.Id == item.Id)
            return $"\"{item.Title}\" è già in onda ({state}).\n\nRipartire da capo?";

        return $"C'è un timer {state}" +
               (LiveItem is null ? "" : $" su \"{LiveItem.Title}\"") +
               $".\n\nFermarlo e mandare in onda \"{item.Title}\"?";
    }

    /// <summary>Loads an item, stopped.</summary>
    public void Cue(RundownItem item) => Load(item, startImmediately: false);

    /// <summary>Cues an item only when nothing is on air. Returns true if it was cued.</summary>
    public bool CueIfIdle(RundownItem item)
    {
        if (LiveItem is not null || IsTimerActive)
            return false;

        Cue(item);
        return true;
    }

    public void ClearLiveItem()
    {
        LiveItem = null;
        _zeroReachedForLiveItem = false;
        _engine.ConfigureCountdown(StageEventFile.FallbackDuration);
        OnChanged();
    }

    /// <summary>Puts back an item on air with a saved remaining time (crash recovery).</summary>
    public void Restore(RundownItem item, TimeSpan duration, TimeSpan remaining, TimerRunState state)
    {
        LiveItem = item;
        _engine.RestoreCountdown(duration, remaining, state);
        // Already past zero: do not fire auto-advance on restore, the operator decides.
        _zeroReachedForLiveItem = remaining <= TimeSpan.Zero;
        OnChanged();
    }

    /// <summary>Snapshot of what is on air, to be saved for crash recovery.</summary>
    public LiveState CaptureLiveState(DateTime nowUtc)
    {
        var snapshot = _engine.GetSnapshot();
        return new LiveState
        {
            ItemId = LiveItem?.Id,
            State = snapshot.State,
            Remaining = snapshot.Remaining,
            // For a countdown, elapsed = duration - remaining.
            Duration = snapshot.Remaining + snapshot.Elapsed,
            SavedAtUtc = nowUtc
        };
    }

    private void Load(RundownItem item, bool startImmediately)
    {
        LiveItem = item;
        _engine.ConfigureCountdown(item.Duration);
        _zeroReachedForLiveItem = false;
        if (startImmediately)
            _engine.StartOrResume();
        OnChanged();
    }

    // ---- Transport --------------------------------------------------------

    /// <summary>
    /// PLAY. With nothing on air it behaves like GO on <paramref name="selected"/>.
    /// </summary>
    public void StartOrResume(RundownItem? selected)
    {
        if (LiveItem is null && !IsTimerActive && selected is not null)
        {
            Go(selected);
            return;
        }

        _engine.StartOrResume();
        OnChanged();
    }

    /// <summary>Single PLAY/PAUSE button: pauses a running timer, otherwise plays.</summary>
    public void TogglePlayPause(RundownItem? selected)
    {
        if (_engine.State == TimerRunState.Running)
            Pause();
        else
            StartOrResume(selected);
    }

    public void Pause()
    {
        _engine.Pause();
        OnChanged();
    }

    /// <summary>
    /// Restores the live item's current duration, so an edit made while on
    /// air takes effect here.
    /// </summary>
    public void Reset()
    {
        if (LiveItem is not null && _engine.Mode == TimerMode.Countdown)
            _engine.ConfigureCountdown(LiveItem.Duration);
        else
            _engine.Reset();

        _zeroReachedForLiveItem = false;
        OnChanged();
    }

    public void AdjustTime(TimeSpan adjustment)
    {
        _engine.AdjustTime(adjustment);
        OnChanged();
    }

    /// <summary>
    /// Call on every display refresh. The first time a running countdown
    /// reaches zero, with auto-advance on, the item after the one on air
    /// (not the selected one) is started. Returns that item, or null.
    /// </summary>
    public RundownItem? CheckCountdownCompletion(TimerSnapshot snapshot)
    {
        if (_engine.Mode != TimerMode.Countdown)
            return null;

        // Back above zero (time added after overtime): arm auto-advance again,
        // so the next time the countdown runs out it moves on.
        if (snapshot.Remaining > TimeSpan.Zero)
        {
            _zeroReachedForLiveItem = false;
            return null;
        }

        if (snapshot.State != TimerRunState.Running || _zeroReachedForLiveItem)
            return null;

        _zeroReachedForLiveItem = true;
        if (!Event.AutoAdvance || LiveItem is null)
            return null;

        var liveId = LiveItem.Id;
        int nextIndex = Event.Rundown.FindIndex(item => item.Id == liveId) + 1;
        if (nextIndex <= 0 || nextIndex >= Event.Rundown.Count)
            return null;

        var next = Event.Rundown[nextIndex];
        Go(next);
        return next;
    }

    // ---- Rundown edits ----------------------------------------------------

    /// <summary>Adds an item; it is cued only if nothing is on air.</summary>
    public void AddItem(RundownItem item)
    {
        Event.Rundown.Add(item);
        CueIfIdle(item);
    }

    /// <summary>
    /// Call after an item was edited. Title and speaker of the live item
    /// update right away and the timer is never stopped: a new duration
    /// applies at the next GO or RESET, or immediately if the timer is stopped.
    /// </summary>
    public LiveEditResult ApplyEdit(RundownItem item, TimeSpan previousDuration)
    {
        if (!IsLive(item))
            return LiveEditResult.NotLive;

        LiveEditResult result;
        if (item.Duration == previousDuration)
        {
            result = LiveEditResult.TextOnly;
        }
        else if (IsTimerActive)
        {
            result = LiveEditResult.DurationDeferred;
        }
        else
        {
            Cue(item);
            return LiveEditResult.DurationApplied;
        }

        OnChanged();
        return result;
    }

    /// <summary>
    /// Removes an item. Removing the item on air stops the timer.
    /// Returns true if the removed item was on air.
    /// </summary>
    public bool RemoveItem(RundownItem item)
    {
        bool wasLive = IsLive(item);
        Event.Rundown.Remove(item);

        if (wasLive)
            ClearLiveItem();

        return wasLive;
    }

    /// <summary>Moves an item up (-1) or down (+1). Never touches the timer.</summary>
    public bool MoveItem(int index, int direction)
    {
        int targetIndex = index + direction;
        if (index < 0 || index >= Event.Rundown.Count || targetIndex < 0 || targetIndex >= Event.Rundown.Count)
            return false;

        var item = Event.Rundown[index];
        Event.Rundown.RemoveAt(index);
        Event.Rundown.Insert(targetIndex, item);
        return true;
    }

    private void OnChanged() => Changed?.Invoke();
}
