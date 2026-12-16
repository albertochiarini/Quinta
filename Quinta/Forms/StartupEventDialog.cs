namespace Quinta;

internal enum StartupEventChoice
{
    Resume,
    CreateNew,
    OpenJson,
    Exit
}

internal sealed class StartupEventDialog : Form
{
    public StartupEventChoice Choice { get; private set; } = StartupEventChoice.CreateNew;
    public string? SelectedJsonPath { get; private set; }

    /// <param name="atStartup">
    /// False when opened from inside an event (MENU EVENTO): the first button
    /// goes back to the current event and ESCI closes Quinta.
    /// </param>
    public StartupEventDialog(bool hasAutosave, bool atStartup = true)
    {
        Text = "Quinta — Evento";
        Width = 470;
        Height = 410;
        StartPosition = atStartup ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(30, 30, 34);
        ForeColor = Color.White;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 1,
            RowCount = 5
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 58));

        var heading = new Label
        {
            Text = "SELEZIONA EVENTO",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 15, FontStyle.Bold)
        };

        var resume = atStartup
            ? MakeButton(hasAutosave ? "RIPRENDI EVENTO SALVATO" : "NESSUN EVENTO SALVATO", hasAutosave)
            : MakeButton("TORNA ALL'EVENTO ATTUALE", true);
        resume.Click += (_, _) =>
        {
            if (!atStartup)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            if (!hasAutosave) return;
            Choice = StartupEventChoice.Resume;
            DialogResult = DialogResult.OK;
            Close();
        };

        var create = MakeButton("CREA NUOVO EVENTO", true);
        create.Click += (_, _) =>
        {
            Choice = StartupEventChoice.CreateNew;
            DialogResult = DialogResult.OK;
            Close();
        };

        var open = MakeButton("APRI EVENTO JSON…", true);
        open.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Apri evento Quinta",
                Filter = "Evento Quinta (*.json)|*.json|Tutti i file (*.*)|*.*",
                DefaultExt = "json",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SelectedJsonPath = dialog.FileName;
            Choice = StartupEventChoice.OpenJson;
            DialogResult = DialogResult.OK;
            Close();
        };

        var exit = MakeButton(atStartup ? "ESCI" : "ESCI DA QUINTA", true);
        exit.Click += (_, _) =>
        {
            if (atStartup)
            {
                DialogResult = DialogResult.Cancel;
            }
            else
            {
                Choice = StartupEventChoice.Exit;
                DialogResult = DialogResult.OK;
            }
            Close();
        };

        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(resume, 0, 1);
        layout.Controls.Add(create, 0, 2);
        layout.Controls.Add(open, 0, 3);
        layout.Controls.Add(exit, 0, 4);
        Controls.Add(layout);
    }

    private static Button MakeButton(string text, bool enabled)
    {
        return new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            Enabled = enabled,
            Margin = new Padding(3),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            BackColor = Color.FromArgb(55, 125, 205),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
    }
}
