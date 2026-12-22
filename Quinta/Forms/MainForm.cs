using Quinta.Core;
using System.Drawing.Drawing2D;
using static Quinta.Theme;

namespace Quinta;

public sealed class MainForm : Form
{
    // Event, item on air, timer engine and auto-advance live here, outside the UI.
    private readonly ShowController _show = new();
    private readonly System.Windows.Forms.Timer _uiTimer = new() { Interval = 100 };

    private readonly RundownListBox _rundownList = new();
    private const int RundownItemHeight = 68;
    private int _hoveredGoIndex = -1;
    private readonly FittedLabel _timeLabel = new();
    private readonly Label _stateLabel = new();
    private readonly Label _currentInterventionLabel = new();
    private readonly StageProgressBar _progressBar = new();
    private readonly RoundedToggleCheckBox _autoAdvanceSwitch = new();

    private ProjectionForm? _projectionForm;
    private Button? _playPauseButton;
    private readonly Label _autosaveStatusLabel = new();
    private readonly ToolTip _statusToolTip = new();
    private bool _saveErrorPopupShown;
    private readonly Label _eventTitleLabel = new();
    private readonly Label _liveStatusLabel = new();
    private bool _isLoadingEvent;
    // Set once the interface exists; before that (e.g. ESCI at startup) the
    // live state on disk must be left untouched so a crash can still be recovered.
    private bool _liveStateEnabled;

    private readonly EventStorage _storage = new(EventStorage.DefaultDirectory);

    public MainForm()
    {
        Text = "Quinta — Control Panel";
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        MinimumSize = new Size(860, 610);
        Size = new Size(1360, 850);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BackgroundColor;
        ForeColor = Color.White;
        TextChanged += (_, _) => UpdateEventTitle();

        var startChoice = ShowEventMenu(atStartup: true);
        if (startChoice is null)
        {
            Shown += (_, _) => Close();
            return;
        }

        BuildInterface();
        _show.Changed += OnShowChanged;
        _liveStateEnabled = true;

        ApplyEventMenuChoice(startChoice);

        _uiTimer.Tick += (_, _) => RefreshDisplay();
        _uiTimer.Start();

        RefreshDisplay();
    }

    private sealed record EventMenuChoice(StartupEventChoice Choice, string? JsonPath, string? NewEventName);

    /// <summary>
    /// Shows the event menu (resume, create, open). Used at startup and from
    /// the MENU EVENTO button. Returns null when the user backs out: at startup
    /// that closes the app, from inside an event it keeps the current one.
    /// </summary>
    private EventMenuChoice? ShowEventMenu(bool atStartup)
    {
        // Loop back to the menu when the user backs out of a step, so nothing
        // is overwritten by mistake.
        while (true)
        {
            using var menu = new StartupEventDialog(_storage.AutosaveExists, atStartup);
            var result = atStartup ? menu.ShowDialog() : menu.ShowDialog(this);
            if (result == DialogResult.Cancel)
                return null;

            var choice = menu.Choice;
            string? jsonPath = menu.SelectedJsonPath;

            switch (choice)
            {
                case StartupEventChoice.Exit:
                case StartupEventChoice.Resume:
                    return new EventMenuChoice(choice, null, null);

                case StartupEventChoice.OpenJson:
                    if (string.IsNullOrWhiteSpace(jsonPath))
                        continue;
                    if (!atStartup && _show.IsTimerActive &&
                        !ConfirmStopLiveTimer("Aprire un altro evento fermerà il timer in onda."))
                        continue;
                    return new EventMenuChoice(choice, jsonPath, null);

                case StartupEventChoice.CreateNew:
                    if (!ConfirmReplaceWithNewEvent(atStartup))
                        continue;
                    string? name = PromptEventName("Nuovo evento");
                    if (name is null)
                        continue;
                    return new EventMenuChoice(choice, null, name);
            }
        }
    }

