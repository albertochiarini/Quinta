using System.Text.Json;

namespace Quinta.Core;

/// <summary>
/// Reads, validates and writes event JSON files.
/// </summary>
public static class StageEventFile
{
    public static readonly TimeSpan FallbackDuration = TimeSpan.FromMinutes(10);

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public static string Serialize(StageEvent stageEvent) =>
        JsonSerializer.Serialize(stageEvent, WriteOptions);

    /// <summary>
    /// Deserializes and normalizes an event. Throws on unreadable JSON.
    /// Problems that can be repaired are fixed and reported in <paramref name="warnings"/>.
    /// </summary>
    public static StageEvent Parse(string json, out List<string> warnings)
    {
        var stageEvent = JsonSerializer.Deserialize<StageEvent>(json)
            ?? throw new InvalidDataException("Il file non contiene un evento valido.");

        warnings = Normalize(stageEvent);
        return stageEvent;
    }

    public static StageEvent Load(string path, out List<string> warnings) =>
        Parse(File.ReadAllText(path), out warnings);

    /// <summary>Writes through a temporary file so a crash never leaves a half-written file.</summary>
    public static void WriteAtomic(string path, string contents)
    {
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        string temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, contents);
        File.Move(temporaryPath, path, overwrite: true);
    }

    public static List<string> Normalize(StageEvent stageEvent)
    {
        var warnings = new List<string>();

        if (stageEvent.SchemaVersion <= 0)
            stageEvent.SchemaVersion = StageEvent.CurrentSchemaVersion;
        else if (stageEvent.SchemaVersion > StageEvent.CurrentSchemaVersion)
            warnings.Add($"Il file è stato creato con una versione più recente di Quinta (schema {stageEvent.SchemaVersion}): alcuni dati potrebbero essere ignorati.");

        if (string.IsNullOrWhiteSpace(stageEvent.Name))
            stageEvent.Name = "Evento senza nome";

        stageEvent.Rundown ??= new List<RundownItem>();

        int removed = stageEvent.Rundown.RemoveAll(item => item is null);
        if (removed > 0)
            warnings.Add($"Voci vuote rimosse dalla scaletta: {removed}.");

        var seenIds = new HashSet<Guid>();
        int position = 0;
        foreach (var item in stageEvent.Rundown)
        {
            position++;

            if (string.IsNullOrWhiteSpace(item.Title))
                item.Title = "Intervento senza titolo";

            item.Speaker ??= string.Empty;

            if (item.Duration <= TimeSpan.Zero)
            {
                warnings.Add($"Intervento {position} \"{item.Title}\": durata non valida, impostata a {FallbackDuration.TotalMinutes:0} minuti.");
                item.Duration = FallbackDuration;
            }

            if (item.Id == Guid.Empty || !seenIds.Add(item.Id))
            {
                item.Id = Guid.NewGuid();
                seenIds.Add(item.Id);
            }
        }

        return warnings;
    }
}
