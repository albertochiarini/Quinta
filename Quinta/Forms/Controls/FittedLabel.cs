using Quinta.Core;

namespace Quinta;

/// <summary>
/// Single line of centred text that never wraps: when the space is too small
/// for <see cref="Control.Font"/>, the font shrinks until the text fits.
/// </summary>
internal sealed class FittedLabel : Control
{
    private const float MinimumFontSize = 8f;
    private const TextFormatFlags Flags =
        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    private Font? _fittedFont;

    public FittedLabel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }

    protected override void OnTextChanged(EventArgs e)
    {
        ResetFit();
        base.OnTextChanged(e);
    }

    protected override void OnFontChanged(EventArgs e)
    {
        ResetFit();
        base.OnFontChanged(e);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        ResetFit();
        base.OnSizeChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        _fittedFont ??= CreateFittedFont(e.Graphics);
        TextRenderer.DrawText(e.Graphics, Text, _fittedFont, ClientRectangle, ForeColor, Flags);
    }

    private Font CreateFittedFont(Graphics graphics)
    {
        var measured = TextRenderer.MeasureText(graphics, Text, Font, new Size(int.MaxValue, int.MaxValue), Flags);
        float size = TextFit.FontSize(Font.Size, MinimumFontSize, measured, ClientSize);
        return new Font(Font.FontFamily, size, Font.Style, Font.Unit);
    }

    private void ResetFit()
    {
        _fittedFont?.Dispose();
        _fittedFont = null;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _fittedFont?.Dispose();
        base.Dispose(disposing);
    }
}
