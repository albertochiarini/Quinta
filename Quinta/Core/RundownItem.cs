namespace Quinta.Core;

public sealed class RundownItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "Nuovo intervento";
    public string Speaker { get; set; } = "";
    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(10);

    public override string ToString()
    {
        var speaker = string.IsNullOrWhiteSpace(Speaker) ? "" : $" — {Speaker}";
        return $"{Title}{speaker} ({Duration:hh\\:mm\\:ss})";
    }
}
