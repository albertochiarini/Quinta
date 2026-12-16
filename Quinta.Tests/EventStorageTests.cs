namespace Quinta.Tests;

public sealed class EventStorageTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "QuintaTests-" + Guid.NewGuid());
    private readonly EventStorage _storage;

    public EventStorageTests()
    {
        _storage = new EventStorage(_directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Paths_UseTheExistingFileNames()
    {
        Assert.Equal(Path.Combine(_directory, "autosave.json"), _storage.AutosavePath);
        Assert.Equal(Path.Combine(_directory, "live-state.json"), _storage.LiveStatePath);
    }

    [Fact]
    public void NoFiles_NothingToRestore()
    {
        Assert.False(_storage.AutosaveExists);
        Assert.False(_storage.AutosaveHasContent());
        Assert.Null(_storage.LoadLiveState());
    }

    [Fact]
    public void SaveAutosave_CreatesTheFolderAndCanBeReadBack()
    {
        var stageEvent = new StageEvent { Name = "Prova", Rundown = { new RundownItem { Title = "A" } } };

        _storage.SaveAutosave(stageEvent);

        Assert.True(_storage.AutosaveExists);
        Assert.True(_storage.AutosaveHasContent());
        Assert.Equal("Prova", StageEventFile.Load(_storage.AutosavePath, out _).Name);
    }

    [Fact]
    public void AutosaveWithEmptyRundown_HasNoContent()
    {
        _storage.SaveAutosave(new StageEvent());

        Assert.True(_storage.AutosaveExists);
        Assert.False(_storage.AutosaveHasContent());
    }

    [Fact]
    public void UnreadableAutosave_CountsAsContentOnlyIfNotEmpty()
    {
        Directory.CreateDirectory(_directory);

        File.WriteAllText(_storage.AutosavePath, "{ broken");
        Assert.True(_storage.AutosaveHasContent());

        File.WriteAllText(_storage.AutosavePath, "");
        Assert.False(_storage.AutosaveHasContent());
    }

    [Fact]
    public void LiveState_RoundTrips()
    {
        var id = Guid.NewGuid();
        _storage.SaveLiveState(new LiveState
        {
            ItemId = id,
            State = TimerRunState.Paused,
            Remaining = TimeSpan.FromSeconds(42),
            Duration = TimeSpan.FromMinutes(5),
            SavedAtUtc = DateTime.UtcNow
        });

        var loaded = _storage.LoadLiveState();

        Assert.NotNull(loaded);
        Assert.Equal(id, loaded!.ItemId);
        Assert.Equal(TimerRunState.Paused, loaded.State);
        Assert.Equal(TimeSpan.FromSeconds(42), loaded.Remaining);
    }

    [Fact]
    public void MigrateFrom_CopiesMissingFilesAndKeepsTheOldFolder()
    {
        string legacy = _directory + "-legacy";
        try
        {
            Directory.CreateDirectory(legacy);
            File.WriteAllText(Path.Combine(legacy, "autosave.json"), "old-autosave");
            File.WriteAllText(Path.Combine(legacy, "live-state.json"), "old-live");

            Assert.Equal(2, EventStorage.MigrateFrom(legacy, _directory));
            Assert.Equal("old-autosave", File.ReadAllText(_storage.AutosavePath));
            Assert.Equal("old-live", File.ReadAllText(_storage.LiveStatePath));
            Assert.True(File.Exists(Path.Combine(legacy, "autosave.json")));
        }
        finally
        {
            Directory.Delete(legacy, recursive: true);
        }
    }

    [Fact]
    public void MigrateFrom_NeverOverwritesNewData()
    {
        string legacy = _directory + "-legacy";
        try
        {
            Directory.CreateDirectory(legacy);
            Directory.CreateDirectory(_directory);
            File.WriteAllText(Path.Combine(legacy, "autosave.json"), "old");
            File.WriteAllText(_storage.AutosavePath, "new");

            Assert.Equal(0, EventStorage.MigrateFrom(legacy, _directory));
            Assert.Equal("new", File.ReadAllText(_storage.AutosavePath));
        }
        finally
        {
            Directory.Delete(legacy, recursive: true);
        }
    }

    [Fact]
    public void MigrateFrom_NoLegacyFolder_DoesNothing()
    {
        Assert.Equal(0, EventStorage.MigrateFrom(_directory + "-missing", _directory));
        Assert.False(Directory.Exists(_directory));
    }
}
