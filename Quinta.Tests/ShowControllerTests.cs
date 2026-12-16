namespace Quinta.Tests;

public class ShowControllerTests
{
    private readonly FakeClock _clock = new();
    private readonly ShowController _show;
    private readonly RundownItem _first = Item("Apertura", 5);
    private readonly RundownItem _second = Item("Keynote", 20);
    private readonly RundownItem _third = Item("Panel", 30);
    private int _changes;

    public ShowControllerTests()
    {
        _show = new ShowController(_clock);
        _show.Changed += () => _changes++;
        _show.ApplyEvent(new StageEvent { Name = "Convegno", Rundown = { _first, _second, _third } });
        _changes = 0;
    }

    private static RundownItem Item(string title, int minutes) =>
        new() { Title = title, Duration = TimeSpan.FromMinutes(minutes) };

    private TimerSnapshot Tick() => _show.GetSnapshot();

    // ---- Loading an event ---------------------------------------------------

    [Fact]
    public void ApplyEvent_CuesTheFirstItemStopped()
    {
        Assert.Same(_first, _show.LiveItem);
        Assert.Equal(TimerRunState.Ready, _show.State);
        Assert.Equal(TimeSpan.FromMinutes(5), Tick().Remaining);
    }

    [Fact]
    public void ApplyEvent_WhileRunning_StopsAndCuesTheNewFirstItem()
    {
        _show.Go(_second);
        var other = Item("Altro", 7);

        var cued = _show.ApplyEvent(new StageEvent { Name = "Altro evento", AutoAdvance = true, Rundown = { other } });

        Assert.Same(other, cued);
        Assert.Same(other, _show.LiveItem);
        Assert.Equal(TimerRunState.Ready, _show.State);
        Assert.Equal("Altro evento", _show.Event.Name);
        Assert.True(_show.Event.AutoAdvance);
        Assert.Equal(StageEvent.CurrentSchemaVersion, _show.Event.SchemaVersion);
    }

    [Fact]
    public void ApplyEvent_EmptyRundown_LeavesNothingOnAir()
    {
        var cued = _show.ApplyEvent(new StageEvent { Name = "Vuoto" });

        Assert.Null(cued);
        Assert.Null(_show.LiveItem);
        Assert.Equal(StageEventFile.FallbackDuration, Tick().Remaining);
    }

    [Fact]
    public void NewEvent_ClearsRundownAndLiveItem()
    {
        _show.Event.AutoAdvance = true;
        _show.Go(_first);

        _show.NewEvent("Nuovo");

        Assert.Equal("Nuovo", _show.Event.Name);
        Assert.Empty(_show.Event.Rundown);
        Assert.False(_show.Event.AutoAdvance);
        Assert.Null(_show.LiveItem);
        Assert.False(_show.IsTimerActive);
    }

    // ---- GO and transport ---------------------------------------------------

    [Fact]
    public void Go_LoadsAndStartsTheItem()
    {
        _show.Go(_second);
        _clock.AdvanceSeconds(30);

        Assert.Same(_second, _show.LiveItem);
        Assert.Equal(TimerRunState.Running, _show.State);
        Assert.Equal(TimeSpan.FromSeconds(1170), Tick().Remaining);
        Assert.Equal(1, _changes);
    }

    // ---- GO confirmation -------------------------------------------------------

    [Fact]
    public void GoConfirmation_NotNeededWhenNothingIsRunningOrPaused()
    {
        // After ApplyEvent the first item is cued but stopped.
        Assert.Null(_show.GoConfirmationQuestion(_second));
        Assert.Null(_show.GoConfirmationQuestion(_first));
    }

    [Fact]
    public void GoConfirmation_OnAnotherItemWhileRunning_NamesBothItems()
    {
        _show.Go(_first);

        string? question = _show.GoConfirmationQuestion(_second);

        Assert.NotNull(question);
        Assert.Contains("in corso", question);
        Assert.Contains("\"Apertura\"", question);
        Assert.Contains("\"Keynote\"", question);
    }

    [Fact]
    public void GoConfirmation_OnTheSameItemWhilePaused_AsksToRestart()
    {
        _show.Go(_first);
        _show.Pause();

        string? question = _show.GoConfirmationQuestion(_first);

        Assert.NotNull(question);
        Assert.Contains("in pausa", question);
        Assert.Contains("Ripartire da capo", question);
    }

