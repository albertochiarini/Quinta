using System.Drawing.Drawing2D;

namespace Quinta;

/// <summary>
/// Shared colors, fonts, controls and drawing helpers of the control panel and its dialogs.
/// </summary>
internal static class Theme
{
    // Dark controller palette: charcoal surfaces, restrained borders,
    // blue selection and clear green/red transport states.
    internal static readonly Color BackgroundColor = Color.FromArgb(29, 29, 31);
    // Darker than the control panel: on a projector or a stage monitor the
    // background must not light up the room.
    internal static readonly Color StageBackgroundColor = Color.FromArgb(12, 12, 15);
    internal static readonly Color SurfaceColor = Color.FromArgb(39, 39, 42);
    internal static readonly Color ElevatedSurfaceColor = Color.FromArgb(49, 49, 53);
    internal static readonly Color ButtonColor = Color.FromArgb(61, 61, 66);
    internal static readonly Color AccentColor = Color.FromArgb(37, 92, 220);
    internal static readonly Color SuccessColor = Color.FromArgb(35, 166, 93);
    internal static readonly Color DangerColor = Color.FromArgb(190, 52, 52);
    internal static readonly Color BorderColor = Color.FromArgb(68, 68, 73);
    internal static readonly Color MutedTextColor = Color.FromArgb(166, 166, 172);
    internal static readonly Color DisabledTextColor = Color.FromArgb(120, 120, 126);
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

    /// <summary>
    /// Makes the form follow the display scaling. Every size in the code is in
    /// 96 dpi pixels: without this, at 125% or 150% texts grow but the controls
    /// around them do not. Call it after adding the controls and before
    /// ResumeLayout, with the layout suspended.
    /// </summary>
    internal static void ScaleWithDisplay(Form form)
    {
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.AutoScaleDimensions = new SizeF(96f, 96f);
    }

    /// <summary>With a high display scaling the scaled sizes may exceed the screen.</summary>
    internal static void LimitToScreen(Form form)
    {
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea.Size;
        form.MinimumSize = new Size(
            Math.Min(form.MinimumSize.Width, screen.Width), Math.Min(form.MinimumSize.Height, screen.Height));
        form.Size = new Size(Math.Min(form.Width, screen.Width), Math.Min(form.Height, screen.Height));
    }

    internal static RoundedButton CreateButton(string text, int width, int height, Color? backColor = null) => new()
    {
        Text = text,
        Width = width,
        Height = height,
        Margin = new Padding(3),
        Padding = new Padding(3, 0, 3, 0),
        Font = UiFont(9f, FontStyle.Bold),
        BackColor = backColor ?? ButtonColor,
        ForeColor = Color.White,
        Cursor = Cursors.Hand,
        CornerRadius = 7,
        BorderColor = BorderColor
    };

    /// <summary>The small "QUINTA" shown above the title of a window.</summary>
    internal static Label CreateBrandLabel() => new()
    {
        Text = "QUINTA",
        Dock = DockStyle.Fill,
        Margin = new Padding(0),
        TextAlign = ContentAlignment.MiddleLeft,
        Font = UiFont(9.5f, FontStyle.Bold),
        ForeColor = AccentColor
    };

    /// <summary>Surface with a thin rounded border, used to group controls.</summary>
    internal static Panel CreateCardPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = SurfaceColor,
            Padding = new Padding(1)
        };
        panel.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new Rectangle(0, 0, Math.Max(1, panel.Width - 1), Math.Max(1, panel.Height - 1));
            using var path = CreateRoundedPath(bounds, panel.LogicalToDeviceUnits(7));
            using var pen = new Pen(BorderColor);
            e.Graphics.DrawPath(pen, path);
        };
        // The border must be redrawn in full, or resizing leaves pieces of it behind.
        panel.Resize += (_, _) => panel.Invalidate();
        return panel;
    }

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
