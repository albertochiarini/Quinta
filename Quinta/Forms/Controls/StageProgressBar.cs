using System.ComponentModel;
using System.Drawing.Drawing2D;
using static Quinta.Theme;

namespace Quinta;

internal sealed class StageProgressBar : Control
{
    private int _progress;
    private bool _isOvertime;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Progress
    {
        get => _progress;
        set { _progress = Math.Clamp(value, 0, 1000); Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOvertime
    {
        get => _isOvertime;
        set { _isOvertime = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color TrackColor { get; set; } = ElevatedSurfaceColor;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color ProgressColor { get; set; } = SuccessColor;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color OvertimeColor { get; set; } = DangerColor;

    public StageProgressBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 14;
        MinimumSize = new Size(10, 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        int inset = 1;
        int barHeight = Math.Max(4, ClientSize.Height - 4);
        var track = new Rectangle(inset, (ClientSize.Height - barHeight) / 2,
            Math.Max(1, ClientSize.Width - inset * 2), barHeight);

        using var trackPath = CreateRoundedPath(track, 4);
        using (var brush = new SolidBrush(TrackColor))
            e.Graphics.FillPath(brush, trackPath);

        int fillWidth = (int)Math.Round(track.Width * (_progress / 1000d));
        if (fillWidth > 0)
        {
            var fill = new Rectangle(track.X, track.Y, Math.Min(track.Width, fillWidth), track.Height);
            using var fillPath = CreateRoundedPath(fill, 4);
            using var fillBrush = new SolidBrush(_isOvertime ? OvertimeColor : ProgressColor);
            e.Graphics.FillPath(fillBrush, fillPath);
        }
    }
}