    [Fact]
    public void GoConfirmation_DoesNotChangeTheShow()
    {
        _show.Go(_first);
        _changes = 0;

        _show.GoConfirmationQuestion(_second);

        Assert.Same(_first, _show.LiveItem);
        Assert.Equal(TimerRunState.Running, _show.State);
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void Play_WithNothingOnAir_ActsLikeGoOnTheSelection()
    {
        _show.ApplyEvent(new StageEvent());
        _show.Event.Rundown.Add(_second);

        _show.StartOrResume(_second);

        Assert.Same(_second, _show.LiveItem);
        Assert.Equal(TimerRunState.Running, _show.State);
    }

    [Fact]
    public void Play_WithAnItemOnAir_StartsItIgnoringTheSelection()
    {
        _show.StartOrResume(_third);

        Assert.Same(_first, _show.LiveItem);
        Assert.Equal(TimerRunState.Running, _show.State);
    }

    [Fact]
    public void TogglePlayPause_AlternatesBetweenPlayAndPause()
    {
        _show.TogglePlayPause(null);
        Assert.Equal(TimerRunState.Running, _show.State);

        _clock.AdvanceSeconds(10);
        _show.TogglePlayPause(null);
        Assert.Equal(TimerRunState.Paused, _show.State);

        _clock.AdvanceSeconds(10);
        _show.TogglePlayPause(null);
        Assert.Equal(TimerRunState.Running, _show.State);
        Assert.Equal(TimeSpan.FromSeconds(290), Tick().Remaining);
    }

    [Fact]
    public void TogglePlayPause_WithNothingOnAir_ActsLikeGoOnTheSelection()
    {
        _show.ApplyEvent(new StageEvent());
        _show.Event.Rundown.Add(_third);

        _show.TogglePlayPause(_third);

        Assert.Same(_third, _show.LiveItem);
        Assert.Equal(TimerRunState.Running, _show.State);
    }

    [Fact]
    public void Reset_UsesTheCurrentDurationOfTheLiveItem()
    {
        _show.Go(_first);
        _clock.AdvanceSeconds(60);
        _first.Duration = TimeSpan.FromMinutes(8);

        _show.Reset();

        Assert.Equal(TimerRunState.Ready, _show.State);
        Assert.Equal(TimeSpan.FromMinutes(8), Tick().Remaining);
    }

    [Fact]
    public void TransportActions_RaiseChanged()
    {
        _show.StartOrResume(null);
        _show.Pause();
        _show.AdjustTime(TimeSpan.FromMinutes(1));
        _show.Reset();

        Assert.Equal(4, _changes);
    }

    // ---- Auto-advance -------------------------------------------------------

    [Fact]
    public void Completion_WithAutoAdvance_StartsTheItemAfterTheOneOnAir()
    {
        _show.Event.AutoAdvance = true;
        _show.Go(_first);

        _clock.Advance(TimeSpan.FromMinutes(5));
        var advancedTo = _show.CheckCountdownCompletion(Tick());

        Assert.Same(_second, advancedTo);
        Assert.Same(_second, _show.LiveItem);
        Assert.Equal(TimerRunState.Running, _show.State);
        Assert.Equal(TimeSpan.FromMinutes(20), Tick().Remaining);
    }

    [Fact]
    public void Completion_WithoutAutoAdvance_GoesIntoOvertime()
    {
        _show.Go(_first);
        _clock.Advance(TimeSpan.FromMinutes(6));

        Assert.Null(_show.CheckCountdownCompletion(Tick()));
        Assert.Same(_first, _show.LiveItem);
        Assert.True(Tick().IsOvertime);
    }

    [Fact]
    public void Completion_BeforeZero_DoesNothing()
    {
        _show.Event.AutoAdvance = true;
        _show.Go(_first);
        _clock.Advance(TimeSpan.FromMinutes(4));

        Assert.Null(_show.CheckCountdownCompletion(Tick()));
        Assert.Same(_first, _show.LiveItem);
    }

    [Fact]
    public void Completion_OnTheLastItem_StaysInOvertime()
    {
        _show.Event.AutoAdvance = true;
        _show.Go(_third);
        _clock.Advance(TimeSpan.FromMinutes(31));

        Assert.Null(_show.CheckCountdownCompletion(Tick()));
        Assert.Same(_third, _show.LiveItem);
    }

    [Fact]
    public void Completion_FiresOnlyOncePerItem()
    {
        _show.Go(_first);
        _clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Null(_show.CheckCountdownCompletion(Tick()));

        // Switching auto-advance on after zero does not jump to the next item.
        _show.Event.AutoAdvance = true;
        _clock.AdvanceSeconds(1);
        Assert.Null(_show.CheckCountdownCompletion(Tick()));
        Assert.Same(_first, _show.LiveItem);
    }

    [Fact]
    public void Completion_AfterTimeAddedInOvertime_AdvancesAtTheNextZero()
    {
        // Runs out with auto-advance off, the operator adds a minute and
        // switches auto-advance on: the next zero must move on.
        _show.Go(_first);
        _clock.Advance(TimeSpan.FromMinutes(5).Add(TimeSpan.FromSeconds(2)));
        Assert.Null(_show.CheckCountdownCompletion(Tick()));

        _show.AdjustTime(TimeSpan.FromMinutes(1));
        _show.Event.AutoAdvance = true;
        Assert.Null(_show.CheckCountdownCompletion(Tick()));

        _clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Same(_second, _show.CheckCountdownCompletion(Tick()));
        Assert.Same(_second, _show.LiveItem);
    }

    [Fact]
    public void Completion_ChecksEveryTickWhileRunning()
    {
        // Mirrors the UI: the check runs on every 100 ms refresh.
        _show.Event.AutoAdvance = true;
        _show.Go(_first);

        RundownItem? advancedTo = null;
        for (int tick = 0; tick < 3100 && advancedTo is null; tick++)
        {
            _clock.Advance(TimeSpan.FromMilliseconds(100));
            advancedTo = _show.CheckCountdownCompletion(Tick());
        }

        Assert.Same(_second, advancedTo);
        Assert.Equal(TimerRunState.Running, _show.State);
    }

    [Fact]
    public void Completion_WhilePaused_DoesNothing()
    {
        _show.Event.AutoAdvance = true;
        _show.Go(_first);
        _clock.Advance(TimeSpan.FromMinutes(5));
        _show.Pause();

        Assert.Null(_show.CheckCountdownCompletion(Tick()));
    }

    [Fact]
    public void Completion_AfterTheLiveItemMoved_FollowsTheNewOrder()
    {
        _show.Event.AutoAdvance = true;
        _show.Go(_first);
        Assert.True(_show.MoveItem(0, 1)); // second, first, third

        _clock.Advance(TimeSpan.FromMinutes(5));

        Assert.Same(_third, _show.CheckCountdownCompletion(Tick()));
    }

    [Fact]
    public void Restore_PastZero_DoesNotAutoAdvance()
    {
        _show.Event.AutoAdvance = true;

        _show.Restore(_first, TimeSpan.FromMinutes(5), TimeSpan.FromSeconds(-10), TimerRunState.Running);

        Assert.Null(_show.CheckCountdownCompletion(Tick()));
        Assert.Same(_first, _show.LiveItem);
    }

    // ---- Rundown edits never touch the timer on air ---------------------------

    [Fact]
    public void AddItem_WhileOnAir_DoesNotTouchTheTimer()
    {
        _show.Go(_first);
        _clock.AdvanceSeconds(10);
        var added = Item("Nuovo", 3);

        _show.AddItem(added);

        Assert.Same(_first, _show.LiveItem);
        Assert.Equal(TimerRunState.Running, _show.State);
        Assert.Equal(TimeSpan.FromSeconds(290), Tick().Remaining);
        Assert.Contains(added, _show.Event.Rundown);
    }

    [Fact]
    public void AddItem_WithNothingOnAir_CuesIt()
    {
        _show.ApplyEvent(new StageEvent());
        var added = Item("Nuovo", 3);

        _show.AddItem(added);

        Assert.Same(added, _show.LiveItem);
        Assert.Equal(TimerRunState.Ready, _show.State);
    }

    [Fact]
    public void MoveItem_ReordersWithoutTouchingTheTimer()
    {
        _show.Go(_second);
        _clock.AdvanceSeconds(10);
        _changes = 0;

        Assert.True(_show.MoveItem(1, -1));
        Assert.False(_show.MoveItem(0, -1));
        Assert.False(_show.MoveItem(2, 1));

        Assert.Equal(new[] { _second, _first, _third }, _show.Event.Rundown);
        Assert.Equal(TimerRunState.Running, _show.State);
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void RemoveItem_NotOnAir_KeepsTheTimerRunning()
    {
        _show.Go(_first);

        Assert.False(_show.RemoveItem(_second));

        Assert.Same(_first, _show.LiveItem);
        Assert.Equal(TimerRunState.Running, _show.State);
    }

    [Fact]
    public void RemoveItem_OnAir_StopsTheTimer()
    {
        _show.Go(_first);

        Assert.True(_show.RemoveItem(_first));

        Assert.Null(_show.LiveItem);
        Assert.False(_show.IsTimerActive);
    }

    [Fact]
    public void CueIfIdle_DoesNothingWhileSomethingIsOnAir()
    {
        _show.Go(_first);

        Assert.False(_show.CueIfIdle(_second));
        Assert.Same(_first, _show.LiveItem);
    }

    [Fact]
    public void ApplyEdit_NotOnAir_DoesNothing()
    {
        _show.Go(_first);
        _changes = 0;
        var previous = _second.Duration;
        _second.Duration = TimeSpan.FromMinutes(1);

        Assert.Equal(LiveEditResult.NotLive, _show.ApplyEdit(_second, previous));
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void ApplyEdit_OnAirRunning_KeepsCountingAndDefersTheNewDuration()
    {
        _show.Go(_first);
        _clock.AdvanceSeconds(60);
        var previous = _first.Duration;
        _first.Duration = TimeSpan.FromMinutes(15);

        Assert.Equal(LiveEditResult.DurationDeferred, _show.ApplyEdit(_first, previous));
        Assert.Equal(TimerRunState.Running, _show.State);
        Assert.Equal(TimeSpan.FromMinutes(4), Tick().Remaining);

        _show.Reset();
        Assert.Equal(TimeSpan.FromMinutes(15), Tick().Remaining);
    }

    [Fact]
    public void ApplyEdit_OnAirStopped_AppliesTheNewDurationNow()
    {
        var previous = _first.Duration;
        _first.Duration = TimeSpan.FromMinutes(12);

        Assert.Equal(LiveEditResult.DurationApplied, _show.ApplyEdit(_first, previous));
        Assert.Equal(TimeSpan.FromMinutes(12), Tick().Remaining);
    }

    [Fact]
    public void ApplyEdit_OnAirTextOnly_RaisesChangedWithoutTouchingTheTimer()
    {
        _show.Go(_first);
        _clock.AdvanceSeconds(60);
        _changes = 0;
        _first.Title = "Apertura lavori";

        Assert.Equal(LiveEditResult.TextOnly, _show.ApplyEdit(_first, _first.Duration));
        Assert.Equal(1, _changes);
        Assert.Equal(TimeSpan.FromMinutes(4), Tick().Remaining);
    }

    // ---- Crash recovery -----------------------------------------------------

    [Fact]
    public void CaptureLiveState_DescribesWhatIsOnAir()
    {
        _show.Go(_second);
        _clock.Advance(TimeSpan.FromMinutes(5));
        _show.Pause();
        var now = new DateTime(2026, 12, 16, 20, 0, 0, DateTimeKind.Utc);

        var state = _show.CaptureLiveState(now);

        Assert.Equal(_second.Id, state.ItemId);
        Assert.Equal(TimerRunState.Paused, state.State);
        Assert.Equal(TimeSpan.FromMinutes(15), state.Remaining);
        Assert.Equal(TimeSpan.FromMinutes(20), state.Duration);
        Assert.Equal(now, state.SavedAtUtc);
    }

    [Fact]
    public void CaptureThenRestore_BringsBackItemAndRemainingTime()
    {
        _show.Go(_second);
        _clock.Advance(TimeSpan.FromMinutes(5));
        var saved = _show.CaptureLiveState(DateTime.UtcNow);

        var restored = new ShowController(_clock);
        restored.ApplyEvent(new StageEvent { Rundown = { _first, _second, _third } });
        restored.Restore(_second, saved.Duration, saved.Remaining, TimerRunState.Paused);

        Assert.Same(_second, restored.LiveItem);
        Assert.Equal(TimerRunState.Paused, restored.State);
        Assert.Equal(TimeSpan.FromMinutes(15), restored.GetSnapshot().Remaining);

        restored.Reset();
        Assert.Equal(TimeSpan.FromMinutes(20), restored.GetSnapshot().Remaining);
    }
}
