namespace Quinta;

/// <summary>
/// Owner-drawn list whose rows depend on the list width (rounded right edge,
/// duration column). The native list repaints only the newly uncovered strip
/// when it is resized, leaving pieces of the old rows on screen, so every
/// resize must repaint the rows in full.
/// </summary>
internal sealed class RundownListBox : ListBox
{
    private const int WM_ERASEBKGND = 0x0014;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_ERASEBKGND && DrawMode == DrawMode.OwnerDrawFixed)
        {
            EraseBelowRows(m.WParam);
            m.Result = 1;
            return;
        }

        base.WndProc(ref m);
    }

    // Rows paint their own background from a buffer: erasing under them would
    // only make them flicker.
    private void EraseBelowRows(IntPtr hdc)
    {
        int rowsBottom = Items.Count == 0 ? 0 : GetItemRectangle(Items.Count - 1).Bottom;
        if (rowsBottom >= ClientSize.Height)
            return;

        using var graphics = Graphics.FromHdc(hdc);
        using var brush = new SolidBrush(BackColor);
        graphics.FillRectangle(brush, 0, rowsBottom, ClientSize.Width, ClientSize.Height - rowsBottom);
    }
}