    private bool ConfirmReplaceWithNewEvent(bool atStartup)
    {
        if (atStartup)
        {
            return !_storage.AutosaveHasContent() ||
                MessageBox.Show(
                    "Esiste un evento salvato automaticamente con una scaletta.\n\n" +
                    "Creando un nuovo evento verrà sovrascritto. Continuare?",
                    "Crea nuovo evento",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        if (_show.IsTimerActive &&
            !ConfirmStopLiveTimer("Creando un nuovo evento il timer in onda si fermerà."))
            return false;

        return _show.Event.Rundown.Count == 0 ||
            MessageBox.Show(this,
                $"L'evento \"{_show.Event.Name}\" verrà chiuso e il salvataggio automatico sovrascritto.\n\n" +
                "Se non l'hai salvato con SAVE JSON, la sua scaletta andrà persa. Continuare?",
                "Crea nuovo evento",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    private void ApplyEventMenuChoice(EventMenuChoice menuChoice)
    {
        switch (menuChoice.Choice)
        {
            case StartupEventChoice.Resume:
                RestoreAutosave();
                break;
            case StartupEventChoice.CreateNew:
                CreateNewEvent(menuChoice.NewEventName!);
                break;
            case StartupEventChoice.OpenJson:
                LoadEventFromPath(menuChoice.JsonPath!);
                break;
            case StartupEventChoice.Exit:
                Close();
                break;
        }
    }

    /// <summary>MENU EVENTO: back to the start menu from inside an event.</summary>
    private void OpenEventMenu()
    {
        if (ShowEventMenu(atStartup: false) is EventMenuChoice menuChoice)
            ApplyEventMenuChoice(menuChoice);
    }

    private void BuildInterface()
    {
        SuspendLayout();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(18),
            BackColor = BackgroundColor
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Top application bar: event identity and the few global actions.
        // The title gets the space the actions leave, and is cut with "…".
        var topBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = BackgroundColor,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 0, 10)
        };
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var identity = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = BackgroundColor,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0)
        };
        identity.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        identity.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        identity.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _eventTitleLabel.Dock = DockStyle.Fill;
        _eventTitleLabel.Margin = new Padding(0);
        _eventTitleLabel.AutoEllipsis = true;
        _eventTitleLabel.UseMnemonic = false;
        _eventTitleLabel.Font = UiFont(13.5f, FontStyle.Bold);
        _eventTitleLabel.ForeColor = Color.White;
        _eventTitleLabel.TextAlign = ContentAlignment.MiddleLeft;
        _eventTitleLabel.Text = "Nuovo evento";
        identity.Controls.Add(CreateBrandLabel(), 0, 0);
        identity.Controls.Add(_eventTitleLabel, 0, 1);

        var globalActions = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Right,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0),
            BackColor = BackgroundColor
        };

        globalActions.Controls.Add(MakeButton("PROJECTION", 116, 38, OpenProjection, AccentColor));
        globalActions.Controls.Add(MakeButton("SAVE JSON", 96, 38, SaveEvent));
        globalActions.Controls.Add(MakeButton("OPEN JSON", 96, 38, LoadEvent));
        globalActions.Controls.Add(MakeButton("MENU EVENTO", 116, 38, OpenEventMenu, ButtonColor,
            "Torna alla schermata iniziale: nuovo evento o apri un file JSON"));

        _autosaveStatusLabel.Text = "SAVED";
        _autosaveStatusLabel.Width = 110;
        _autosaveStatusLabel.Height = 38;
        _autosaveStatusLabel.TextAlign = ContentAlignment.MiddleRight;
        _autosaveStatusLabel.Font = UiFont(9f, FontStyle.Bold);
        _autosaveStatusLabel.ForeColor = SuccessColor;
        _autosaveStatusLabel.Margin = new Padding(4, 3, 8, 3);
        globalActions.Controls.Add(_autosaveStatusLabel);

        topBar.Controls.Add(identity, 0, 0);
        topBar.Controls.Add(globalActions, 1, 0);

        // Main workspace follows the controller's preview-left / rundown-right layout.
        var workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BackgroundColor,
            Margin = new Padding(0)
        };
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));

        // LEFT: active timer preview and operational controls.
        var previewCard = CreateCardPanel();
        previewCard.Margin = new Padding(0, 0, 9, 0);

        var previewLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 8,
            Padding = new Padding(18, 14, 18, 14),
            BackColor = SurfaceColor
        };
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        previewLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        var previewTop = new Panel { Dock = DockStyle.Fill, BackColor = SurfaceColor };
        var previewCaption = new Label
        {
            Text = "TIMER PREVIEW",
            Dock = DockStyle.Left,
            Width = 130,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UiFont(9.5f, FontStyle.Bold),
            ForeColor = MutedTextColor
        };
        _liveStatusLabel.Text = "● READY";
        _liveStatusLabel.Dock = DockStyle.Right;
        _liveStatusLabel.Width = 100;
        _liveStatusLabel.TextAlign = ContentAlignment.MiddleRight;
        _liveStatusLabel.Font = UiFont(9f, FontStyle.Bold);
        _liveStatusLabel.ForeColor = MutedTextColor;
        previewTop.Controls.Add(_liveStatusLabel);
        previewTop.Controls.Add(previewCaption);

        var interventionPanel = new Panel { Dock = DockStyle.Fill, BackColor = SurfaceColor };
        _currentInterventionLabel.Dock = DockStyle.Fill;
        _currentInterventionLabel.TextAlign = ContentAlignment.MiddleCenter;
        _currentInterventionLabel.Font = UiFont(12f, FontStyle.Bold);
        _currentInterventionLabel.ForeColor = Color.White;
        _currentInterventionLabel.AutoEllipsis = true;
        _currentInterventionLabel.UseMnemonic = false;
        _currentInterventionLabel.Text = "Seleziona un intervento";
        interventionPanel.Controls.Add(_currentInterventionLabel);

        var clockPanel = new Panel { Dock = DockStyle.Fill, BackColor = SurfaceColor };
        _timeLabel.Dock = DockStyle.Fill;
        _timeLabel.BackColor = SurfaceColor;
        _timeLabel.Font = TimerFont(68f, FontStyle.Regular);
        _timeLabel.ForeColor = Color.White;
        _timeLabel.Text = "10:00";

        _stateLabel.Dock = DockStyle.Bottom;
        _stateLabel.Height = 32;
        _stateLabel.TextAlign = ContentAlignment.MiddleCenter;
        _stateLabel.Font = UiFont(9.5f, FontStyle.Bold);
        _stateLabel.ForeColor = MutedTextColor;
        _stateLabel.Text = "COUNTDOWN · READY";
        clockPanel.Controls.Add(_timeLabel);
        clockPanel.Controls.Add(_stateLabel);

        _progressBar.Dock = DockStyle.Fill;
        _progressBar.BackColor = SurfaceColor;
        _progressBar.TrackColor = ElevatedSurfaceColor;
        _progressBar.ProgressColor = SuccessColor;
        _progressBar.OvertimeColor = DangerColor;
        _progressBar.Margin = new Padding(0, 8, 0, 8);

        var transportPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(0, 7, 0, 0),
            Margin = new Padding(0),
            BackColor = SurfaceColor
        };
        _playPauseButton = MakeButton("PLAY", 0, 42, TogglePlayPause, SuccessColor,
            "Avvia o mette in pausa il timer in onda");
        // GO is not here: each row of the rundown has its own GO button, so
        // it is never mistaken for PLAY/PAUSE.
        var transportButtons = new[]
        {
            MakeButton("−1 MIN", 0, 42, () => AdjustMinutes(-1)),
            _playPauseButton,
            MakeButton("RESET", 0, 42, ResetTimer),
            MakeButton("+1 MIN", 0, 42, () => AdjustMinutes(1))
        };
        float[] transportWidths = { 22, 34, 22, 22 };
        for (int i = 0; i < transportButtons.Length; i++)
        {
            transportPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, transportWidths[i]));
            transportButtons[i].Dock = DockStyle.Fill;
            transportButtons[i].Margin = new Padding(2, 0, 2, 0);
            transportPanel.Controls.Add(transportButtons[i], i, 0);
        }

        var adjustmentTitle = new Label
        {
            Text = "AGGIUNGI / RIMUOVI",
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UiFont(9.5f, FontStyle.Bold),
            ForeColor = MutedTextColor
        };

        // Auto-advance has its own row: it is a setting, not a time command.
        var autoAdvanceRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = SurfaceColor,
            Margin = new Padding(0),
            Padding = new Padding(0, 8, 0, 0)
        };
        autoAdvanceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        autoAdvanceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));

        _autoAdvanceSwitch.Appearance = System.Windows.Forms.Appearance.Button;
        _autoAdvanceSwitch.Text = _show.Event.AutoAdvance ? "ON" : "OFF";
        _autoAdvanceSwitch.TextAlign = ContentAlignment.MiddleCenter;
        _autoAdvanceSwitch.Dock = DockStyle.Fill;
        _autoAdvanceSwitch.Margin = new Padding(2, 2, 2, 0);
        _autoAdvanceSwitch.FlatStyle = FlatStyle.Flat;
        _autoAdvanceSwitch.FlatAppearance.BorderSize = 1;
        _autoAdvanceSwitch.FlatAppearance.BorderColor = BorderColor;
        _autoAdvanceSwitch.FlatAppearance.MouseOverBackColor = AccentColor;
        _autoAdvanceSwitch.BackColor = _show.Event.AutoAdvance ? AccentColor : ButtonColor;
        _autoAdvanceSwitch.ForeColor = Color.White;
        _autoAdvanceSwitch.Font = UiFont(8.5f, FontStyle.Bold);
        _autoAdvanceSwitch.CornerRadius = 6;
        _autoAdvanceSwitch.BorderColor = BorderColor;
        _autoAdvanceSwitch.Checked = _show.Event.AutoAdvance;
        _autoAdvanceSwitch.CheckedChanged += (_, _) =>
        {
            _show.Event.AutoAdvance = _autoAdvanceSwitch.Checked;
            _autoAdvanceSwitch.Text = _autoAdvanceSwitch.Checked ? "ON" : "OFF";
            _autoAdvanceSwitch.BackColor = _autoAdvanceSwitch.Checked ? AccentColor : ButtonColor;
            ScheduleAutosave();
        };

        var autoAdvanceLabel = new Label
        {
            Text = "AUTO-ADVANCE",
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UiFont(9.5f, FontStyle.Bold),
            ForeColor = MutedTextColor
        };
        autoAdvanceRow.Controls.Add(autoAdvanceLabel, 0, 0);
        autoAdvanceRow.Controls.Add(_autoAdvanceSwitch, 1, 0);

        var adjustmentGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = SurfaceColor,
            Padding = new Padding(0, 2, 0, 0),
            Margin = new Padding(0)
        };
        adjustmentGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        adjustmentGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var minusButtons = CreateAdjustmentRow(
            ("−10m", () => AdjustMinutes(-10), "Rimuovi 10 minuti"),
            ("−5m", () => AdjustMinutes(-5), "Rimuovi 5 minuti"),
            ("−2m", () => AdjustMinutes(-2), "Rimuovi 2 minuti"),
            ("−1m", () => AdjustMinutes(-1), "Rimuovi 1 minuto"),
            ("−30s", () => AdjustTime(TimeSpan.FromSeconds(-30)), "Rimuovi 30 secondi"),
            ("−10s", () => AdjustTime(TimeSpan.FromSeconds(-10)), "Rimuovi 10 secondi"));

        var plusButtons = CreateAdjustmentRow(
            ("+10s", () => AdjustTime(TimeSpan.FromSeconds(10)), "Aggiungi 10 secondi"),
            ("+30s", () => AdjustTime(TimeSpan.FromSeconds(30)), "Aggiungi 30 secondi"),
            ("+1m", () => AdjustMinutes(1), "Aggiungi 1 minuto"),
            ("+2m", () => AdjustMinutes(2), "Aggiungi 2 minuti"),
            ("+5m", () => AdjustMinutes(5), "Aggiungi 5 minuti"),
            ("+10m", () => AdjustMinutes(10), "Aggiungi 10 minuti"));

        adjustmentGrid.Controls.Add(minusButtons, 0, 0);
        adjustmentGrid.Controls.Add(plusButtons, 0, 1);

        previewLayout.Controls.Add(previewTop, 0, 0);
        previewLayout.Controls.Add(interventionPanel, 0, 1);
        previewLayout.Controls.Add(clockPanel, 0, 2);
        previewLayout.Controls.Add(_progressBar, 0, 3);
        previewLayout.Controls.Add(transportPanel, 0, 4);
        previewLayout.Controls.Add(adjustmentTitle, 0, 5);
        previewLayout.Controls.Add(adjustmentGrid, 0, 6);
        previewLayout.Controls.Add(autoAdvanceRow, 0, 7);
        previewCard.Controls.Add(previewLayout);

        // RIGHT: rundown list, row actions and event statistics.
        var rundownCard = CreateCardPanel();
        rundownCard.Margin = new Padding(9, 0, 0, 0);

        var rundownLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(16, 14, 16, 12),
            BackColor = SurfaceColor
        };
        rundownLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        rundownLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        rundownLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rundownLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        var rundownHeader = new Panel { Dock = DockStyle.Fill, BackColor = SurfaceColor };
        var rundownTitle = new Label
        {
            Text = "RUNDOWN",
            Dock = DockStyle.Left,
            Width = 150,
            Font = UiFont(12.5f, FontStyle.Bold),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var addButton = MakeButton("+ ADD TIMER", 126, 36, AddIntervention, AccentColor);
        addButton.Dock = DockStyle.Right;
        rundownHeader.Controls.Add(addButton);
        rundownHeader.Controls.Add(rundownTitle);

        var rundownToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 4),
            BackColor = SurfaceColor
        };
        rundownToolbar.Controls.Add(MakeButton("EDIT", 70, 32, EditIntervention, AccentColor));
        rundownToolbar.Controls.Add(MakeButton("DELETE", 78, 32, DeleteIntervention, DangerColor));
        rundownToolbar.Controls.Add(MakeButton("↑ MOVE", 78, 32, () => MoveIntervention(-1)));
        rundownToolbar.Controls.Add(MakeButton("↓ MOVE", 78, 32, () => MoveIntervention(1)));

        _rundownList.Dock = DockStyle.Fill;
        _rundownList.IntegralHeight = false;
        _rundownList.BackColor = SurfaceColor;
        _rundownList.ForeColor = Color.White;
        _rundownList.BorderStyle = BorderStyle.None;
        _rundownList.Font = UiFont(10f);
        _rundownList.Margin = new Padding(0, 4, 0, 4);
        // Clicking a row only selects it. The live item changes only with the
        // GO button drawn at the left of each row.
        _rundownList.DrawMode = DrawMode.OwnerDrawFixed;
        _rundownList.DrawItem += DrawRundownItem;
        _rundownList.MouseClick += RundownListMouseClick;
        _rundownList.MouseMove += RundownListMouseMove;
        _rundownList.MouseLeave += (_, _) => SetHoveredGoIndex(-1);

        var rundownFooter = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UiFont(8.5f),
            ForeColor = MutedTextColor,
            Text = "CTRL + ↑ / ↓  ·  RIORDINA GLI INTERVENTI"
        };

        rundownLayout.Controls.Add(rundownHeader, 0, 0);
        rundownLayout.Controls.Add(rundownToolbar, 0, 1);
        rundownLayout.Controls.Add(_rundownList, 0, 2);
        rundownLayout.Controls.Add(rundownFooter, 0, 3);
        rundownCard.Controls.Add(rundownLayout);

        workspace.Controls.Add(previewCard, 0, 0);
        workspace.Controls.Add(rundownCard, 1, 0);
        root.Controls.Add(topBar, 0, 0);
        root.Controls.Add(workspace, 0, 1);
        Controls.Add(root);

        UpdateEventTitle();
        ScaleWithDisplay(this);
        ResumeLayout(true);

        // Not part of the automatic scaling.
        _rundownList.ItemHeight = LogicalToDeviceUnits(RundownItemHeight);

        // With a high display scaling the scaled sizes may exceed the screen.
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea.Size;
        MinimumSize = new Size(Math.Min(MinimumSize.Width, screen.Width), Math.Min(MinimumSize.Height, screen.Height));
        Size = new Size(Math.Min(Width, screen.Width), Math.Min(Height, screen.Height));
    }

    private void UpdateEventTitle()
    {
        const string prefix = "Quinta — ";
        _eventTitleLabel.Text = Text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? Text.Substring(prefix.Length)
            : Text;
    }

    private void SaveEvent()
    {
        string? eventName = PromptEventName(_show.Event.Name, "SALVA");
        if (eventName is null)
            return;

        _show.Event.Name = eventName;

        using var dialog = new SaveFileDialog
        {
            Title = "Salva evento Quinta",
            Filter = "Evento Quinta (*.json)|*.json|Tutti i file (*.*)|*.*",
            DefaultExt = "json",
            AddExtension = true,
            FileName = string.IsNullOrWhiteSpace(_show.Event.Name) || _show.Event.Name == "Nuovo evento"
                ? "Quinta-Evento.json"
                : MakeSafeFileName(_show.Event.Name) + ".json"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            File.WriteAllText(dialog.FileName, StageEventFile.Serialize(_show.Event));

            Text = $"Quinta — {_show.Event.Name}";
            ScheduleAutosave();

            MessageBox.Show(this,
                "Evento salvato correttamente.",
                "Quinta",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                $"Impossibile salvare l'evento.\n\n{ex.Message}",
                "Errore di salvataggio",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private string? PromptEventName(string currentName, string confirmText = "CREA EVENTO") =>
        EventNameDialog.Show(this, currentName, confirmText);

    private void LoadEvent()
    {
        if (_show.IsTimerActive && !ConfirmStopLiveTimer("Aprire un altro evento fermerà il timer in onda."))
            return;

        using var dialog = new OpenFileDialog
        {
            Title = "Carica evento Quinta",
            Filter = "Evento Quinta (*.json)|*.json|Tutti i file (*.*)|*.*",
            DefaultExt = "json",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        LoadEventFromPath(dialog.FileName);
    }

    private void LoadEventFromPath(string filePath)
    {
        TryLoadEventFile(
            filePath,
            "Impossibile caricare l'evento. Il file potrebbe essere danneggiato o non valido.",
            "Errore di caricamento",
            saveAfterLoad: true);
    }

    /// <summary>
    /// Single entry point for reading an event file (JSON or autosave):
    /// parse, validate, apply to the UI and report repaired problems.
    /// </summary>
    private bool TryLoadEventFile(string filePath, string errorMessage, string errorTitle, bool saveAfterLoad)
    {
        StageEvent loadedEvent;
        List<string> warnings;

        try
        {
            loadedEvent = StageEventFile.Load(filePath, out warnings);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                $"{errorMessage}\n\n{ex.Message}",
                errorTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return false;
        }

        ApplyEvent(loadedEvent);

        if (saveAfterLoad)
        {
            ScheduleAutosave();
            SaveLiveState();
        }
        else
        {
            ShowAutosaveStatusSaved();
        }

        if (warnings.Count > 0)
            ShowLoadWarnings(warnings);

        return true;
    }

    private void ShowLoadWarnings(IReadOnlyList<string> warnings)
    {
        const int maxShown = 10;
        string details = string.Join("\n", warnings.Take(maxShown).Select(w => "• " + w));
        if (warnings.Count > maxShown)
            details += $"\n… e altri {warnings.Count - maxShown} avvisi.";

        MessageBox.Show(this,
            $"L'evento è stato caricato, ma alcuni dati sono stati corretti:\n\n{details}",
            "Avvisi di caricamento",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }

    private void ApplyEvent(StageEvent loadedEvent)
    {
        _isLoadingEvent = true;
        try
        {
            var cued = _show.ApplyEvent(loadedEvent);

            SetAutoAdvanceSwitch(_show.Event.AutoAdvance);
            Text = $"Quinta — {_show.Event.Name}";
            RefreshRundownList(cued);
        }
        finally
        {
            _isLoadingEvent = false;
        }

        RefreshDisplay();
    }

    private void SetAutoAdvanceSwitch(bool enabled)
    {
        _autoAdvanceSwitch.Checked = enabled;
        _autoAdvanceSwitch.Text = enabled ? "ON" : "OFF";
        _autoAdvanceSwitch.BackColor = enabled ? AccentColor : ButtonColor;
    }

    private void CreateNewEvent(string name)
    {
        _isLoadingEvent = true;
        _show.NewEvent(name);
        SetAutoAdvanceSwitch(false);
        RefreshRundownList(null);
        Text = $"Quinta — {_show.Event.Name}";
        _isLoadingEvent = false;

        ScheduleAutosave();
        SaveLiveState();
        RefreshDisplay();
    }

    private static string MakeSafeFileName(string name)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars())
            name = name.Replace(invalid, '_');

        return name.Trim();
    }

    private void ScheduleAutosave()
    {
        if (_isLoadingEvent)
            return;

        // Persist immediately: the rundown is small, so there is no debounce.
        _autosaveStatusLabel.Text = "SAVING…";
        _autosaveStatusLabel.ForeColor = Color.Khaki;
        SaveAutosave();
    }

    private void SaveAutosave()
    {
        try
        {
            _storage.SaveAutosave(_show.Event);
            ShowAutosaveStatusSaved();
        }
        catch (Exception ex)
        {
            ReportSaveError("Impossibile eseguire il salvataggio automatico.", ex);
        }
    }

    /// <summary>
    /// Save errors must never block the operator during a live event: the
    /// status label turns red with the details in its tooltip, and a popup is
    /// shown at most once per session.
    /// </summary>
    private void ReportSaveError(string message, Exception ex)
    {
        _autosaveStatusLabel.Text = "SAVE ERROR";
        _autosaveStatusLabel.ForeColor = SaveErrorColor;
        _statusToolTip.SetToolTip(_autosaveStatusLabel, $"{message}\n{ex.Message}");

        if (_saveErrorPopupShown)
            return;

        _saveErrorPopupShown = true;
        string text = $"{message}\n\n{ex.Message}\n\nIl timer continua a funzionare. Eventuali altri errori di salvataggio " +
            "verranno segnalati solo dall'indicatore rosso SAVE ERROR in alto (passa il mouse per i dettagli).";

        // Deferred so the popup never interrupts the action that triggered the save.
        if (IsHandleCreated)
            BeginInvoke(() => MessageBox.Show(this, text, "Errore autosave", MessageBoxButtons.OK, MessageBoxIcon.Warning));
        else
            MessageBox.Show(text, "Errore autosave", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void ShowAutosaveStatusSaved()
    {
        _autosaveStatusLabel.Text = "SAVED";
        _autosaveStatusLabel.ForeColor = Color.LightGreen;
        _statusToolTip.SetToolTip(_autosaveStatusLabel, null);
    }

    private bool RestoreAutosave()
    {
        if (!_storage.AutosaveExists)
            return false;

        // Read before loading the event: loading cues the first item.
        var liveState = _storage.LoadLiveState();

        bool restored = TryLoadEventFile(
            _storage.AutosavePath,
            "Impossibile ripristinare l'autosave.",
            "Errore ripristino",
            saveAfterLoad: false);

        if (!restored)
        {
            _autosaveStatusLabel.Text = "RESTORE ERROR";
            _autosaveStatusLabel.ForeColor = Color.OrangeRed;
            return false;
        }

        if (liveState is not null)
            RestoreLiveState(liveState);

        return true;
    }

    private void RestoreLiveState(LiveState liveState)
    {
        var item = liveState.ItemId is Guid id
            ? _show.Event.Rundown.Find(candidate => candidate.Id == id)
            : null;

        if (item is null)
        {
            SaveLiveState();
            return;
        }

        var duration = liveState.Duration > TimeSpan.Zero ? liveState.Duration : item.Duration;

        switch (liveState.State)
        {
            case TimerRunState.Paused:
                ApplyLiveState(item, duration, liveState.Remaining, TimerRunState.Paused);
                break;

            case TimerRunState.Running:
            {
                var now = DateTime.UtcNow;
                var remaining = liveState.RemainingAt(now);
                var savedAtLocal = liveState.SavedAtUtc.ToLocalTime();

                var answer = MessageBox.Show(this,
                    $"Alla chiusura precedente era in onda \"{item.Title}\" con il timer in corso.\n\n" +
                    $"Ultimo salvataggio: {savedAtLocal:HH:mm:ss}\n" +
                    $"Tempo residuo ricalcolato: {TimerFormatter.Format(remaining, roundAwayFromZero: true)}\n\n" +
                    "Sì: riprendi con il timer in corso\n" +
                    "No: ripristina in pausa\n" +
                    "Annulla: non ripristinare (primo intervento, fermo)",
                    "Ripristino timer in onda",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (answer == DialogResult.Yes)
                    ApplyLiveState(item, duration, remaining, TimerRunState.Running);
                else if (answer == DialogResult.No)
                    ApplyLiveState(item, duration, remaining, TimerRunState.Paused);
                else
                    SaveLiveState();
                break;
            }

            default:
                RefreshRundownList(item);
                _show.Cue(item);
                break;
        }
    }

    private void ApplyLiveState(RundownItem item, TimeSpan duration, TimeSpan remaining, TimerRunState state)
    {
        _show.Restore(item, duration, remaining, state);
        RefreshRundownList(item);
    }

    private void SaveLiveState()
    {
        if (!_liveStateEnabled || _isLoadingEvent)
            return;

        try
        {
            _storage.SaveLiveState(_show.CaptureLiveState(DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            ReportSaveError("Impossibile salvare lo stato del timer in onda.", ex);
        }
    }

    /// <summary>
    /// The item on air or the timer state changed: refresh what shows it and
    /// persist the live state for crash recovery.
    /// </summary>
    private void OnShowChanged()
    {
        _currentInterventionLabel.Text = _show.LiveItem is RundownItem live
            ? DescribeItem(live)
            : "Nessun intervento in onda";
        _rundownList.Invalidate();
        SaveLiveState();
        RefreshDisplay();
    }

    private void DrawRundownItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _rundownList.Items.Count)
            return;

        // The row is composed off screen and copied in one go: no flicker while
        // resizing, and nothing of the previous drawing is left behind.
        using var buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds);
        DrawRundownRow(buffer.Graphics, e.Bounds, e.Index, (e.State & DrawItemState.Selected) != 0);
        buffer.Render(e.Graphics);
    }

    // The buffer of a row is shifted to the row's position: without this flag
    // TextRenderer ignores the shift and the text ends up outside the buffer.
    private const TextFormatFlags RowTextFlags = TextFormatFlags.PreserveGraphicsTranslateTransform;

    private float DisplayScale => DeviceDpi / 96f;

    private void DrawRundownRow(Graphics graphics, Rectangle bounds, int index, bool selected)
    {
        const TextFormatFlags textFlags = RowTextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        var item = (RundownItem)_rundownList.Items[index];
        bool current = _show.IsLive(item);
        float scale = DisplayScale;
        var rowBounds = RundownRowLayout.RowBounds(bounds, scale);

        graphics.Clear(_rundownList.BackColor);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var rowPath = CreateRoundedPath(rowBounds, LogicalToDeviceUnits(5)))
        using (var background = new SolidBrush(selected ? AccentColor : ElevatedSurfaceColor))
            graphics.FillPath(background, rowPath);

        if (current)
        {
            int inset = LogicalToDeviceUnits(5);
            using var marker = new SolidBrush(selected ? Color.White : SuccessColor);
            graphics.FillRectangle(marker, rowBounds.X, rowBounds.Y + inset,
                LogicalToDeviceUnits(3), rowBounds.Height - inset * 2);
        }

        DrawRowGoButton(graphics, RundownRowLayout.GoButtonBounds(bounds, scale), selected, index == _hoveredGoIndex);

        string title = string.IsNullOrWhiteSpace(item.Title) ? "Intervento senza titolo" : item.Title;
        bool hasSpeaker = !string.IsNullOrWhiteSpace(item.Speaker);

        using var titleFont = UiFont(10.5f, FontStyle.Bold);
        using var detailFont = UiFont(9.5f);
        using var timeFont = UiFont(9.5f, FontStyle.Bold);
        using var liveFont = UiFont(8f, FontStyle.Bold);

        var (titleRect, speakerRect) = RundownRowLayout.TextLines(bounds, hasSpeaker, scale);
        TextRenderer.DrawText(graphics, title, titleFont, titleRect, Color.White, textFlags);
        if (hasSpeaker)
        {
            TextRenderer.DrawText(graphics, item.Speaker, detailFont, speakerRect,
                selected ? Color.FromArgb(225, 235, 255) : MutedTextColor, textFlags);
        }

        var (durationRect, liveRect) = RundownRowLayout.RightColumnLines(bounds, current, scale);
        TextRenderer.DrawText(graphics, item.Duration.ToString(@"hh\:mm\:ss"), timeFont, durationRect,
            Color.White, textFlags | TextFormatFlags.Right);
        if (current)
        {
            TextRenderer.DrawText(graphics, "● IN ONDA", liveFont, liveRect,
                selected ? Color.White : SuccessColor, textFlags | TextFormatFlags.Right);
        }
    }

    private void DrawRowGoButton(Graphics graphics, Rectangle bounds, bool rowSelected, bool hovered)
    {
        // On a selected (accent) row the button turns white so it stays visible.
        Color fill = rowSelected ? Color.White : AccentColor;
        if (hovered)
            fill = rowSelected ? Color.FromArgb(225, 235, 255) : ControlPaint.Light(AccentColor, 0.25f);
        Color text = rowSelected ? AccentColor : Color.White;

        using (var path = CreateRoundedPath(bounds, LogicalToDeviceUnits(6)))
        using (var brush = new SolidBrush(fill))
            graphics.FillPath(brush, path);

        using var font = UiFont(10f, FontStyle.Bold);
        TextRenderer.DrawText(graphics, "GO", font, bounds, text,
            RowTextFlags | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    /// <summary>Index of the row whose GO button is under the mouse, or -1.</summary>
    private int GoButtonIndexAt(Point point)
    {
        int index = _rundownList.IndexFromPoint(point);
        if (index < 0 || index >= _rundownList.Items.Count)
            return -1;
        return RundownRowLayout.HitsGoButton(_rundownList.GetItemRectangle(index), point, DisplayScale) ? index : -1;
    }

    private void RundownListMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;

        int index = GoButtonIndexAt(e.Location);
        if (index < 0)
            return;

        // GO also selects the row, so EDIT/DELETE act on what just went on air.
        _rundownList.SelectedIndex = index;
        GoItem((RundownItem)_rundownList.Items[index]);
    }

    private void RundownListMouseMove(object? sender, MouseEventArgs e) =>
        SetHoveredGoIndex(GoButtonIndexAt(e.Location));

    private void SetHoveredGoIndex(int index)
    {
        if (index == _hoveredGoIndex)
            return;

        int previous = _hoveredGoIndex;
        _hoveredGoIndex = index;
        _rundownList.Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
        if (previous >= 0 && previous < _rundownList.Items.Count)
            _rundownList.Invalidate(_rundownList.GetItemRectangle(previous));
        if (index >= 0)
            _rundownList.Invalidate(_rundownList.GetItemRectangle(index));
    }

    private void AddIntervention()
    {
        var item = new RundownItem();
        using var form = new TimerSettingsForm(item);
        if (form.ShowDialog(this) != DialogResult.OK) return;

        _show.AddItem(item);
        RefreshRundownList(item);
        ScheduleAutosave();
    }

    private void EditIntervention()
    {
        if (_rundownList.SelectedItem is not RundownItem item)
        {
            MessageBox.Show(this, "Seleziona prima un intervento.", "Quinta",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var previousDuration = item.Duration;
        using var form = new TimerSettingsForm(item);
        if (form.ShowDialog(this) != DialogResult.OK) return;

        _rundownList.Refresh();

        // Title and speaker of the item on air update right away; the timer is
        // never stopped. A new duration applies at the next GO or RESET, or
        // immediately if the timer has not been started yet.
        if (_show.ApplyEdit(item, previousDuration) == LiveEditResult.DurationDeferred)
        {
            MessageBox.Show(this,
                "La nuova durata verrà applicata al prossimo GO o RESET.\n" +
                "Il timer in onda continua senza interruzioni.",
                "Quinta",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        ScheduleAutosave();
    }

    private void DeleteIntervention()
    {
        if (_rundownList.SelectedItem is not RundownItem item) return;

        bool isLive = _show.IsLive(item);
        string question = $"Eliminare \"{item.Title}\" dalla scaletta?";
        if (isLive)
            question += "\n\nATTENZIONE: è l'intervento in onda. Il timer verrà fermato e azzerato.";

        if (MessageBox.Show(this, question, "Elimina intervento",
                MessageBoxButtons.YesNo,
                isLive ? MessageBoxIcon.Warning : MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        int index = _rundownList.SelectedIndex;
        _show.RemoveItem(item);

        var nextSelection = index >= 0 && _show.Event.Rundown.Count > 0
            ? _show.Event.Rundown[Math.Min(index, _show.Event.Rundown.Count - 1)]
            : null;
        RefreshRundownList(nextSelection);
        if (nextSelection is not null)
            _show.CueIfIdle(nextSelection);

        RefreshDisplay();
        ScheduleAutosave();
    }

    private void MoveIntervention(int direction)
    {
        int index = _rundownList.SelectedIndex;
        if (!_show.MoveItem(index, direction))
            return;

        RefreshRundownList(_show.Event.Rundown[index + direction]);
        ScheduleAutosave();
    }

    private void RefreshRundownList(RundownItem? selectItem)
    {
        _rundownList.BeginUpdate();
        _rundownList.Items.Clear();
        foreach (var item in _show.Event.Rundown)
            _rundownList.Items.Add(item);
        _rundownList.EndUpdate();

        if (selectItem is not null)
            _rundownList.SelectedItem = selectItem;
        else if (_rundownList.Items.Count > 0)
            _rundownList.SelectedIndex = 0;
    }

    private static string DescribeItem(RundownItem item) =>
        item.Title + (string.IsNullOrWhiteSpace(item.Speaker) ? "" : $" — {item.Speaker}");

    /// <summary>
    /// GO on a row: loads the item into the engine and starts it. Replacing a
    /// running or paused timer always asks for confirmation.
    /// </summary>
    private void GoItem(RundownItem item)
    {
        if (_show.GoConfirmationQuestion(item) is string question)
        {
            if (MessageBox.Show(this, question, "Conferma GO",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
        }

        _show.Go(item);
    }

    // Single PLAY/PAUSE button. With nothing on air, PLAY behaves like GO on
    // the selected item.
    private void TogglePlayPause() => _show.TogglePlayPause(_rundownList.SelectedItem as RundownItem);

    // Reset restores the live item's current duration, so an edit made
    // while on air takes effect here.
    private void ResetTimer() => _show.Reset();

    private void AdjustMinutes(int minutes) => AdjustTime(TimeSpan.FromMinutes(minutes));

    private void AdjustTime(TimeSpan adjustment) => _show.AdjustTime(adjustment);

    private static Button MakeButton(
        string text,
        int width,
        int height,
        Action action,
        Color? backColor = null,
        string? toolTipText = null)
    {
        var button = CreateButton(text, width > 0 ? width : 100, height > 0 ? height : 38, backColor);
        button.Click += (_, _) => action();

        if (!string.IsNullOrWhiteSpace(toolTipText))
        {
            var toolTip = new ToolTip();
            toolTip.SetToolTip(button, toolTipText);
            button.Disposed += (_, _) => toolTip.Dispose();
        }

        return button;
    }

    private static TableLayoutPanel CreateAdjustmentRow(
        params (string Text, Action Action, string Tooltip)[] buttons)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = buttons.Length,
            RowCount = 1,
            BackColor = SurfaceColor,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        float columnWidth = 100f / buttons.Length;
        for (int i = 0; i < buttons.Length; i++)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, columnWidth));
            var button = MakeButton(buttons[i].Text, 0, 32, buttons[i].Action, ButtonColor, buttons[i].Tooltip);
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(2, 2, 2, 2);
            button.Font = UiFont(8.5f, FontStyle.Bold);
            row.Controls.Add(button, i, 0);
        }

        return row;
    }

    private void RefreshDisplay()
    {
        var snapshot = _show.GetSnapshot();
        _timeLabel.Text = TimerFormatter.Format(snapshot);
        _stateLabel.Text = snapshot.IsOvertime
            ? $"{snapshot.State} · OVERTIME"
            : $"{snapshot.Mode} · {snapshot.State}";
        _stateLabel.ForeColor = snapshot.IsOvertime ? Color.OrangeRed :
            snapshot.State == TimerRunState.Running ? SuccessColor : MutedTextColor;
        _timeLabel.ForeColor = snapshot.IsOvertime ? Color.OrangeRed : Color.White;
        _liveStatusLabel.Text = snapshot.IsOvertime ? "● OVERTIME" :
            snapshot.State == TimerRunState.Running ? "● LIVE" :
            snapshot.State == TimerRunState.Paused ? "● PAUSED" : "● READY";
        _liveStatusLabel.ForeColor = snapshot.IsOvertime ? DangerColor :
            snapshot.State == TimerRunState.Running ? SuccessColor : MutedTextColor;
        var progress = snapshot.Progress ?? 0d;
        _progressBar.Progress = Math.Clamp((int)(progress * 1000), 0, 1000);
        _progressBar.IsOvertime = snapshot.IsOvertime;
        UpdatePlayPauseButton(snapshot.State == TimerRunState.Running);
        _projectionForm?.UpdateProjection(snapshot, _show.LiveItem?.Title, _show.LiveItem?.Speaker);

        // Auto-advance starts the item after the one on air (not the selected
        // one); the selection follows it onto the new live item.
        if (_show.CheckCountdownCompletion(snapshot) is RundownItem advancedTo)
            _rundownList.SelectedItem = advancedTo;
    }

    private void UpdatePlayPauseButton(bool running)
    {
        if (_playPauseButton is null)
            return;

        string text = running ? "PAUSE" : "PLAY";
        if (_playPauseButton.Text == text)
            return;

        _playPauseButton.Text = text;
        _playPauseButton.BackColor = running ? ButtonColor : SuccessColor;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Reordering never touches the engine.
        if (keyData == (Keys.Control | Keys.Up) && _rundownList.SelectedIndex > 0)
        {
            MoveIntervention(-1);
            return true;
        }

        if (keyData == (Keys.Control | Keys.Down) &&
            _rundownList.SelectedIndex >= 0 &&
            _rundownList.SelectedIndex < _show.Event.Rundown.Count - 1)
        {
            MoveIntervention(1);
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void OpenProjection()
    {
        if (_projectionForm is null || _projectionForm.IsDisposed)
        {
            _projectionForm = new ProjectionForm();
            _projectionForm.FormClosed += (_, _) => _projectionForm = null;
            _projectionForm.UpdateProjection(_show.GetSnapshot(), _show.LiveItem?.Title, _show.LiveItem?.Speaker);
            _projectionForm.Show();
        }
        else
        {
            _projectionForm.UpdateProjection(_show.GetSnapshot(), _show.LiveItem?.Title, _show.LiveItem?.Speaker);
            _projectionForm.Activate();
        }
    }

    private bool ConfirmStopLiveTimer(string consequence)
    {
        string state = _show.State == TimerRunState.Running ? "in corso" : "in pausa";
        string subject = _show.LiveItem is RundownItem live ? $" su \"{live.Title}\"" : "";
        return MessageBox.Show(this,
            $"C'è un timer {state}{subject}.\n\n{consequence} Continuare?",
            "Quinta",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!e.Cancel &&
            e.CloseReason == CloseReason.UserClosing &&
            _show.IsTimerActive &&
            !ConfirmStopLiveTimer("Chiudendo Quinta il timer si fermerà."))
        {
            e.Cancel = true;
        }

        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (_projectionForm is not null && !_projectionForm.IsDisposed)
            _projectionForm.Close();

        _uiTimer.Stop();
        _uiTimer.Dispose();

        // Closing on purpose (already confirmed): keep the live item and its
        // remaining time, frozen in pause, so "Riprendi" brings it back.
        _show.Changed -= OnShowChanged;
        _show.Pause();
        SaveLiveState();
        _statusToolTip.Dispose();

        base.OnFormClosed(e);
    }
}
