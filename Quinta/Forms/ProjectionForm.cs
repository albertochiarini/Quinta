using Quinta.Core;

namespace Quinta;

/// <summary>Clean timer output intended for a projector or confidence monitor.</summary>
public sealed class ProjectionForm : Form
{
    private readonly Label _titleLabel = new();
    private readonly Label _speakerLabel = new();
    private readonly Label _timeLabel = new();
    private readonly Label _stateLabel = new();
    private readonly ProgressBar _progressBar = new();
    private readonly ComboBox _screenSelector = new();
    private readonly Button _fullscreenButton = new();

    private bool _fullscreen;
    private Rectangle _windowedBounds;
    private FormBorderStyle _windowedBorderStyle;

    private static readonly Color BackgroundColor = Color.FromArgb(12, 12, 15);
    private static readonly Color AccentColor = Color.FromArgb(55, 125, 205);

    public ProjectionForm()
    {
        Text = "Quinta — Projection";
        BackColor = BackgroundColor;
        ForeColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 450);
        Size = new Size(1100, 650);
        KeyPreview = true;
        _windowedBounds = Bounds;
        _windowedBorderStyle = FormBorderStyle;

        BuildInterface();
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
            BackColor = BackgroundColor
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
            BackColor = BackgroundColor
        };
        _fullscreenButton.Text = "FULLSCREEN";
        _fullscreenButton.Width = 130;
        _fullscreenButton.Height = 34;
        StyleButton(_fullscreenButton, AccentColor);
        _fullscreenButton.Click += (_, _) => ToggleFullscreen();

        _screenSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        _screenSelector.Width = 210;
        _screenSelector.Height = 34;
        _screenSelector.Font = new Font("Segoe UI", 10);
        _screenSelector.Margin = new Padding(8, 3, 8, 3);
        _screenSelector.SelectedIndexChanged += (_, _) => MoveToSelectedScreen();
        toolbar.Controls.Add(_fullscreenButton);
        toolbar.Controls.Add(_screenSelector);

        _titleLabel.Dock = DockStyle.Fill;
        _titleLabel.Text = "QUINTA";
        _titleLabel.TextAlign = ContentAlignment.MiddleCenter;
        _titleLabel.Font = new Font("Segoe UI", 24, FontStyle.Bold);
        _titleLabel.ForeColor = Color.White;
        _titleLabel.AutoEllipsis = true;

        _speakerLabel.Dock = DockStyle.Fill;
        _speakerLabel.TextAlign = ContentAlignment.MiddleCenter;
        _speakerLabel.Font = new Font("Segoe UI", 18);
        _speakerLabel.ForeColor = Color.Silver;
        _speakerLabel.AutoEllipsis = true;

        _timeLabel.Dock = DockStyle.Fill;
        _timeLabel.Text = "10:00";
        _timeLabel.TextAlign = ContentAlignment.MiddleCenter;
        _timeLabel.Font = new Font("Segoe UI", 150, FontStyle.Bold);
        _timeLabel.ForeColor = Color.White;
        _timeLabel.AutoEllipsis = true;

        _stateLabel.Dock = DockStyle.Fill;
        _stateLabel.Text = "COUNTDOWN · READY";
        _stateLabel.TextAlign = ContentAlignment.MiddleCenter;
        _stateLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
        _stateLabel.ForeColor = Color.LightGray;

        _progressBar.Dock = DockStyle.Fill;
        _progressBar.Minimum = 0;
        _progressBar.Maximum = 1000;
        _progressBar.Style = ProgressBarStyle.Continuous;

        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_titleLabel, 0, 1);
        root.Controls.Add(_timeLabel, 0, 2);
        root.Controls.Add(_speakerLabel, 0, 3);
        root.Controls.Add(_stateLabel, 0, 4);
        root.Controls.Add(_progressBar, 0, 5);
        Controls.Add(root);
    }

    private static void StyleButton(Button button, Color color)
    {
        button.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        button.BackColor = color;
        button.ForeColor = Color.White;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.Cursor = Cursors.Hand;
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
        _stateLabel.ForeColor = snapshot.IsOvertime ? Color.OrangeRed : Color.LightGray;
        _timeLabel.ForeColor = snapshot.IsOvertime ? Color.OrangeRed : Color.White;
        var progress = snapshot.Progress ?? 0d;
        _progressBar.Value = Math.Clamp((int)(progress * _progressBar.Maximum),
            _progressBar.Minimum, _progressBar.Maximum);
    }

    private void ToggleFullscreen()
    {
        if (!_fullscreen)
        {
            _windowedBounds = Bounds;
            _windowedBorderStyle = FormBorderStyle;
            var screen = (_screenSelector.SelectedItem as ScreenChoice)?.Screen ?? Screen.PrimaryScreen ?? Screen.AllScreens[0];
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Normal;
            Bounds = screen.Bounds;
            _fullscreen = true;
            _fullscreenButton.Text = "EXIT FULLSCREEN";
        }
        else
        {
            FormBorderStyle = _windowedBorderStyle;
            WindowState = FormWindowState.Normal;
            Bounds = _windowedBounds;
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
