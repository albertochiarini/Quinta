using System.Drawing;

namespace Quinta.Core;

/// <summary>
/// Geometry of a row of the rundown list: where the GO button, the texts and
/// the duration go. Shared by drawing and click hit-testing, so the two can
/// never disagree.
/// </summary>
public static class RundownRowLayout
{
    public const int GoButtonWidth = 52;
    public const int GoButtonHeight = 34;
    private const int GoButtonLeftMargin = 12;
    private const int GapAfterGoButton = 12;
    private const int RightColumnWidth = 112;

    /// <summary>The row's visible card inside the list item bounds.</summary>
    public static Rectangle RowBounds(Rectangle itemBounds) =>
        new(itemBounds.X + 2, itemBounds.Y + 3, itemBounds.Width - 6, itemBounds.Height - 6);

    /// <summary>The GO button, at the left of the title, vertically centred.</summary>
    public static Rectangle GoButtonBounds(Rectangle itemBounds)
    {
        var row = RowBounds(itemBounds);
        return new Rectangle(
            row.X + GoButtonLeftMargin,
            row.Y + (row.Height - GoButtonHeight) / 2,
            GoButtonWidth,
            GoButtonHeight);
    }

    /// <summary>X where title and speaker start, right of the GO button.</summary>
    public static int TextLeft(Rectangle itemBounds) =>
        GoButtonBounds(itemBounds).Right + GapAfterGoButton;

    /// <summary>Width available to title and speaker, before the duration column.</summary>
    public static int TextWidth(Rectangle itemBounds) =>
        Math.Max(20, RowBounds(itemBounds).Right - RightColumnWidth - 8 - TextLeft(itemBounds));

    /// <summary>True when <paramref name="point"/> falls on the GO button of the row.</summary>
    public static bool HitsGoButton(Rectangle itemBounds, Point point) =>
        GoButtonBounds(itemBounds).Contains(point);
}
