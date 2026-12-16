namespace Quinta.Core;

/// <summary>
/// Single place for the files the app keeps on its own: the autosave of the
/// event and the live state used for crash recovery. Event files chosen by
/// the user (SAVE JSON / OPEN JSON) go through <see cref="StageEventFile"/>.
/// </summary>
public sealed class EventStorage
{
    public const string AutosaveFileName = "autosave.json";
    public const string LiveStateFileName = "live-state.json";

    /// <summary>%LOCALAPPDATA%\Quinta</summary>
    public static string DefaultDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Quinta");

    /// <summary>%LOCALAPPDATA%\StageTimer: data folder of the app before it was renamed Quinta.</summary>
    public static string LegacyDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StageTimer");

    /// <summary>
    /// Copies the autosave and the live state from the folder used before the
    /// rename, once: only files missing in the new folder are copied, so data
    /// already saved by Quinta is never overwritten. The old folder is left
    /// untouched. Returns the number of files copied.
    /// </summary>
    public static int MigrateFrom(string legacyDirectory, string newDirectory)
    {
        if (!System.IO.Directory.Exists(legacyDirectory))
            return 0;

        int copied = 0;
        foreach (string name in new[] { AutosaveFileName, LiveStateFileName })
        {
            string source = Path.Combine(legacyDirectory, name);
            string target = Path.Combine(newDirectory, name);
            if (!File.Exists(source) || File.Exists(target))
                continue;

            System.IO.Directory.CreateDirectory(newDirectory);
            File.Copy(source, target);
            copied++;
        }
        return copied;
    }

    public EventStorage(string directory)
    {
        Directory = directory;
    }

    public string Directory { get; }

    public string AutosavePath => Path.Combine(Directory, AutosaveFileName);

    public string LiveStatePath => Path.Combine(Directory, LiveStateFileName);

    public bool AutosaveExists => File.Exists(AutosavePath);

    /// <summary>
    /// True when the autosave holds a rundown worth protecting. An unreadable
    /// but non-empty file counts too, so it is never overwritten silently.
    /// </summary>
    public bool AutosaveHasContent()
    {
        if (!AutosaveExists)
            return false;

        try
        {
            return StageEventFile.Load(AutosavePath, out _).Rundown.Count > 0;
        }
        catch
        {
            return new FileInfo(AutosavePath).Length > 0;
        }
    }

    /// <summary>Writes the autosave atomically. Throws on I/O errors.</summary>
    public void SaveAutosave(StageEvent stageEvent) =>
        StageEventFile.WriteAtomic(AutosavePath, StageEventFile.Serialize(stageEvent));

    /// <summary>Returns null when the file is missing or unreadable.</summary>
    public LiveState? LoadLiveState() => LiveState.TryLoad(LiveStatePath);

    /// <summary>Writes the live state atomically. Throws on I/O errors.</summary>
    public void SaveLiveState(LiveState liveState) =>
        StageEventFile.WriteAtomic(LiveStatePath, liveState.Serialize());
}
