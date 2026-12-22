using static Quinta.Theme;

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
        SuspendLayout();

        Text = "Quinta — Evento";
        ClientSize = new Size(440, 366);
        StartPosition = atStartup ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = BackgroundColor;
        ForeColor = Color.White;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 3
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var heading = new Label
        {
            Text = "SELEZIONA EVENTO",
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            TextAlign = ContentAlignment.TopLeft,
            Font = UiFont(13.5f, FontStyle.Bold)
        };

        var actions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 1,
            RowCount = 4,
            BackColor = SurfaceColor
        };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++)
            actions.RowStyles.Add(new RowStyle(SizeType.Percent, 25));

        // One highlighted action: go on with the event there is, or create one.
        bool canResume = !atStartup || hasAutosave;
        var resume = MakeButton(
            !atStartup ? "TORNA ALL'EVENTO ATTUALE" :
            hasAutosave ? "RIPRENDI EVENTO SALVATO" : "NESSUN EVENTO SALVATO",
            primary: canResume);
        resume.Enabled = canResume;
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

        var create = MakeButton("CREA NUOVO EVENTO", primary: !canResume);
        create.Click += (_, _) =>
        {
            Choice = StartupEventChoice.CreateNew;
            DialogResult = DialogResult.OK;
            Close();
        };

        var open = MakeButton("APRI EVENTO JSON…");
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

        var exit = MakeButton(atStartup ? "ESCI" : "ESCI DA QUINTA");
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

        actions.Controls.Add(resume, 0, 0);
        actions.Controls.Add(create, 0, 1);
        actions.Controls.Add(open, 0, 2);
        actions.Controls.Add(exit, 0, 3);

        var card = CreateCardPanel();
        card.Margin = new Padding(0);
        card.Controls.Add(actions);

        root.Controls.Add(CreateBrandLabel(), 0, 0);
        root.Controls.Add(heading, 0, 1);
        root.Controls.Add(card, 0, 2);
        Controls.Add(root);

        ScaleWithDisplay(this);
        ResumeLayout(true);
    }

    private static RoundedButton MakeButton(string text, bool primary = false)
    {
        var button = CreateButton(text, 0, 44, primary ? AccentColor : ButtonColor);
        button.Dock = DockStyle.Fill;
        button.Margin = new Padding(4);
        button.Font = UiFont(10f, FontStyle.Bold);
        return button;
    }
}
