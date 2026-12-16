namespace Quinta.Core;

public sealed class StageEvent
{
    public const int CurrentSchemaVersion = 1;

    // Files saved before this field existed are read as version 1.
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public string Name { get; set; } = "Nuovo evento";
    // False by default: timer proceeds into overtime.
    public bool AutoAdvance { get; set; }
    public List<RundownItem> Rundown { get; set; } = new();
}
