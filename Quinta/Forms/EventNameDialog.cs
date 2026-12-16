using static Quinta.Theme;

namespace Quinta;

/// <summary>Small modal dialog that asks for the event name.</summary>
internal static class EventNameDialog
{
    /// <summary>Asks for the event name. Returns null when the user cancels.</summary>
    public static string? Show(IWin32Window owner, string currentName, string confirmText = "CREA EVENTO")
    {
        using var prompt = new Form
        {
            Text = "Nome evento",
            ClientSize = new Size(420, 190),
            MinimumSize = new Size(420, 190),
            StartPosition = FormStartPosition.CenterScreen,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            BackColor = BackgroundColor,
            ForeColor = Color.White,
            AutoScaleMode = AutoScaleMode.Font
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 1,
            RowCount = 3,
            BackColor = BackgroundColor
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var promptLabel = new Label
        {
            Text = "Inserisci il nome dell'evento:",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UiFont(10f),
            ForeColor = Color.White
        };

        var nameInput = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = currentName == "Nuovo evento" ? string.Empty : currentName,
            Font = UiFont(10.5f),
            Margin = new Padding(0, 4, 0, 8)
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0),
            Margin = new Padding(0)
        };

        var okButton = new Button
        {
            Text = confirmText,
            Width = 125,
            Height = 34,
            DialogResult = DialogResult.OK,
            Font = UiFont(9.5f, FontStyle.Bold),
            BackColor = AccentColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(6, 0, 0, 0)
        };
        okButton.FlatAppearance.BorderSize = 0;

        var cancelButton = new Button
        {
            Text = "ANNULLA",
            Width = 100,
            Height = 34,
            DialogResult = DialogResult.Cancel,
            Font = UiFont(9.5f, FontStyle.Bold),
            BackColor = ButtonColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(6, 0, 0, 0)
        };
        cancelButton.FlatAppearance.BorderSize = 0;

        buttons.Controls.Add(okButton);
        buttons.Controls.Add(cancelButton);
        layout.Controls.Add(promptLabel, 0, 0);
        layout.Controls.Add(nameInput, 0, 1);
        layout.Controls.Add(buttons, 0, 2);
        prompt.Controls.Add(layout);

        prompt.AcceptButton = okButton;
        prompt.CancelButton = cancelButton;
        prompt.Shown += (_, _) =>
        {
            nameInput.Focus();
            nameInput.SelectAll();
        };

        return prompt.ShowDialog(owner) == DialogResult.OK
            ? (string.IsNullOrWhiteSpace(nameInput.Text) ? "Evento senza nome" : nameInput.Text.Trim())
            : null;
    }
}
