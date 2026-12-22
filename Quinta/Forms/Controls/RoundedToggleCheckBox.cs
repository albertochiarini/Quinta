using System.ComponentModel;
using System.Drawing.Drawing2D;
using static Quinta.Theme;

namespace Quinta;

internal sealed class RoundedToggleCheckBox : CheckBox
{
    private bool _hovered;
    private bool _pressed;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 7;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Color.FromArgb(68, 68, 73);

    public RoundedToggleCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Appearance = System.Windows.Forms.Appearance.Button;
        FlatStyle = FlatStyle.Flat;
        TextAlign = ContentAlignment.MiddleCenter;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) _pressed = true;
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        Invalidate();
        base.OnCheckedChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        // Paint the control's full rectangular area with its parent's surface
        // color first. This prevents square corners from showing through the
        // rounded button silhouette in WinForms.
        e.Graphics.Clear(Parent?.BackColor ?? BackColor);

        var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var path = CreateRoundedPath(bounds, LogicalToDeviceUnits(CornerRadius));

        Color fill = BackColor;
        if (!Enabled) fill = ControlPaint.Dark(BackColor, 0.18f);
        else if (_pressed) fill = ControlPaint.Dark(BackColor, 0.12f);
        else if (_hovered && !Checked) fill = ControlPaint.Light(BackColor, 0.12f);

        using (var brush = new SolidBrush(fill))
            e.Graphics.FillPath(brush, path);
        using (var pen = new Pen(BorderColor, 1f))
            e.Graphics.DrawPath(pen, path);

        TextRenderer.DrawText(
            e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : SystemColors.GrayText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }
}
