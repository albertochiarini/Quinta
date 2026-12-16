using System.Drawing.Drawing2D;

namespace Quinta;

/// <summary>
/// Shared colors, fonts and drawing helpers of the control panel.
/// </summary>
internal static class Theme
{
    // Dark controller palette: charcoal surfaces, restrained borders,
    // blue selection and clear green/red transport states.
    internal static readonly Color BackgroundColor = Color.FromArgb(29, 29, 31);
    internal static readonly Color SurfaceColor = Color.FromArgb(39, 39, 42);
    internal static readonly Color ElevatedSurfaceColor = Color.FromArgb(49, 49, 53);
    internal static readonly Color ButtonColor = Color.FromArgb(61, 61, 66);
    internal static readonly Color AccentColor = Color.FromArgb(37, 92, 220);
    internal static readonly Color SuccessColor = Color.FromArgb(35, 166, 93);
    internal static readonly Color DangerColor = Color.FromArgb(190, 52, 52);
    internal static readonly Color BorderColor = Color.FromArgb(68, 68, 73);
    internal static readonly Color MutedTextColor = Color.FromArgb(166, 166, 172);
    internal static readonly Color SaveErrorColor = Color.FromArgb(235, 72, 72);

    // Preferred UI font where installed. The fallback keeps the app fully
    // offline and avoids requiring a bundled font or external dependency.
    internal static readonly string UiFontFamilyName = ResolveFontFamily("Inter", "Aptos", "Arial");
    internal static readonly string TimerFontFamilyName = ResolveFontFamily("IBM Plex Mono", "Consolas", "Courier New");

    private static string ResolveFontFamily(params string[] candidates)
    {
        var installed = FontFamily.Families;
        foreach (string candidate in candidates)
        {
            foreach (FontFamily family in installed)
            {
                if (string.Equals(family.Name, candidate, StringComparison.OrdinalIgnoreCase))
                    return candidate;
            }
        }

        return installed.Length > 0 ? installed[0].Name : "Arial";
    }

    internal static Font UiFont(float size, FontStyle style = FontStyle.Regular) =>
        new(UiFontFamilyName, size, style, GraphicsUnit.Point);

    internal static Font TimerFont(float size, FontStyle style = FontStyle.Regular) =>
        new(TimerFontFamilyName, size, style, GraphicsUnit.Point);

    internal static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return path;

        int diameter = Math.Max(2, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)));
        var arc = new Rectangle(bounds.X, bounds.Y, diameter, diameter);

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.X;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}
