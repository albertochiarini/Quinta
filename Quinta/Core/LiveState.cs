using System.Text.Json;
using System.Text.Json.Serialization;

namespace Quinta.Core;

/// <summary>
/// Snapshot of what is on air, persisted next to the autosave so the live
/// timer can be recovered after a crash. Written on state changes only
/// (GO, play, pause, reset, adjustments, auto-advance), never on every tick.
/// </summary>
public sealed class LiveState
{
    public int SchemaVersion { get; set; } = 1;

    /// <summary>Id of the rundown item on air, or null when nothing is loaded.</summary>
    public Guid? ItemId { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TimerRunState State { get; set; } = TimerRunState.Ready;

    /// <summary>Remaining time at <see cref="SavedAtUtc"/>.</summary>
    public TimeSpan Remaining { get; set; }

    /// <summary>Duration configured in the engine (used by reset and progress).</summary>
    public TimeSpan Duration { get; set; }

    public DateTime SavedAtUtc { get; set; }

    /// <summary>
    /// Remaining time at <paramref name="nowUtc"/>: a running countdown keeps
    /// counting while the app was closed, a paused or ready one does not.
    /// </summary>
    public TimeSpan RemainingAt(DateTime nowUtc)
    {
        if (State != TimerRunState.Running)
            return Remaining;

        var elapsed = nowUtc - SavedAtUtc;
        return elapsed > TimeSpan.Zero ? Remaining - elapsed : Remaining;
    }

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public string Serialize() => JsonSerializer.Serialize(this, WriteOptions);

    /// <summary>Returns null when the file is missing or unreadable.</summary>
    public static LiveState? TryLoad(string path)
    {
        try
        {
            if (!File.Exists(path))
                return null;

            return JsonSerializer.Deserialize<LiveState>(File.ReadAllText(path));
        }
        catch
        {
            return null;
        }
    }
}
