using System.Text.Json;

namespace Quinta.Tests;

public class StageEventFileTests
{
    private const string IdA = "11111111-1111-1111-1111-111111111111";
    private const string IdB = "22222222-2222-2222-2222-222222222222";

    [Fact]
    public void Parse_FileWithoutSchemaVersion_IsReadAsVersion1()
    {
        // Shape of the files saved before SchemaVersion existed.
        string json = $$"""
            {
              "Name": "Convegno",
              "AutoAdvance": true,
              "Rundown": [
                { "Id": "{{IdA}}", "Title": "Apertura", "Speaker": "Rossi", "Duration": "00:05:00" },
                { "Id": "{{IdB}}", "Title": "Keynote", "Speaker": "", "Duration": "00:20:00" }
              ]
            }
            """;

        var stageEvent = StageEventFile.Parse(json, out var warnings);

        Assert.Empty(warnings);
        Assert.Equal(1, stageEvent.SchemaVersion);
        Assert.Equal("Convegno", stageEvent.Name);
        Assert.True(stageEvent.AutoAdvance);
        Assert.Collection(stageEvent.Rundown,
            first =>
            {
                Assert.Equal(Guid.Parse(IdA), first.Id);
                Assert.Equal("Apertura", first.Title);
                Assert.Equal("Rossi", first.Speaker);
                Assert.Equal(TimeSpan.FromMinutes(5), first.Duration);
            },
            second =>
            {
                Assert.Equal(Guid.Parse(IdB), second.Id);
                Assert.Equal(TimeSpan.FromMinutes(20), second.Duration);
            });
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-00:05:00")]
    public void Parse_InvalidDuration_FallsBackToTenMinutesWithWarning(string duration)
    {
        string json = $$"""{ "Name": "E", "Rundown": [ { "Title": "Zero", "Duration": "{{duration}}" } ] }""";

        var stageEvent = StageEventFile.Parse(json, out var warnings);

        Assert.Equal(StageEventFile.FallbackDuration, stageEvent.Rundown[0].Duration);
        Assert.Equal(TimeSpan.FromMinutes(10), StageEventFile.FallbackDuration);
        Assert.Single(warnings);
        Assert.Contains("Zero", warnings[0]);
    }

    [Fact]
    public void Parse_DuplicateOrEmptyIds_AreRegenerated()
    {
        string json = $$"""
            { "Name": "E", "Rundown": [
                { "Id": "{{IdA}}", "Title": "A", "Duration": "00:01:00" },
                { "Id": "{{IdA}}", "Title": "B", "Duration": "00:01:00" },
                { "Id": "00000000-0000-0000-0000-000000000000", "Title": "C", "Duration": "00:01:00" }
            ] }
            """;

        var rundown = StageEventFile.Parse(json, out var warnings).Rundown;

        Assert.Empty(warnings);
        Assert.Equal(Guid.Parse(IdA), rundown[0].Id);
        Assert.NotEqual(Guid.Parse(IdA), rundown[1].Id);
        Assert.NotEqual(Guid.Empty, rundown[2].Id);
        Assert.Equal(3, rundown.Select(item => item.Id).Distinct().Count());
    }

    [Fact]
    public void Parse_MissingTextFields_GetDefaults()
    {
        string json = """{ "Name": "  ", "Rundown": [ { "Title": "", "Speaker": null, "Duration": "00:01:00" } ] }""";

        var stageEvent = StageEventFile.Parse(json, out _);

        Assert.Equal("Evento senza nome", stageEvent.Name);
        Assert.Equal("Intervento senza titolo", stageEvent.Rundown[0].Title);
        Assert.Equal(string.Empty, stageEvent.Rundown[0].Speaker);
    }

    [Fact]
    public void Parse_NullRundownOrNullItems_AreCleanedUp()
    {
        Assert.Empty(StageEventFile.Parse("""{ "Name": "E", "Rundown": null }""", out _).Rundown);

        var stageEvent = StageEventFile.Parse(
            """{ "Name": "E", "Rundown": [ null, { "Title": "A", "Duration": "00:01:00" } ] }""",
            out var warnings);

        Assert.Single(stageEvent.Rundown);
        Assert.Single(warnings);
    }

    [Fact]
    public void Parse_SchemaVersionZero_BecomesCurrent()
    {
        var stageEvent = StageEventFile.Parse("""{ "SchemaVersion": 0, "Name": "E" }""", out var warnings);

        Assert.Equal(StageEvent.CurrentSchemaVersion, stageEvent.SchemaVersion);
        Assert.Empty(warnings);
    }

    [Fact]
    public void Parse_NewerSchemaVersion_LoadsWithWarning()
    {
        var stageEvent = StageEventFile.Parse("""{ "SchemaVersion": 99, "Name": "E" }""", out var warnings);

        Assert.Equal("E", stageEvent.Name);
        Assert.Single(warnings);
    }

    [Fact]
    public void Parse_UnreadableJson_Throws()
    {
        Assert.ThrowsAny<JsonException>(() => StageEventFile.Parse("{ not json", out _));
        Assert.Throws<InvalidDataException>(() => StageEventFile.Parse("null", out _));
    }

    [Fact]
    public void Serialize_KeepsTheFileFormatAndRoundTrips()
    {
        var original = new StageEvent
        {
            Name = "Serata",
            AutoAdvance = true,
            Rundown =
            {
                new RundownItem { Id = Guid.Parse(IdA), Title = "Saluti", Speaker = "Bianchi", Duration = TimeSpan.FromMinutes(7) }
            }
        };

        string json = StageEventFile.Serialize(original);

        // Property names and the TimeSpan format must stay readable by older versions.
        Assert.Contains("\"SchemaVersion\": 1", json);
        Assert.Contains("\"Name\": \"Serata\"", json);
        Assert.Contains("\"AutoAdvance\": true", json);
        Assert.Contains("\"Duration\": \"00:07:00\"", json);

        var copy = StageEventFile.Parse(json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(original.Name, copy.Name);
        Assert.Equal(original.Rundown[0].Id, copy.Rundown[0].Id);
        Assert.Equal(original.Rundown[0].Speaker, copy.Rundown[0].Speaker);
        Assert.Equal(original.Rundown[0].Duration, copy.Rundown[0].Duration);
    }

    [Fact]
    public void WriteAtomic_CreatesFolderOverwritesAndLeavesNoTempFile()
    {
        string directory = Path.Combine(Path.GetTempPath(), "QuintaTests-" + Guid.NewGuid());
        string path = Path.Combine(directory, "sub", "event.json");
        try
        {
            StageEventFile.WriteAtomic(path, "first");
            StageEventFile.WriteAtomic(path, "second");

            Assert.Equal("second", File.ReadAllText(path));
            Assert.False(File.Exists(path + ".tmp"));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
}
