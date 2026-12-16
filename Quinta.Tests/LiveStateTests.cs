namespace Quinta.Tests;

public class LiveStateTests
{
    private static readonly DateTime SavedAt = new(2026, 12, 16, 19, 0, 0, DateTimeKind.Utc);

    private static LiveState Create(TimerRunState state) => new()
    {
        ItemId = Guid.NewGuid(),
        State = state,
        Remaining = TimeSpan.FromMinutes(4),
        Duration = TimeSpan.FromMinutes(10),
        SavedAtUtc = SavedAt
    };

    [Fact]
    public void RemainingAt_Running_SubtractsTheTimeSinceSaving()
    {
        var state = Create(TimerRunState.Running);

        Assert.Equal(TimeSpan.FromMinutes(1), state.RemainingAt(SavedAt.AddMinutes(3)));
        Assert.Equal(TimeSpan.FromMinutes(-2), state.RemainingAt(SavedAt.AddMinutes(6)));
    }

    [Theory]
    [InlineData(TimerRunState.Paused)]
    [InlineData(TimerRunState.Ready)]
    public void RemainingAt_NotRunning_IsUnchanged(TimerRunState runState)
    {
        Assert.Equal(TimeSpan.FromMinutes(4), Create(runState).RemainingAt(SavedAt.AddHours(1)));
    }

    [Fact]
    public void RemainingAt_ClockMovedBackwards_IsUnchanged()
    {
        Assert.Equal(TimeSpan.FromMinutes(4), Create(TimerRunState.Running).RemainingAt(SavedAt.AddMinutes(-5)));
    }

    [Fact]
    public void SerializeAndLoad_RoundTrips()
    {
        var original = Create(TimerRunState.Running);
        string path = Path.Combine(Path.GetTempPath(), "QuintaTests-" + Guid.NewGuid() + ".json");
        try
        {
            string json = original.Serialize();
            Assert.Contains("\"Running\"", json);
            File.WriteAllText(path, json);

            var loaded = LiveState.TryLoad(path);

            Assert.NotNull(loaded);
            Assert.Equal(original.ItemId, loaded!.ItemId);
            Assert.Equal(original.State, loaded.State);
            Assert.Equal(original.Remaining, loaded.Remaining);
            Assert.Equal(original.Duration, loaded.Duration);
            Assert.Equal(original.SavedAtUtc, loaded.SavedAtUtc);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void TryLoad_MissingOrCorruptFile_ReturnsNull()
    {
        string path = Path.Combine(Path.GetTempPath(), "QuintaTests-" + Guid.NewGuid() + ".json");
        Assert.Null(LiveState.TryLoad(path));

        try
        {
            File.WriteAllText(path, "{ broken");
            Assert.Null(LiveState.TryLoad(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
