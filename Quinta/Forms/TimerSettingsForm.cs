using Quinta.Core;

namespace Quinta;

public sealed class TimerSettingsForm : Form
{
    private readonly TextBox _titleInput = new();
    private readonly TextBox _speakerInput = new();
    private readonly NumericUpDown _hoursInput = new();
    private readonly NumericUpDown _minutesInput = new();
    private readonly NumericUpDown _secondsInput = new();
    private readonly RundownItem _item;

    public TimerSettingsForm(RundownItem item)
    {
        _item = item;
        Text = "Parametri intervento";
        Size = new Size(470, 440);
        MinimumSize = new Size(470, 440);
        MaximumSize = new Size(470, 440);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(30, 30, 34);
        ForeColor = Color.White;

        BuildInterface();
        LoadItem(item);
    }

    private void BuildInterface()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(20)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        layout.Controls.Add(CreateTextGroup("Titolo intervento", _titleInput), 0, 0);
        layout.Controls.Add(CreateTextGroup("Relatore", _speakerInput), 0, 1);

        var durationPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 8, 0, 0)
        };
        ConfigureInput(_hoursInput, 23);
        ConfigureInput(_minutesInput, 59);
        ConfigureInput(_secondsInput, 59);
        durationPanel.Controls.Add(CreateInputGroup("Ore", _hoursInput));
        durationPanel.Controls.Add(CreateInputGroup("Minuti", _minutesInput));
        durationPanel.Controls.Add(CreateInputGroup("Secondi", _secondsInput));
        layout.Controls.Add(durationPanel, 0, 2);

        var presetsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 8, 0, 0),
            WrapContents = true
        };
        int[] presets = { 5, 10, 15, 20, 30, 45, 60 };
        foreach (int minutes in presets)
        {
            var button = new Button
            {
                Text = $"{minutes} min",
                Width = 75,
                Height = 35,
                Margin = new Padding(4),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(55, 55, 62),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            button.Click += (_, _) =>
            {
                _hoursInput.Value = minutes / 60;
                _minutesInput.Value = minutes % 60;
                _secondsInput.Value = 0;
            };
            presetsPanel.Controls.Add(button);
        }
        layout.Controls.Add(presetsPanel, 0, 3);

        var buttonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };
        var applyButton = new Button
        {
            Text = "Salva",
            Width = 100,
            Height = 35,
            DialogResult = DialogResult.OK,
            BackColor = Color.FromArgb(40, 120, 80),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        var cancelButton = new Button
        {
            Text = "Annulla",
            Width = 100,
            Height = 35,
            DialogResult = DialogResult.Cancel,
            BackColor = Color.FromArgb(55, 55, 62),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        applyButton.Click += (_, _) =>
        {
            string title = _titleInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show(this, "Inserisci il titolo dell'intervento.",
                    "Titolo mancante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            var selectedDuration = new TimeSpan(
                (int)_hoursInput.Value,
                (int)_minutesInput.Value,
                (int)_secondsInput.Value);

            if (selectedDuration <= TimeSpan.Zero)
            {
                MessageBox.Show(this, "La durata deve essere maggiore di zero.",
                    "Durata non valida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            _item.Title = title;
            _item.Speaker = _speakerInput.Text.Trim();
            _item.Duration = selectedDuration;
        };

        buttonsPanel.Controls.Add(applyButton);
        buttonsPanel.Controls.Add(cancelButton);
        layout.Controls.Add(buttonsPanel, 0, 4);
        Controls.Add(layout);

        AcceptButton = applyButton;
        CancelButton = cancelButton;
    }

    private static Panel CreateTextGroup(string labelText, TextBox input)
    {
        var panel = new Panel { Dock = DockStyle.Fill };
        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Top,
            Height = 22,
            ForeColor = Color.LightGray
        };
        input.Dock = DockStyle.Bottom;
        input.Height = 30;
        input.Font = new Font("Segoe UI", 11);
        input.BackColor = Color.FromArgb(45, 45, 50);
        input.ForeColor = Color.White;
        input.BorderStyle = BorderStyle.FixedSingle;
        panel.Controls.Add(input);
        panel.Controls.Add(label);
        return panel;
    }

    private static void ConfigureInput(NumericUpDown input, int maximum)
    {
        input.Minimum = 0;
        input.Maximum = maximum;
        input.Width = 85;
        input.Height = 30;
        input.Font = new Font("Segoe UI", 14);
        input.BackColor = Color.FromArgb(45, 45, 50);
        input.ForeColor = Color.White;
        input.TextAlign = HorizontalAlignment.Center;
    }

    private static Panel CreateInputGroup(string labelText, NumericUpDown input)
    {
        var panel = new Panel { Width = 105, Height = 60 };
        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Top,
            Height = 20,
            ForeColor = Color.LightGray
        };
        input.Location = new Point(0, 22);
        panel.Controls.Add(label);
        panel.Controls.Add(input);
        return panel;
    }

    private void LoadItem(RundownItem item)
    {
        _titleInput.Text = item.Title;
        _speakerInput.Text = item.Speaker;
        _hoursInput.Value = Math.Min(_hoursInput.Maximum, item.Duration.Hours + item.Duration.Days * 24);
        _minutesInput.Value = item.Duration.Minutes;
        _secondsInput.Value = item.Duration.Seconds;
    }
}
