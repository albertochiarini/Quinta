using Quinta.Core;
using static Quinta.Theme;

namespace Quinta;

/// <summary>Clean timer output intended for a projector or confidence monitor.</summary>
public sealed class ProjectionForm : Form
{
    private readonly Label _titleLabel = new();
    private readonly Label _speakerLabel = new();
    // Large enough to fill any screen: the label shrinks it to the space it has.
    private const float MaximumTimeFontSize = 400f;

    private readonly FittedLabel _timeLabel = new();
    private readonly Label _stateLabel = new();
    private readonly StageProgressBar _progressBar = new();
    private readonly ComboBox _screenSelector = new();
    private readonly RoundedButton _fullscreenButton = CreateButton("FULLSCREEN", 150, 34, AccentColor);

    private bool _fullscreen;
    private Rectangle _windowedBounds;
    private Size _windowedMinimumSize;
    private FormBorderStyle _windowedBorderStyle;

    public ProjectionForm()
    {
        SuspendLayout();
        Text = "Quinta — Projection";
        BackColor = StageBackgroundColor;
        ForeColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 450);
        Size = new Size(1100, 650);
        KeyPreview = true;

        BuildInterface();
        ScaleWithDisplay(this);
        ResumeLayout(true);
        LimitToScreen(this);

        _windowedBounds = Bounds;
        _windowedMinimumSize = MinimumSize;
        _windowedBorderStyle = FormBorderStyle;
        PopulateScreens();
        KeyDown += HandleKeyDown;
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(32, 24, 32, 26),
            BackColor = StageBackgroundColor
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = StageBackgroundColor
        };
        _fullscreenButton.Click += (_, _) => ToggleFullscreen();

        _screenSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        _screenSelector.Width = 210;
        _screenSelector.Height = 34;
        _screenSelector.Font = UiFont(10f);
        _screenSelector.FlatStyle = FlatStyle.Flat;
        _screenSelector.BackColor = ElevatedSurfaceColor;
        _screenSelector.ForeColor = Color.White;
        _screenSelector.Margin = new Padding(8, 3, 8, 3);
        _screenSelector.SelectedIndexChanged += (_, _) => MoveToSelectedScreen();
        toolbar.Controls.Add(_fullscreenButton);
        toolbar.Controls.Add(_screenSelector);

        _titleLabel.Dock = DockStyle.Fill;
        _titleLabel.Text = "QUINTA";
        _titleLabel.TextAlign = ContentAlignment.MiddleCenter;
        _titleLabel.Font = UiFont(24f, FontStyle.Bold);
        _titleLabel.ForeColor = Color.White;
        _titleLabel.AutoEllipsis = true;
        _titleLabel.UseMnemonic = false;

        _speakerLabel.Dock = DockStyle.Fill;
        _speakerLabel.TextAlign = ContentAlignment.MiddleCenter;
        _speakerLabel.Font = UiFont(18f);
        _speakerLabel.ForeColor = MutedTextColor;
        _speakerLabel.AutoEllipsis = true;
        _speakerLabel.UseMnemonic = false;

        _timeLabel.Dock = DockStyle.Fill;
        _timeLabel.Text = "10:00";
        _timeLabel.BackColor = StageBackgroundColor;
        _timeLabel.Font = TimerFont(MaximumTimeFontSize, FontStyle.Bold);
        _timeLabel.ForeColor = Color.White;

        _stateLabel.Dock = DockStyle.Fill;
        _stateLabel.Text = "COUNTDOWN · READY";
        _stateLabel.TextAlign = ContentAlignment.MiddleCenter;
        _stateLabel.Font = UiFont(16f, FontStyle.Bold);
        _stateLabel.ForeColor = MutedTextColor;

        _progressBar.Dock = DockStyle.Fill;
        _progressBar.BackColor = StageBackgroundColor;
        _progressBar.Margin = new Padding(0);

        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_titleLabel, 0, 1);
        root.Controls.Add(_timeLabel, 0, 2);
        root.Controls.Add(_speakerLabel, 0, 3);
        root.Controls.Add(_stateLabel, 0, 4);
        root.Controls.Add(_progressBar, 0, 5);
        Controls.Add(root);
    }

    private void PopulateScreens()
    {
        _screenSelector.Items.Clear();
        foreach (var screen in Screen.AllScreens)
            _screenSelector.Items.Add(new ScreenChoice(screen));

        if (_screenSelector.Items.Count > 0)
        {
            int primaryIndex = Array.FindIndex(Screen.AllScreens, s => s.Primary);
            _screenSelector.SelectedIndex = Math.Max(0, primaryIndex);
        }
    }

    private sealed record ScreenChoice(Screen Screen)
    {
        public override string ToString() =>
            $"{(Screen.Primary ? "Monitor principale" : "Monitor")}: {Screen.Bounds.Width} × {Screen.Bounds.Height}";
    }

    private void MoveToSelectedScreen()
    {
        if (_screenSelector.SelectedItem is not ScreenChoice choice || _fullscreen)
            return;

        var screen = choice.Screen;
        var area = screen.WorkingArea;
        Bounds = new Rectangle(area.X + (area.Width - Width) / 2,
            area.Y + (area.Height - Height) / 2, Width, Height);
    }

    public void UpdateProjection(TimerSnapshot snapshot, string? title, string? speaker)
    {
        if (IsDisposed)
            return;

        _titleLabel.Text = string.IsNullOrWhiteSpace(title) ? "QUINTA" : title;
        _speakerLabel.Text = string.IsNullOrWhiteSpace(speaker) ? string.Empty : speaker;
        _timeLabel.Text = TimerFormatter.Format(snapshot);
        _stateLabel.Text = snapshot.IsOvertime
            ? $"{snapshot.Mode} · OVERTIME"
            : $"{snapshot.Mode} · {snapshot.State}";
        _stateLabel.ForeColor = snapshot.IsOvertime ? Color.OrangeRed :
            snapshot.State == TimerRunState.Running ? SuccessColor : MutedTextColor;
        _timeLabel.ForeColor = snapshot.IsOvertime ? Color.OrangeRed : Color.White;
        var progress = snapshot.Progress ?? 0d;
        _progressBar.Progress = Math.Clamp((int)(progress * 1000), 0, 1000);
        _progressBar.IsOvertime = snapshot.IsOvertime;
    }

    private void ToggleFullscreen()
    {
        if (!_fullscreen)
        {
            _windowedBounds = Bounds;
            _windowedMinimumSize = MinimumSize;
            _windowedBorderStyle = FormBorderStyle;
            var screen = (_screenSelector.SelectedItem as ScreenChoice)?.Screen ?? Screen.PrimaryScreen ?? Screen.AllScreens[0];
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Normal;
            // A small projector may be smaller than the window minimum size.
            MinimumSize = Size.Empty;
            Bounds = screen.Bounds;
            _fullscreen = true;
            _fullscreenButton.Text = "EXIT FULLSCREEN";
        }
        else
        {
            FormBorderStyle = _windowedBorderStyle;
            WindowState = FormWindowState.Normal;
            Bounds = _windowedBounds;
            MinimumSize = _windowedMinimumSize;
            _fullscreen = false;
            _fullscreenButton.Text = "FULLSCREEN";
        }
    }

    private void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape && _fullscreen)
        {
            ToggleFullscreen();
            e.Handled = true;
        }
    }
}
