using System.Drawing;

namespace Quinta.Core;

/// <summary>
/// Geometry of a row of the rundown list: where the GO button, the texts and
/// the duration go. Shared by drawing and click hit-testing, so the two can
/// never disagree. Sizes are in 96 dpi pixels; <c>scale</c> is the display
/// scaling (1.5 at 150%).
/// </summary>
public static class RundownRowLayout
{
    public const int GoButtonWidth = 52;
    public const int GoButtonHeight = 34;
    private const int GoButtonLeftMargin = 12;
    private const int GapAfterGoButton = 12;
    private const int RightColumnWidth = 88;
    private const int RightMargin = 14;
    private const int GapBeforeRightColumn = 10;
    private const int FirstLineHeight = 22;
    private const int SecondLineHeight = 20;

    private static int Px(int value, float scale) => (int)Math.Round(value * scale);

    /// <summary>The row's visible card inside the list item bounds.</summary>
    public static Rectangle RowBounds(Rectangle itemBounds, float scale = 1f) =>
        new(itemBounds.X + Px(2, scale), itemBounds.Y + Px(3, scale),
            itemBounds.Width - Px(6, scale), itemBounds.Height - Px(6, scale));

    /// <summary>The GO button, at the left of the title, vertically centred.</summary>
    public static Rectangle GoButtonBounds(Rectangle itemBounds, float scale = 1f)
    {
        var row = RowBounds(itemBounds, scale);
        int height = Px(GoButtonHeight, scale);
        return new Rectangle(
            row.X + Px(GoButtonLeftMargin, scale),
            row.Y + (row.Height - height) / 2,
            Px(GoButtonWidth, scale),
            height);
    }

    /// <summary>X where title and speaker start, right of the GO button.</summary>
    public static int TextLeft(Rectangle itemBounds, float scale = 1f) =>
        GoButtonBounds(itemBounds, scale).Right + Px(GapAfterGoButton, scale);

    /// <summary>Width available to title and speaker, before the duration column.</summary>
    public static int TextWidth(Rectangle itemBounds, float scale = 1f) =>
        Math.Max(Px(20, scale),
            RightColumnLeft(itemBounds, scale) - Px(GapBeforeRightColumn, scale) - TextLeft(itemBounds, scale));

    /// <summary>Title and speaker lines; the title alone is vertically centred.</summary>
    public static (Rectangle First, Rectangle Second) TextLines(Rectangle itemBounds, bool twoLines, float scale = 1f) =>
        Lines(itemBounds, TextLeft(itemBounds, scale), TextWidth(itemBounds, scale), twoLines, scale);

    /// <summary>Duration and on-air lines; the duration alone is vertically centred.</summary>
    public static (Rectangle First, Rectangle Second) RightColumnLines(Rectangle itemBounds, bool twoLines, float scale = 1f) =>
        Lines(itemBounds, RightColumnLeft(itemBounds, scale), Px(RightColumnWidth, scale), twoLines, scale);

    /// <summary>True when <paramref name="point"/> falls on the GO button of the row.</summary>
    public static bool HitsGoButton(Rectangle itemBounds, Point point, float scale = 1f) =>
        GoButtonBounds(itemBounds, scale).Contains(point);

    private static int RightColumnLeft(Rectangle itemBounds, float scale) =>
        RowBounds(itemBounds, scale).Right - Px(RightMargin, scale) - Px(RightColumnWidth, scale);

    private static (Rectangle First, Rectangle Second) Lines(
        Rectangle itemBounds, int left, int width, bool twoLines, float scale)
    {
        var row = RowBounds(itemBounds, scale);
        int first = Px(FirstLineHeight, scale);
        int second = twoLines ? Px(SecondLineHeight, scale) : 0;
        int top = row.Y + (row.Height - first - second) / 2;
        return (new Rectangle(left, top, width, first), new Rectangle(left, top + first, width, second));
    }
}
