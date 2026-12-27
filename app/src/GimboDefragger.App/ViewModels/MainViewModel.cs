using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboDefragger.App.Controls;
using GimboDefragger.App.Services;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.App.ViewModels;

/// <summary>Kennzahl-Kachel; <paramref name="Alert"/>: Wert rot hervorheben (hier ist etwas zu tun).</summary>
public sealed record StatRow(string Label, string Value, string? Hint = null, bool Alert = false);

/// <summary>Eintrag der Legende; im Lauf wird nur der Anteil gesetzt, sonst baut die Liste ihn neu und ein Tastaturfokus ginge verloren.</summary>
public sealed partial class LegendItem(ClusterKind kind, string name, string percent, string description) : ObservableObject
{
    public ClusterKind Kind { get; } = kind;
    public string Name { get; } = name;
    public string Description { get; } = description;
    [ObservableProperty] private string _percent = percent;

    public Brush Brush => Palette.BrushOf(Kind);

    /// <summary>Gruppe in der Legende: 0 Dateien, 1 System, 2 Platz.</summary>
    public int Group => Kind switch
    {
        ClusterKind.File or ClusterKind.Fragmented or ClusterKind.Large or ClusterKind.Optimized or ClusterKind.Boot => 0,
        ClusterKind.Free => 2,
        _ => 1,
    };
}

public sealed record FragmentedRow(string Name, string Folder, int Fragments, string Size)
{
    public string FragmentsText => L.T($"{Fragments} Teile", $"{Fragments} pieces");
}

public sealed record HealthRow(string Label, string Value, UiTone Tone = UiTone.Neutral, string Tip = "");

/// <summary>Ergebnis eines Durchgangs. Completed = 0: keine Danach-Aktion (nichts erledigt, gestoppt oder nur Leerlauf); LightOnly: nur einzelne Dateien, Prüfen oder TRIM.</summary>
public sealed record BatchOutcome(bool Automatic, int Completed, bool Stopped = false, bool IdleOnly = false, bool LightOnly = false,
    DateTime Started = default, AfterRunAction? AfterThisRun = null);

public sealed partial class MainViewModel : ObservableObject
{
    private readonly DispatcherTimer _tick;
    private readonly Dictionary<int, SemaphoreSlim> _diskGates = new();
    private int _cells = 4000;
    // Durchgang: offene Läufe werden gezählt; erst bei 0 ist er fertig (auch wenn ein Laufwerk zwischendurch neu einliest)
    private int _outstanding;
    private int _preparing;
    private bool _batchAutomatic;
    private bool _batchActive => _outstanding > 0;
    private int _batchTotal, _batchDone;
    // Art des Durchgangs (für die Danach-Aktion): nur Leerlauf-Automatik bzw. nur leichte Aufträge, Beginn, vom Nutzer gestoppt
    private bool _batchIdleOnly, _batchLightOnly, _userStopped;
    // nur fortgesetzte Läufe (nach Neustart oder später, z. B. beim Wiedereinstecken): keine Danach-Aktion zu beliebiger Zeit
    private bool _batchResumedOnly;
    // ein Auftrag mit --exit war dabei: Gimbo beendet sich danach, Berichtsfenster gingen gleich wieder zu
    private bool _batchQuiet;
    private DateTime _batchStarted;
    private readonly List<(DriveViewModel Drive, JobKind Job, RunReport? Report)> _batchResults = new();
    /// <summary>Vorbereitungen (Analyse vor der Pflege, Start-Layout, Rückfragen), die „Stoppen“ abbrechen kann; Drive = null gilt für alle.</summary>
    private readonly List<(CancellationTokenSource Cts, DriveViewModel? Drive)> _preps = new();
    /// <summary>Wird bei jedem „Alle stoppen“ erhöht.</summary>
    private int _stopGeneration;
    /// <summary>Laufwerk fehlte beim Abgleich, wurde aber übersprungen, weil es arbeitete: danach erneut abgleichen.</summary>
    private bool _resyncPending;
    private readonly HashSet<string> _vanished = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Laufwerke, die gerade automatisch (Zeitplan/Leerlauf) gepflegt werden.</summary>
    private readonly HashSet<DriveViewModel> _autoJobs = new();
    /// <summary>Von der Automatik pausiert (PC in Benutzung bzw. Akku); nur diese werden wieder fortgesetzt.</summary>
    private readonly HashSet<DriveViewModel> _autoPausedDrives = new(), _batteryPausedDrives = new();
    /// <summary>Während der Akku-Pause schon behandelt (pausiert oder vom Nutzer fortgesetzt): nicht erneut pausieren.</summary>
    private readonly HashSet<DriveViewModel> _batterySeen = new();
    private bool _autoPaused;

    public MainViewModel(AppSettings settings, bool demo)
    {
        Settings = settings;
        Demo = demo;
        _tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _tick.Tick += (_, _) => Tick();
        _tick.Start();
        // jede Änderung der Laufwerksliste (neu einlesen, eingesteckt, abgezogen): Anzahl und Auswahl neu melden
        Drives.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(DrivesCountText));
            RaiseChecked();
            RaiseSummary();
        };
        Legend.CollectionChanged += (_, _) => SyncLegendGroups();
        // Schwelle der Automatik geändert: Linie im Diagramm und Prognose nachziehen
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(AutoMinFragmentation)) return;
            OnPropertyChanged(nameof(FragThreshold));
            UpdateForecast();
            // Farben im Verlauf und Urteil hängen an der Grenze
            LoadHistory();
            SettingsChanged();
        };
        LoadDrives();
        LoadHistory();
    }

    public AppSettings Settings { get; }

    public bool Demo { get; }

    public bool IsAdmin { get; } = IsElevated();

    public bool CanWork => IsAdmin || Demo;

    public ObservableCollection<DriveViewModel> Drives { get; } = new();

    public ObservableCollection<StatRow> StatRows { get; } = new();

    public ObservableCollection<LegendItem> Legend { get; } = new();

    /// <summary>Legende in Gruppen (Dateien, System, Platz), folgt <see cref="Legend"/>.</summary>
    public ObservableCollection<LegendItem> LegendFiles { get; } = new();

    public ObservableCollection<LegendItem> LegendSystem { get; } = new();

    public ObservableCollection<LegendItem> LegendSpace { get; } = new();

    /// <summary>In der Legende festgehaltene Kategorie: die Karte hebt sie hervor (null = keine).</summary>
    [ObservableProperty] private ClusterKind? _legendPin;

    private void SyncLegendGroups()
    {
        static void Sync(ObservableCollection<LegendItem> target, List<LegendItem> items)
        {
            if (target.Count == items.Count && target.Select(i => i.Kind).SequenceEqual(items.Select(i => i.Kind)))
            {
                for (int i = 0; i < items.Count; i++)
                    if (target[i] != items[i]) target[i] = items[i];
                return;
            }
            target.Clear();
            foreach (var i in items) target.Add(i);
        }
        Sync(LegendFiles, Legend.Where(i => i.Group == 0).ToList());
        Sync(LegendSystem, Legend.Where(i => i.Group == 1).ToList());
        Sync(LegendSpace, Legend.Where(i => i.Group == 2).ToList());
    }

    public ObservableCollection<FragmentedRow> TopFragmented { get; } = new();

    public ObservableCollection<HealthRow> HealthRows { get; } = new();

    public event Action<ClusterMap?>? MapChanged;

    public event Action<Notice>? Notify;

    /// <summary>Wunsch, eine Seite zu zeigen ("drives", "schedule", "history", "settings").</summary>
    public event Action<string>? NavigateRequested;

    /// <summary>Alle Läufe eines Durchgangs sind fertig (für "danach" und Beenden nach Automatik).</summary>
    public event Action<BatchOutcome>? BatchFinished;

    [ObservableProperty] private DriveViewModel? _selected;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FragmentationPercent))]
    private double _fragmentation;
    [ObservableProperty] private string _fragmentationText = "–";
    [ObservableProperty] private string _fragmentationVerdict = "";
    [ObservableProperty] private UiTone _verdictTone = UiTone.Neutral;
    [ObservableProperty] private string _recommendation = "";
    [ObservableProperty] private string _mapInfo = "";
    [ObservableProperty] private bool _hasModel;

    /// <summary>Gewähltes Laufwerk ist noch nicht eingelesen und kann es werden: Karte zeigt den Knopf „Analysieren“.</summary>
    [ObservableProperty] private bool _analyzePrompt;
    [ObservableProperty] private string _statusLine = "";
    [ObservableProperty] private string _healthSummary = "";
    [ObservableProperty] private UiTone _healthTone = UiTone.Neutral;
    [ObservableProperty] private string _healthNote = "";
    [ObservableProperty] private bool _automaticRun;
    [ObservableProperty] private string _mapNote = "";
    [ObservableProperty] private bool _hasSmartDetails;

    /// <summary>Laufwerksliste: 0 kompakt, 1 normal, 2 ausführlich.</summary>
    public int DriveListMode
    {
        get => Math.Clamp(Settings.DriveListMode, 0, 2);
        set
        {
            if (Settings.DriveListMode == value) return;
            Settings.DriveListMode = Math.Clamp(value, 0, 2);
            Settings.Save();
            OnPropertyChanged();
        }
    }

    /// <summary>Aus einer Benachrichtigung: SMART-Werte dieses Laufwerks (gibt es nicht mehr: nichts).</summary>
    internal void ShowSmartOf(string letter)
    {
        if (Drives.FirstOrDefault(d => d.Letter == letter) is not { } d) return;
        Selected = d;
        // nicht hinter ein schon offenes Nebenfenster
        if (Application.Current.Windows.OfType<Views.SmartWindow>().Any()) return;
        ShowSmart();
    }

    [RelayCommand]
    private void ShowSmart()
    {
        if (Selected == null) return;
        var w = new Views.SmartWindow(Selected) { Owner = Application.Current.MainWindow };
        w.ShowDialog();
    }

    public bool SelectedAnalyzing => Selected?.State == DriveState.Analyzing;

    public int CheckedCount => Drives.Count(d => d.IsChecked);

    public string DrivesCountText => L.T($"{Drives.Count} {(Drives.Count == 1 ? "Laufwerk" : "Laufwerke")}", $"{Drives.Count} {(Drives.Count == 1 ? "drive" : "drives")}");

    public bool HasChecked => CheckedCount > 0;

    public double FragmentationPercent => Fragmentation * 100;

    public int RunningCount => Drives.Count(d => d.IsWorking && d.State != DriveState.Analyzing);

    /// <summary>Ein Durchgang läuft oder wird vorbereitet (auch während ein Laufwerk dafür neu eingelesen wird).</summary>
    public bool AnyRunning => _outstanding > 0 || _preparing > 0 || Drives.Any(d => d.IsRunning || d.State == DriveState.Queued);

    public bool AnyPaused => Drives.Any(d => d.State == DriveState.Paused);

    /// <summary>Alles melden, was an den angekreuzten Laufwerken hängt (Zähler, „Pflegen“, Kopf-Kästchen).</summary>
    private void RaiseChecked()
    {
        OnPropertyChanged(nameof(CheckedCount));
        OnPropertyChanged(nameof(HasChecked));
        OnPropertyChanged(nameof(AllChecked));
        OnPropertyChanged(nameof(MaintainCheckedLabel));
        OnPropertyChanged(nameof(AnalyzeCheckedLabel));
    }

    /// <summary>„Ausgewählte (2) pflegen“ unter der Liste (nur sichtbar, wenn etwas angekreuzt ist).</summary>
    public string MaintainCheckedLabel => L.T($"Ausgewählte ({CheckedCount}) pflegen", $"Maintain selected ({CheckedCount})");

    public string AnalyzeCheckedLabel => HasChecked ? L.T("Ausgewählte analysieren", "Analyse selected") : L.T("Alle analysieren", "Analyse all");

    public int FlaggedCount => Drives.Count(d => d.HealthStateValue is HealthState.Warning or HealthState.Bad);

    public bool HasFlagged => FlaggedCount > 0;

    public UiTone FlaggedTone => Drives.Any(d => d.HealthStateValue == HealthState.Bad) ? UiTone.Error : UiTone.Warn;

    /// <summary>„So 03:00“ (ab einer Woche mit Datum) bzw. „aus“.</summary>
    public string NextRunShort
    {
        get
        {
            if (!Settings.ScheduleEnabled) return L.T("aus", "off");
            var next = ScheduleCheck.NextOccurrence(Settings, DateTime.Now);
            return next.ToString(next < DateTime.Today.AddDays(7) ? "ddd HH:mm" : L.T("dd.MM. HH:mm", "MMM d, HH:mm"), L.Culture);
        }
    }

    public string NextRunTip => Settings.ScheduleEnabled
        ? L.T("Nächster Lauf nach Zeitplan: ", "Next scheduled run: ") + ScheduleCheck.NextOccurrence(Settings, DateTime.Now).ToString("f", L.Culture)
        : L.T("Zeitplan öffnen", "Open the schedule");

    private void RaiseSummary()
    {
        OnPropertyChanged(nameof(FlaggedCount));
        OnPropertyChanged(nameof(HasFlagged));
        OnPropertyChanged(nameof(FlaggedTone));
        OnPropertyChanged(nameof(NextRunShort));
        OnPropertyChanged(nameof(NextRunTip));
    }

    /// <summary>Klick auf „n auffällig“: das erste betroffene Laufwerk zeigen (bei mehreren reihum).</summary>
    [RelayCommand]
    private void ShowFlagged()
    {
        var flagged = Drives.Where(d => d.HealthStateValue is HealthState.Warning or HealthState.Bad).ToList();
        if (flagged.Count == 0) return;
        int i = Selected != null ? flagged.IndexOf(Selected) : -1;
        Selected = flagged[(i + 1) % flagged.Count];
        Navigate("drives"); // der Knopf steht auf jeder Seite
    }

    /// <summary>Was gerade läuft, vor <see cref="RunningText"/>; leer, wenn nichts arbeitet.</summary>
    public string RunTitle => AnyRunning ? L.T("Pflege", "Maintenance") : "";

    public string RunPercent => OverallProgress.ToString("P0", L.Culture);

    public string RunningText
    {
        get
        {
            int n = RunningCount;
            if (n == 0) return AfterWaiting ? L.T("Fertig, die Danach-Aktion wartet noch", "Done, the action afterwards is still waiting")
                : AnyRunning ? L.T("Laufwerke werden eingelesen", "Reading drives")
                : L.T("Bereit", "Ready");
            return AnyPaused && Drives.Where(d => d.IsRunning).All(d => d.State == DriveState.Paused)
                ? L.T("Pausiert", "Paused")
                : L.T($"{n} {(n == 1 ? "Laufwerk" : "Laufwerke")} in Arbeit", $"{n} {(n == 1 ? "drive" : "drives")} working");
        }
    }

    public bool? AllChecked
    {
        get
        {
            var ok = Drives.Where(d => d.Supported).ToList();
            if (ok.Count == 0 || ok.All(d => !d.IsChecked)) return false;
            return ok.All(d => d.IsChecked) ? true : null;
        }
        set
        {
            // das Kästchen kennt nur an/aus: aus dem Zwischenstand (einige angehakt) kommt „aus“, gemeint ist „alle an“
            bool on = value != false || AllChecked == null;
            foreach (var d in Drives.Where(d => d.Supported)) d.IsChecked = on;
            OnPropertyChanged();
        }
    }

    /// <summary>Kantenlänge der Kästchen (Klein 7, Mittel 10, Groß 15).</summary>
    public int BlockSize
    {
        get => Settings.BlockSize;
        set
        {
            if (Settings.BlockSize == value) return;
            Settings.BlockSize = value;
            Settings.Save();
            OnPropertyChanged();
        }
    }

    /// <summary>Probelauf: nur planen. Gleich speichern: ginge die Wahl bei einem harten Ende verloren, verschöbe der nächste Lauf wirklich.</summary>
    public bool DryRun
    {
        get => Settings.DryRun;
        set
        {
            if (Settings.DryRun == value) return;
            Settings.DryRun = value;
            Settings.Save();
            OnPropertyChanged();
        }
    }

    public MapStyle MapStyleValue
    {
        get => (MapStyle)Math.Clamp(Settings.MapStyle, 0, 4);
        set
        {
            if (Settings.MapStyle == (int)value) return;
            Settings.MapStyle = (int)value;
            Settings.Save();
            OnPropertyChanged();
        }
    }

    public int MapStyleIndex
    {
        get => (int)MapStyleValue;
        set => MapStyleValue = (MapStyle)Math.Clamp(value, 0, 4);
    }

    /// <summary>Kartenfarben: 0 Standard, 1 farbenblind-freundlich.</summary>
    public int MapColorsIndex
    {
        get => Settings.ColorBlindMap ? 1 : 0;
        set
        {
            bool on = value == 1;
            if (Settings.ColorBlindMap == on) return;
            Settings.ColorBlindMap = on;
            Palette.ColorBlind = on;
            Settings.Save();
            OnPropertyChanged();
            ThemeChanged();
            PaletteChanged?.Invoke();
        }
    }

    /// <summary>Die Kartenfarben wurden umgestellt: Karte neu zeichnen.</summary>
    public event Action? PaletteChanged;

    public bool PrimaryIsTrim => Selected?.CanTrim == true;

    public bool CanStartSelected => Selected is { Supported: true, IsWorking: false } && CanWork;

    public bool SelectedRunning => Selected?.IsRunning == true;

    public string SelectedTitle => Selected == null ? "" : Selected.Name;

    private static bool IsElevated()
    {
        try
        {
            using var id = System.Security.Principal.WindowsIdentity.GetCurrent();
            return new System.Security.Principal.WindowsPrincipal(id).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    private SemaphoreSlim GateFor(DriveViewModel d)
    {
        // Unbekannte Platte: je Laufwerk eigenes Tor (lieber parallel als gar nicht)
        int key = d.Info.DiskNumber >= 0 ? d.Info.DiskNumber : 1000 + d.Letter[0];
        lock (_diskGates)
        {
            if (!_diskGates.TryGetValue(key, out var g)) _diskGates[key] = g = new SemaphoreSlim(1, 1);
            return g;
        }
    }

    private void LoadDrives(List<VolumeInfo>? infos = null)
    {
        var reportDrive = ReportDrive?.Letter;
        foreach (var d in Drives) d.PropertyChanged -= OnDriveChanged;
        Drives.Clear();
        _syncGeneration++; // ein noch laufender Abgleich käme mit älteren Angaben
        if (Demo)
        {
            foreach (var d in DemoDrives()) Drives.Add(d);
        }
        else
        {
            foreach (var info in infos ?? DriveProbe.ListDrives())
            {
                // mit den jeweils aktuellen Angaben öffnen (Schreibschutz kann sich ändern, ohne dass das Laufwerk verschwindet)
                DriveViewModel d = null!;
                d = new DriveViewModel(info, () => new WindowsVolume(d.Info), false);
                Drives.Add(d);
            }
        }
        foreach (var d in Drives)
        {
            d.PropertyChanged += OnDriveChanged;
            _ = d.LoadHealthAsync();
        }
        Selected = Drives.FirstOrDefault(d => d.Letter.Equals(Settings.LastDrive, StringComparison.OrdinalIgnoreCase))
            ?? Drives.FirstOrDefault(d => d.IsHdd && d.Supported)
            ?? Drives.FirstOrDefault(d => d.Supported)
            ?? Drives.FirstOrDefault();
        KeepReportDrive(reportDrive);
        ApplyKnown();
        // Analyse nur auf Wunsch beim Start (Einstellung), sonst erst auf Knopfdruck: schont schlafende Platten und den Windows-Start
        if (CanWork && Settings.AnalyzeOnStart) _ = AnalyzeMissingAsync();
    }

    /// <summary>Letzten bekannten Stand aus den Einstellungen an die Laufwerke hängen (nur wenn die Größe noch passt).</summary>
    public void ApplyKnown()
    {
        foreach (var d in Drives)
            d.Known = Settings.Known.TryGetValue(d.Letter, out var k) && k.TotalBytes == d.Info.TotalBytes ? k : null;
        if (Selected is { Model: null }) RefreshStats(full: true);
    }

    /// <summary>Stand nach einer Analyse oder einem Lauf merken (nicht im Demomodus, sonst landen Demo-Laufwerke in den echten Einstellungen).</summary>
    private void RememberStats(DriveViewModel d)
    {
        if (Demo || d.Stats is not { } s || !d.Supported || d.IsWorking) return;
        // Fragmentierung unbekannt (gesperrt, Windows lieferte keinen Wert): nicht als 0 % merken
        if (d.FragUnknown) return;
        // nichts neu gemessen (Prüfen, Speicher freigeben, Lauf ohne Analyse): nicht erneut mit der Zeit von jetzt eintragen
        if (ReferenceEquals(s, d.RememberedStats)) return;
        d.RememberedStats = s;
        var old = Settings.Known.GetValueOrDefault(d.Letter);
        if (old != null && Math.Abs(old.Fragmentation - s.Fragmentation) < 0.0005 && old.Actionable is { } a && Math.Abs(a - s.ActionableFragmentation) < 0.0005
            && old.TotalBytes == d.Info.TotalBytes
            && DateTime.Now - old.Time < TimeSpan.FromHours(1)) return;
        var k = new KnownDrive(s.Fragmentation, DateTime.Now, d.Info.TotalBytes, s.ActionableFragmentation);
        Settings.Known[d.Letter] = k;
        d.Known = k;
        Settings.Save();
        // den Stand direkt nach einem Lauf schreibt StartBatchAsync als Lauf-Punkt, nicht doppelt als Analyse-Punkt
        if (!d.FinishingRun) FragHistory.Add(FragHistory.KeyOf(d.Letter, d.Info.TotalBytes), new FragPoint(k.Time, s.Fragmentation, false, s.ActionableFragmentation));
        if (d == Selected) RefreshFragChart();
    }

    [ObservableProperty] private IReadOnlyList<FragPoint> _fragPoints = [];
    [ObservableProperty] private string _forecastText = "";

    /// <summary>Schwelle der Automatik in Prozent (Linie im Diagramm).</summary>
    public double FragThreshold => Settings.AutoMinFragmentation;

    public void RefreshFragChart()
    {
        var d = Selected;
        if (d == null || !d.Supported) { FragPoints = []; ForecastText = ""; return; }
        var pts = Demo ? DemoFragPoints(d) : FragHistory.Load(FragHistory.KeyOf(d.Letter, d.Info.TotalBytes));
        FragPoints = pts;
        UpdateForecast();
    }

    /// <summary>Prognose aus den vorhandenen Messpunkten mit der aktuellen Schwelle (ohne den Verlauf neu zu laden).</summary>
    private void UpdateForecast()
    {
        if (Selected is not { Supported: true }) { ForecastText = ""; return; }
        var pts = FragPoints as List<FragPoint> ?? FragPoints.ToList();
        var f = FragHistory.Forecast(pts, Settings.AutoMinFragmentation);
        ForecastText = pts.Count == 0
            ? L.T("Entsteht mit jeder Analyse und jedem Lauf.", "Builds up with every analysis and run.")
            : f?.Text ?? L.T("Noch zu wenige Messpunkte für eine Vorhersage (mindestens zwei Tage).", "Too few samples for a forecast yet (at least two days).");
    }

    private static List<FragPoint> DemoFragPoints(DriveViewModel d)
    {
        if (d.IsSsd) return [];
        var rnd = new Random(d.Letter[0]);
        var list = new List<FragPoint>();
        double f = 0.004;
        var start = DateTime.Today.AddDays(-62);
        double rate = d.Letter == "D:" ? 0.0042 : 0.0016;
        for (int day = 0; day <= 62; day += 3 + rnd.Next(3))
        {
            f += rate * 3 * (0.6 + rnd.NextDouble() * 0.8);
            list.Add(new FragPoint(start.AddDays(day).AddHours(9), f));
            if (day is >= 28 and <= 32 && list.Count(p => p.AfterRun) == 0)
            {
                f = 0.003;
                list.Add(new FragPoint(start.AddDays(day).AddHours(11), f, true));
            }
        }
        // Ende auf den Wert der Analyse bringen, damit Diagramm und Anzeige zusammenpassen
        if (d.Stats is { } st && list.Count > 0 && list[^1].Fragmentation > 0)
        {
            int run = list.FindLastIndex(p => p.AfterRun);
            double k = st.Fragmentation / list[^1].Fragmentation;
            for (int i = run + 1; i < list.Count; i++) list[i] = list[i] with { Fragmentation = 0.003 + (list[i].Fragmentation - 0.003) * k };
        }
        return list;
    }

    private Task AnalyzeMissingAsync() => AnalyzeLettersAsync(Drives.Select(d => d.Letter).ToHashSet());

    /// <summary>Verschiedene Platten gleichzeitig einlesen, Partitionen derselben Platte nacheinander (sonst springt der HDD-Lesekopf hin und her).</summary>
    private Task AnalyzeAllAsync(IEnumerable<DriveViewModel> list)
    {
        int gen = _stopGeneration;
        return Task.WhenAll(list.GroupBy(GateFor).Select(async g =>
        {
            foreach (var d in g)
            {
                // eine Analyse auf derselben Platte aus einem anderen Aufruf (zweiter Klick, Startanalyse) erst abwarten
                while (gen == _stopGeneration && !ShuttingDown && Drives.Any(o => o != d && o.State == DriveState.Analyzing && GateFor(o) == g.Key))
                    await Task.Delay(250);
                if (gen != _stopGeneration || ShuttingDown) break; // „Alle stoppen“ oder Beenden: keine weitere Partition
                await d.AnalyzeAsync(Settings);
            }
        }));
    }

    private static IEnumerable<DriveViewModel> DemoDrives()
    {
        var specs = new[]
        {
            // 64-KB-Cluster: mit überschaubar vielen Clustern realistische Größen
            new SimDemo.Options { Root = @"C:\", Label = L.T("System", "System"), Media = MediaKind.Ssd, Model = "Demo NVMe SSD", Bus = "NVMe", ClusterSize = 65536, TotalClusters = 1_900_000, Files = 9000, Fill = 0.55, Churn = 0.15, Seed = 4 },
            new SimDemo.Options { Root = @"D:\", Label = L.T("Daten", "Data"), Media = MediaKind.Hdd, Model = "Demo HDD 7200", Bus = "SATA", ClusterSize = 65536, TotalClusters = 3_800_000, Files = 14000, Fill = 0.64, Churn = 0.28, Seed = 7, LargeShare = 0.012 },
            new SimDemo.Options { Root = @"E:\", Label = L.T("Archiv", "Archive"), Media = MediaKind.Hdd, Model = "Demo HDD 5400 Portable USB 3.0", Bus = "USB", ClusterSize = 65536, TotalClusters = 2_400_000, Files = 6000, Fill = 0.78, Churn = 0.12, Seed = 21, LargeShare = 0.01 },
            new SimDemo.Options { Root = @"F:\", Label = L.T("Spiele", "Games"), Media = MediaKind.Hdd, Model = "Demo HDD 7200", Bus = "SATA", ClusterSize = 65536, TotalClusters = 1_600_000, Files = 7000, Fill = 0.5, Churn = 0.2, Seed = 33 },
        };
        int disk = 0;
        foreach (var o in specs)
        {
            var vol = SimDemo.Create(o);
            vol.BytesPerSecond = 900L * 1024 * 1024;
            var info = vol.Info with { IsSystem = o.Root == @"C:\", DiskNumber = disk++ };
            yield return new DriveViewModel(info, () => vol, true);
        }
    }

    private void OnDriveChanged(object? sender, PropertyChangedEventArgs e)
    {
        var d = (DriveViewModel)sender!;
        switch (e.PropertyName)
        {
            case nameof(DriveViewModel.IsChecked):
                RaiseChecked();
                break;
            case nameof(DriveViewModel.State):
                OnPropertyChanged(nameof(AnyRunning));
                RaiseAfterBar();
                OnPropertyChanged(nameof(AnyPaused));
                RaisePauseAll();
                if (d == Selected)
                {
                    OnPropertyChanged(nameof(CanStartSelected));
                    OnPropertyChanged(nameof(SelectedRunning));
                    OnPropertyChanged(nameof(SelectedAnalyzing));
                    if (d.Model == null) RefreshStats(full: true);
                }
                RememberStats(d);
                // ein Laufwerk fehlte beim letzten Abgleich, wurde aber wegen der Arbeit übersprungen: jetzt nachholen
                if (_resyncPending && !d.IsWorking)
                {
                    _resyncPending = false;
                    Later(SyncDrives);
                }
                break;
            case nameof(DriveViewModel.CanPause):
                RaisePauseAll();
                break;
            case nameof(DriveViewModel.Stats):
                RememberStats(d);
                if (d == Selected && d.Blocked) RefreshSelected();
                break;
            case nameof(DriveViewModel.Model) when d == Selected:
                RefreshSelected();
                UpdateShadowNote();
                break;
            case nameof(DriveViewModel.Health):
                RaiseSummary();
                OnHealthLoaded(d);
                if (d == Selected) RefreshHealth();
                break;
            case nameof(DriveViewModel.Trend) when d == Selected:
                RefreshHealth();
                break;
            case nameof(DriveViewModel.Shadows) when d == Selected:
                UpdateShadowNote();
                break;
        }
    }

    /// <summary>Anteil, den kein Lauf verbessern kann (Laufwerksseite, Verlauf, Bericht); null = keiner der Rede wert.</summary>
    public static string? FixedShare(double total, double actionable) => total - actionable >= 0.001
        ? L.T($"davon {Fmt.Percent(total - actionable)} ausgeschlossen, gesperrt oder komprimiert", $"of which {Fmt.Percent(total - actionable)} excluded, locked or compressed")
        : null;

    /// <summary>Stufe für Farbe und Urteil in App, Verlauf und Bericht (0 gut, 1 leicht, 2 stark); „gut“ nie über der Grenze der Automatik, 0 % immer gut.</summary>
    public static int FragLevel(double fragmentation, double limitPercent) =>
        fragmentation <= 0 || fragmentation < Math.Min(0.02, limitPercent / 100) ? 0 : fragmentation < 0.08 ? 1 : 2;

    /// <summary>Einstellungen wurden außerhalb der Seiten geändert (z. B. im Menü des Infobereichs): Bindungen neu lesen.</summary>
    public void RefreshSettings()
    {
        OnPropertyChanged(nameof(Settings));
        OnPropertyChanged(nameof(DryRun));
        OnPropertyChanged(nameof(StartWithWindows));
    }

    /// <summary>Einstellungen wurden geändert (Schalter, Regeln je Laufwerk): Hinweise, die davon abhängen, neu berechnen.</summary>
    public void SettingsChanged()
    {
        UpdateShadowNote();
        OnPropertyChanged(nameof(NextRunShort));
        OnPropertyChanged(nameof(NextRunTip));
        // Empfehlung hängt an Schonmodus und Lücken schließen
        if (Selected is { Model: not null, Blocked: false, Stats: { } s } d) SetVerdict(d, s);
        RefreshResumeTask();
    }

    /// <summary>Autostart oder „Nach einem Neustart weitermachen“ im Lauf umgeschaltet: die Aufgabe „Fortsetzen“ nachziehen (laufende Läufe stehen schon in Pending; AnyRunning zählt auch die Analyse vor der Pflege mit).</summary>
    public void RefreshResumeTask() => SetResumeTask(Settings.Pending.Count > 0);

    /// <summary>Wachstum der Wiederherstellungspunkte durch einen Lauf; null: keine Punkte, keine Analyse oder kein Verschieben.</summary>
    private (long Bytes, GrowthBound Bound)? Growth(DriveViewModel d, JobKind job)
    {
        if (d.Shadows is not { Any: true } || d.Model is not { } m || d.Blocked) return null;
        if (job is not (JobKind.Defragment or JobKind.Optimize or JobKind.BootOptimize or JobKind.Consolidate)) return null;
        return ShadowCopies.Estimate(m, Settings.ForDrive(d.Letter, d.Gentle(Settings, job)), job);
    }

    private static string BoundText(GrowthBound b) => b switch
    {
        GrowthBound.AtLeast => L.T("mindestens", "at least"),
        GrowthBound.AtMost => L.T("bis zu", "up to"),
        _ => L.T("etwa", "about"),
    };

    /// <summary>Kurzfassung für die Zeile in der rechten Spalte (die ganze Erklärung steht in <see cref="ShadowTip"/>).</summary>
    [ObservableProperty] private string _shadowShort = "";

    /// <summary>Info; Warnung, wenn ein Lauf ältere Wiederherstellungspunkte verdrängen würde.</summary>
    [ObservableProperty] private UiTone _shadowTone = UiTone.Info;

    [ObservableProperty] private string _shadowTip = "";

    private static string BoundSign(GrowthBound b) => b switch
    {
        GrowthBound.AtLeast => "≥ ",
        GrowthBound.AtMost => "≤ ",
        _ => "~",
    };

    private void UpdateShadowNote()
    {
        static string Nb(long v) => Fmt.Bytes(v).Replace(' ', ' '); // Zahl und Einheit nicht trennen
        var d = Selected;
        if (d is not { Shadows: { Any: true } sh })
        {
            ShadowShort = "";
            ShadowTip = "";
            ShadowTone = UiTone.Info;
            return;
        }
        string head = sh.Text.Replace(Fmt.Bytes(sh.UsedBytes), Nb(sh.UsedBytes));
        var parts = new List<string> { head };
        var brief = new List<string> { head };
        var tone = UiTone.Info;
        if (d.IsSsd)
        {
            parts.Add(L.T("TRIM lässt sie unberührt", "TRIM leaves them alone"));
            if (Growth(d, JobKind.Defragment) is { Bytes: > 0 } g)
            {
                parts.Add(L.T($"Defragmentieren lässt sie um {BoundText(g.Bound)} {Nb(g.Bytes)} wachsen", $"defragmenting grows them by {BoundText(g.Bound)} {Nb(g.Bytes)}"));
                brief.Add(L.T($"Defragmentieren +{BoundSign(g.Bound)}{Nb(g.Bytes)}", $"defragmenting +{BoundSign(g.Bound)}{Nb(g.Bytes)}"));
            }
        }
        else
        {
            bool gentle = d.Gentle(Settings, JobKind.Optimize);
            if (gentle)
            {
                parts.Add(L.T("Optimieren fügt nur zersplitterte Dateien zusammen und sortiert nichts um", "optimizing only joins fragmented files and rearranges nothing"));
                brief.Add(L.T("schonend", "gentle"));
            }
            if (Growth(d, JobKind.Optimize) is { } g)
            {
                parts.Add(L.T($"sie wachsen dabei um {BoundText(g.Bound)} {Nb(g.Bytes)}", $"they grow by {BoundText(g.Bound)} {Nb(g.Bytes)}"));
                brief.Add(L.T($"wachsen um {BoundSign(g.Bound)}{Nb(g.Bytes)}", $"grow by {BoundSign(g.Bound)}{Nb(g.Bytes)}"));
                if (sh.Room is { } room && g.Bytes > room)
                {
                    parts.Add(L.T($"nur noch {Nb(room)} Platz, ältere Punkte gehen verloren", $"only {Nb(room)} room left, older points will be lost"));
                    brief.Add(L.T("ältere gehen verloren", "older ones get lost"));
                    tone = UiTone.Warn;
                }
            }
            else if (!gentle)
            {
                parts.Add(L.T("Optimieren kann ältere davon verdrängen", "optimizing may push out older ones"));
                brief.Add(L.T("können verdrängt werden", "may be pushed out"));
            }
        }
        ShadowShort = string.Join(" · ", brief);
        ShadowTone = tone;
        ShadowTip = string.Join(" · ", parts) + "\n\n" + ShadowInfo.Why;
    }

    /// <summary>SMART gelesen: Messpunkt speichern, Verlauf zeigen und bei Verschlechterung warnen.</summary>
    private void OnHealthLoaded(DriveViewModel d)
    {
        if (d.Health is not { } h) return;
        if (Demo)
        {
            d.Trend = d.Letter == "E:"
                ? new HealthTrend(DateTime.Today.AddDays(-41), 12, [new HealthChange(L.T("Neu zugewiesene Sektoren", "Reallocated sectors"), 0, 8, false, true), new HealthChange(L.T("Schwebende Sektoren", "Pending sectors"), 0, 3, false, true)])
                : new HealthTrend(DateTime.Today.AddDays(-41), 12, d.Letter == "C:" ? [new HealthChange(L.T("Über Warntemperatur", "Above warning temperature"), 6, 14, true, false)] : []);
            return;
        }
        if (h.State == HealthState.Unknown && !h.HasDetails) return;
        string key = HealthHistory.KeyOf(h, d.Info.Model, d.Info.DiskNumber);
        var changes = HealthHistory.Record(key, h);
        var trend = HealthHistory.Trend(HealthHistory.Load(key));
        // alle Laufwerke derselben Platte zeigen denselben Verlauf
        foreach (var other in Drives.Where(o => o.Info.DiskNumber == d.Info.DiskNumber && d.Info.DiskNumber >= 0)) other.Trend = trend;
        d.Trend = trend;
        // ohne Seriennummer ist die Zuordnung zur Platte unsicher (baugleiche Platten): nur den Verlauf zeigen, nicht warnen
        if (HealthHistory.IsFallbackKey(key)) return;
        if (changes.Count == 0 || !Settings.HealthTrendWarnings) return;
        bool heatOnly = changes.All(c => c.Heat);
        bool critical = changes.Any(c => c.Critical);
        string title = heatOnly
            ? L.T($"{d.Name}: Die SSD war zu warm", $"{d.Name}: the SSD ran too hot")
            : L.T($"{d.Name}: SMART-Werte verschlechtert", $"{d.Name}: SMART values got worse");
        string text = string.Join("\n", changes.Select(c => c.Text))
            + (heatOnly
                ? L.T("\nBesser kühlen (Kühlkörper, Luftstrom), sonst drosselt die SSD und altert schneller.", "\nImprove cooling (heatsink, airflow), otherwise the SSD throttles and ages faster.")
                : L.T("\nBitte wichtige Daten sichern.", "\nPlease back up important data.")
                  // die Rückfrage gibt es nur mit „Gesundheit (SMART) prüfen“
                  + (Settings.CheckHealthFirst ? L.T(" Gimbo fragt vor dem Optimieren nach.", " Gimbo asks before optimizing.") : ""));
        Notify?.Invoke(new Notice(critical ? NoticeKind.Warning : NoticeKind.Info, title, text)
        {
            Extra = (L.T("SMART-Werte", "SMART values"), Services.Notifier.ActionSmart + d.Letter),
        });
    }

    partial void OnSelectedChanged(DriveViewModel? value)
    {
        if (value != null) Settings.LastDrive = value.Letter;
        LegendPin = null;
        OnPropertyChanged(nameof(PrimaryIsTrim));
        OnPropertyChanged(nameof(CanStartSelected));
        OnPropertyChanged(nameof(SelectedRunning));
        OnPropertyChanged(nameof(SelectedTitle));
        OnPropertyChanged(nameof(SelectedAnalyzing));
        RefreshSelected();
        UpdateShadowNote();
        RefreshFragChart();
    }

    public ClusterMap? RequestMap(int cells)
    {
        _cells = Math.Max(1, cells);
        var m = Selected?.Model;
        if (m == null) return null;
        // die Karte des Modells wird bei jedem Umzug nachgeführt: bei gleicher Kästchenzahl weiterverwenden (z. B. Seitenwechsel)
        var map = m.Map is { } live && live.Cells == _cells ? live : m.BuildMap(_cells);
        UpdateMapInfo(map);
        return map;
    }

    private void UpdateMapInfo(ClusterMap? map)
    {
        if (map == null || Selected == null) { MapInfo = ""; return; }
        long bytes = map.PerCell * Selected.Info.ClusterSize;
        MapInfo = L.T($" · {Fmt.Number(map.Cells)} Kästchen, je {Fmt.Bytes(bytes)}", $" · {Fmt.Number(map.Cells)} blocks, {Fmt.Bytes(bytes)} each");
    }

    /// <summary>Karte und Kennzahlen des gewählten Laufwerks neu aufbauen.</summary>
    public void RefreshSelected()
    {
        var model = Selected?.Model;
        HasModel = model != null;
        MapNote = model?.Note ?? "";
        ClusterMap? map = model?.BuildMap(_cells);
        UpdateMapInfo(map);
        MapChanged?.Invoke(map);
        RefreshStats(full: true);
        RefreshHealth();
    }

    private void RefreshStats(bool full)
    {
        var d = Selected;
        var model = d?.Model;
        AnalyzePrompt = d is { Model: null, Supported: true, IsWorking: false, Blocked: false } && d.State != DriveState.Failed && CanWork;
        if (d is { Blocked: true, Stats: { } bs })
        {
            StatRows.Clear();
            Legend.Clear();
            TopFragmented.Clear();
            SetVerdict(d, bs);
            StatRows.Add(new StatRow(L.T("Frei", "Free"), Fmt.Bytes(d.Info.FreeBytes), Fmt.Percent((double)d.Info.FreeBytes / Math.Max(1, d.Info.TotalBytes), 0)));
            StatRows.Add(new StatRow(L.T("Belegt", "Used"), Fmt.Bytes(d.Info.UsedBytes)));
            StatRows.Add(new StatRow(L.T("Analyse", "Analysis"), "Windows", L.T("Laufwerk gesperrt", "drive locked")));
            FragmentationVerdict = d.BlockedText;
            VerdictTone = UiTone.Info;
            return;
        }
        if (d == null || model == null)
        {
            StatRows.Clear();
            Legend.Clear();
            TopFragmented.Clear();
            Fragmentation = 0;
            FragmentationText = "–";
            VerdictTone = UiTone.Neutral;
            FragmentationVerdict = d == null ? "" : !d.Supported
                ? L.T($"{d.Info.FileSystem} wird nicht unterstützt", $"{d.Info.FileSystem} is not supported")
                : !CanWork ? L.T("Administratorrechte nötig", "Administrator rights needed")
                : d.State == DriveState.Failed ? L.T("Analyse nicht möglich", "Analysis not possible")
                : d.State == DriveState.Analyzing ? L.T("Wird analysiert …", "Analysing …")
                : L.T("Noch nicht analysiert", "Not analysed yet");
            Recommendation = d?.Known is { } k && d.State != DriveState.Analyzing
                ? L.T($"Zuletzt {Fmt.Percent(k.Fragmentation)} fragmentiert ({DriveViewModel.KnownDate(k)})",
                      $"Last {Fmt.Percent(k.Fragmentation)} fragmented ({DriveViewModel.KnownDate(k)})")
                : "";
            return;
        }
        var s = model.ComputeStats();
        d.Stats = s;
        SetVerdict(d, s);

        var rows = new List<StatRow>
        {
            new(L.T("Dateien", "Files"), Fmt.Number(s.Files), L.T($"{Fmt.Number(s.Folders)} Ordner", s.Folders == 1 ? "1 folder" : $"{Fmt.Number(s.Folders)} folders")),
            new(L.T("Fragmentiert", "Fragmented"), Fmt.Number(s.FragmentedFiles), Fmt.Bytes(s.Bytes(s.FragmentedClusters)), VerdictTone == UiTone.Error),
            new(L.T("Überzählig", "Extra pieces"), Fmt.Number(s.ExcessFragments), L.T("Teile", "pieces")),
            new(L.T("Frei", "Free"), Fmt.Bytes(s.Bytes(s.FreeClusters)), Fmt.Percent((double)s.FreeClusters / Math.Max(1, model.TotalClusters), 0)),
            new(L.T("Freie Lücken", "Free gaps"), Fmt.Number(s.FreeGaps), L.T($"max. {Fmt.Bytes(s.Bytes(s.LargestGap))}", $"max. {Fmt.Bytes(s.Bytes(s.LargestGap))}")),
            new("MFT", Fmt.Bytes(s.Bytes(s.MftClusters)), MftHint(model)),
        };
        if (StatRows.Count == rows.Count)
        {
            for (int i = 0; i < rows.Count; i++) if (StatRows[i] != rows[i]) StatRows[i] = rows[i];
        }
        else
        {
            StatRows.Clear();
            foreach (var r in rows) StatRows.Add(r);
        }
        UpdateLegend(model);
        if (!full) return;
        TopFragmented.Clear();
        foreach (var f in model.MostFragmented(60))
        {
            string path = model.PathOf(f);
            TopFragmented.Add(new FragmentedRow(f.Name, Path.GetDirectoryName(path) ?? "", f.Fragments, Fmt.Bytes(f.Size > 0 ? f.Size : f.Clusters * s.ClusterSize)));
        }
    }

    private void SetVerdict(DriveViewModel d, VolumeStats s)
    {
        if (d.FragUnknown)
        {
            // gesperrt und ohne Wert von Windows: nicht „0 %, alles in Ordnung“ melden
            Fragmentation = 0;
            FragmentationText = "–";
            FragmentationVerdict = L.T("Fragmentierung unbekannt", "Fragmentation unknown");
            VerdictTone = UiTone.Neutral;
            Recommendation = "";
            return;
        }
        Fragmentation = s.Fragmentation;
        FragmentationText = Fmt.Percent(s.Fragmentation);
        // Urteil und Empfehlung nach dem Anteil, den ein Lauf auch verbessern kann (ohne Ausgeschlossenes, Gesperrtes, Komprimiertes)
        double act = s.ActionableFragmentation;
        string fixedNote = FixedShare(s.Fragmentation, act) is { } note ? $" ({note})" : "";
        if (d.IsSsd)
        {
            (FragmentationVerdict, VerdictTone) = act < 0.02
                ? (L.T("Bestens in Ordnung", "In great shape"), UiTone.Ok)
                : (L.T("Für eine SSD unkritisch", "No issue for an SSD"), UiTone.Info);
            Recommendation = L.T("TRIM hält die SSD schnell. Defragmentiert werden nur sehr zersplitterte Dateien.", "TRIM keeps the SSD fast. Only heavily split files get defragmented.");
            return;
        }
        double limit = Settings.AutoMinFragmentation / 100;
        int level = FragLevel(act, Settings.AutoMinFragmentation);
        (FragmentationVerdict, VerdictTone) = level switch
        {
            0 => (L.T("Bestens in Ordnung", "In great shape"), UiTone.Ok),
            1 => (L.T("Leicht fragmentiert", "Slightly fragmented"), UiTone.Warn),
            _ => (L.T("Stark fragmentiert", "Heavily fragmented"), UiTone.Error),
        };
        // dieselbe Entscheidung wie Automatik und Bericht; fragmentiert, aber unter der Grenze: das auch so sagen
        Recommendation = (ChooseJob(d, s) == JobKind.Optimize
            ? L.T("Empfohlen: Optimieren", "Recommended: optimize") + (ChooseReason(d, s) is { } why ? $" ({why})" : "")
            : level > 0 && act < limit
                ? L.T($"Unter der Grenze der Automatik ({Settings.AutoMinFragmentation:0.#} %)", $"Below the automatic threshold ({Settings.AutoMinFragmentation:0.#} %)")
                : L.T("Keine Optimierung nötig", "No optimization needed")) + fixedNote;
    }

    /// <summary>Nur nach dem Anteil, den ein Lauf verbessern kann, sonst startet jeder Termin einen Lauf, der an ausgeschlossenen Dateien nichts ändert.</summary>
    private JobKind? ChooseJob(DriveViewModel d, VolumeStats? s) => AutoPlan.Choose(d.Info, s, Settings, d.Effective(Settings));

    /// <summary>Grund für das Optimieren, wenn die Fragmentierung unter der Grenze lag (sonst null).</summary>
    private string? ChooseReason(DriveViewModel d, VolumeStats? s) => AutoPlan.Reason(d.Info, s, Settings, d.Effective(Settings));

    private void UpdateLegend(VolumeModel model)
    {
        var totals = model.Map?.Totals() ?? new long[ClusterKinds.Count];
        var items = new List<LegendItem>();
        foreach (var k in Palette.Legend)
        {
            long c = totals[(int)k];
            if (c == 0 && k is ClusterKind.Optimized or ClusterKind.Boot or ClusterKind.MftZone or ClusterKind.Large) continue;
            items.Add(new LegendItem(k, ClusterKinds.Name(k), Fmt.Percent((double)c / Math.Max(1, model.TotalClusters)), ClusterKinds.Description(k)));
        }
        // festgehaltene Kategorie gibt es auf diesem Laufwerk nicht (mehr): loslassen
        if (LegendPin is { } pin && items.All(i => i.Kind != pin)) LegendPin = null;
        if (items.Count == Legend.Count && items.Select(i => i.Kind).SequenceEqual(Legend.Select(i => i.Kind)))
        {
            for (int i = 0; i < items.Count; i++) Legend[i].Percent = items[i].Percent;
            return;
        }
        Legend.Clear();
        foreach (var i in items) Legend.Add(i);
    }

    /// <summary>Nach einem Designwechsel: Legenden-Pinsel neu.</summary>
    public void ThemeChanged()
    {
        var items = Legend.ToList();
        Legend.Clear();
        foreach (var i in items) Legend.Add(i);
    }

    private void RefreshHealth()
    {
        HealthRows.Clear();
        HasSmartDetails = false; // erst wieder an, wenn dieses Laufwerk Details liefert (nicht vom vorigen stehen lassen)
        var h = Selected?.Health;
        if (h == null)
        {
            HealthSummary = L.T("Wird gelesen …", "Reading …");
            HealthTone = UiTone.Neutral;
            HealthNote = "";
            return;
        }
        HealthSummary = h.Summary;
        HealthTone = h.State switch { HealthState.Good => UiTone.Ok, HealthState.Warning => UiTone.Warn, HealthState.Bad => UiTone.Error, _ => UiTone.Neutral };
        HealthNote = string.Join(" ", h.Notes);
        if (h.Temperature is { } t) HealthRows.Add(new(L.T("Temperatur", "Temperature"), $"{t} °C", h.Hot ? UiTone.Warn : UiTone.Neutral,
            h.NvmeValues.Count > 0 ? SmartExplain.Nvme("temp") : SmartExplain.Ata(194))); // NVMe warnt erst ab 70 °C
        if (h.PowerOnHours is { } hrs) HealthRows.Add(new(L.T("Betriebsstunden", "Power-on hours"), Fmt.Number(hrs) + " h", UiTone.Neutral, SmartExplain.Ata(9)));
        if (h.PowerCycles is { } pc) HealthRows.Add(new(L.T("Einschaltvorgänge", "Power cycles"), Fmt.Number(pc), UiTone.Neutral, SmartExplain.Ata(12)));
        if (h.Wear is { } w) HealthRows.Add(new(L.T("Lebensdauer verbraucht", "Life used"), $"{w} %", w >= 100 ? UiTone.Error : w >= 90 ? UiTone.Warn : UiTone.Ok, SmartExplain.Nvme("used")));
        if (h.BytesWritten is { } bw && bw > 0) HealthRows.Add(new(L.T("Geschrieben", "Written"), Fmt.Bytes(bw), UiTone.Neutral, SmartExplain.Nvme("written")));
        if (h.Reallocated is { } ra) HealthRows.Add(new(L.T("Neu zugewiesen", "Reallocated"), Fmt.Number(ra), ra > 0 ? UiTone.Warn : UiTone.Ok, SmartExplain.Ata(5)));
        if (h.Pending is { } pe) HealthRows.Add(new(L.T("Schwebend", "Pending"), Fmt.Number(pe), pe > 0 ? UiTone.Warn : UiTone.Ok, SmartExplain.Ata(197)));
        if (h.ReadErrorsUncorrected is { } re) HealthRows.Add(new(L.T("Lesefehler", "Read errors"), Fmt.Number(re), re > 0 ? UiTone.Error : UiTone.Ok, SmartExplain.Ata(187)));
        if (h.UnsafeShutdowns is { } us) HealthRows.Add(new(L.T("Unsicher aus", "Unsafe shutdowns"), Fmt.Number(us), UiTone.Neutral, SmartExplain.Nvme("unsafe")));
        if (h.StartStopCycles is { } c && h.PowerCycles == null) HealthRows.Add(new(L.T("Starts", "Start/stops"), Fmt.Number(c), UiTone.Neutral, SmartExplain.Ata(4)));
        if (h.SpindleRpm is { } rpm) HealthRows.Add(new(L.T("Drehzahl", "Spindle"), L.T($"{Fmt.Number(rpm)} U/min", $"{Fmt.Number(rpm)} rpm"), UiTone.Neutral, L.T("Umdrehungen pro Minute der Platte: 5400 leise und sparsam, 7200 schneller.", "Revolutions per minute: 5400 quiet and frugal, 7200 faster.")));
        if (h.WarnTempMinutes is { } wm && h.CritTempMinutes is { } cm)
            HealthRows.Add(new(L.T("Zu warm", "Too hot"), cm > 0 ? L.T($"{Fmt.Number(cm)} min kritisch", $"{Fmt.Number(cm)} min critical") : $"{Fmt.Number(wm)} min",
                cm > 0 ? UiTone.Warn : wm > 0 ? UiTone.Neutral : UiTone.Ok,
                L.T($"So lange war die SSD bisher insgesamt über ihrer Warntemperatur ({Fmt.Number(wm)} min) bzw. über der kritischen Temperatur ({Fmt.Number(cm)} min). Steigt der Wert, bremst sie sich selbst und altert schneller: für bessere Kühlung sorgen. Gimbo warnt, wenn neue Minuten dazukommen.",
                    $"How long the SSD has been above its warning temperature ({Fmt.Number(wm)} min) or critical temperature ({Fmt.Number(cm)} min) so far. If this grows, it throttles itself and ages faster: improve cooling. Gimbo warns when new minutes are added.")));
        if (Selected?.Trend is { } tr)
        {
            string since = tr.Since.ToString(L.German ? "dd.MM.yyyy" : "d MMM yyyy", L.Culture);
            bool worse = tr.Changes.Any(c => !c.Heat);
            HealthRows.Add(new(L.T("Verlauf", "History"), worse ? L.T("verschlechtert", "got worse") : tr.Samples < 2 ? L.T("beginnt", "starting") : L.T("unverändert", "unchanged"),
                worse ? UiTone.Warn : UiTone.Ok,
                L.T($"Gimbo merkt sich die Werte bei jedem Einlesen (seit {since}, {tr.Samples} {(tr.Samples == 1 ? "Messpunkt" : "Messpunkte")}) und warnt, wenn defekte Sektoren, Fehler oder Hitzeminuten dazukommen.",
                    $"Gimbo records the values every time they are read (since {since}, {tr.Samples} {(tr.Samples == 1 ? "sample" : "samples")}) and warns when bad sectors, errors or heat minutes are added.")
                + (tr.Changes.Count > 0 ? "\n\n" + string.Join("\n", tr.Changes.Select(c => c.Text)) : "")));
        }
        HasSmartDetails = h.HasDetails;
    }

    /// <summary>Hauptfenster sichtbar; versteckt wird weniger oft neu gerechnet.</summary>
    public bool WindowVisible
    {
        get => _windowVisible;
        set
        {
            if (_windowVisible == value) return;
            _windowVisible = value;
            _hiddenSince = value ? -1 : _clock.ElapsedMilliseconds;
            _trimmed = false;
            _modelsReleased = false;
            if (value) RestoreReleased();
        }
    }

    private bool _windowVisible = true;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private long _lastSecond, _lastStats, _lastOtherStats, _lastIdleCheck, _hiddenSince = -1;
    private bool _trimmed, _modelsReleased, _keepAwake;
    private int _summaryTicks;
    /// <summary>Laufwerke, deren Karte im Infobereich freigegeben wurde (beim Öffnen des Fensters wieder einlesen).</summary>
    private readonly HashSet<string> _released = new(StringComparer.OrdinalIgnoreCase);

    private void Tick()
    {
        long now = _clock.ElapsedMilliseconds;
        bool busy = false;
        foreach (var d in Drives)
        {
            if (d.IsRunning) d.Poll();
            busy |= d.IsWorking;
        }
        if (now - _lastSecond >= 950)
        {
            _lastSecond = now;
            UserPresence.QuietTime(); // merkt sich, wann der PC zuletzt aufgewacht ist
            // nächster Zeitplan-Termin im Seitenkopf: nach dem Termin auf den folgenden springen
            if (++_summaryTicks % 30 == 0) OnPropertyChanged(nameof(NextRunShort));
        OnPropertyChanged(nameof(NextRunTip));
            // Fenster versteckt (Infobereich): Statistik nur alle 10 s statt jede Sekunde neu rechnen
            if (WindowVisible || now - _lastStats >= 10_000)
            {
                _lastStats = now;
                if (Selected?.IsRunning == true) RefreshStats(full: false);
            }
            // andere Laufwerke seltener rechnen (hält die Modellsperre kürzer, an der der Lauf hängt); pausierte ändern sich nicht
            if (now - _lastOtherStats >= (WindowVisible ? 5_000 : 10_000))
            {
                _lastOtherStats = now;
                foreach (var d in Drives) if (d.State == DriveState.Running && d != Selected) d.RefreshStats();
            }
            OnPropertyChanged(nameof(RunningText));
            OnPropertyChanged(nameof(RunTitle));
            OnPropertyChanged(nameof(RunPercent));
            OnPropertyChanged(nameof(OverallProgress));
            CheckBattery();
            CheckUserPresence();
            // Windows nur wach halten, solange wirklich gearbeitet wird (nicht während einer Pause, z. B. im Akkubetrieb)
            // oder solange „Danach“ noch auf Ruhe oder auf ein abkühlendes Laufwerk wartet: schliefe er ein, fielen Nachholung und Aktion aus
            bool awake = Drives.Any(d => d.State is DriveState.Running or DriveState.Analyzing)
                || (PowerWaits > 0 || HeatWaiting && HeldAfter?.Invoke() is not (null or AfterRunAction.CloseApp)) && !OnBattery();
            if (awake != _keepAwake)
            {
                _keepAwake = awake;
                Power.KeepAwake(awake);
            }
        }
        if (now - _lastIdleCheck >= 30_000)
        {
            _lastIdleCheck = now;
            ResumeLeftovers();
            CheckHeatRetry();
            CheckIdleAutomation();
        }
        // nur im Infobereich und nichts zu tun: einmal Speicher an Windows zurückgeben (nach jedem Lauf im Hintergrund erneut)
        if (busy && _hiddenSince >= 0)
        {
            _hiddenSince = now;
            _trimmed = false;
            _modelsReleased = false;
        }
        else if (_hiddenSince >= 0)
        {
            // länger im Infobereich: auch die eingelesenen Karten freigeben, sonst bleiben sie dauerhaft im Speicher
            if (!_modelsReleased && now - _hiddenSince >= 5 * 60_000 && ReleaseModels())
            {
                _modelsReleased = true;
                _trimmed = false;
            }
            if (!_trimmed && now - _hiddenSince >= 5_000)
            {
                _trimmed = true;
                MemoryTrim.Now();
            }
        }
        // Takt: während eines Laufs viermal pro Sekunde, sonst einmal (spart Rechenzeit im Leerlauf)
        var want = TimeSpan.FromMilliseconds(busy ? 250 : 1000);
        if (_tick.Interval != want) _tick.Interval = want;
    }

    /// <summary>Im Infobereich ohne Arbeit Modelle freigeben (letzter Stand bleibt); false, wenn es gerade nicht geht (nur minimiert, Durchgang offen).</summary>
    private bool ReleaseModels()
    {
        if (Demo || _batchActive || _preparing > 0 || Application.Current?.MainWindow is { IsVisible: true }) return false;
        foreach (var d in Drives)
        {
            if (d.Model == null || d.IsWorking) continue;
            RememberStats(d);
            _released.Add(d.Letter);
            d.Model = null;
        }
        return true;
    }

    /// <summary>Fenster wieder offen: die Karte des gewählten Laufwerks neu einlesen, wenn sie im Infobereich freigegeben wurde.</summary>
    private void RestoreReleased()
    {
        if (_released.Count == 0) return;
        var d = Selected;
        bool again = d != null && _released.Contains(d.Letter);
        _released.Clear();
        if (again && d is { Model: null, Supported: true, IsWorking: false, Blocked: false } && CanWork) _ = d.AnalyzeAsync(Settings);
    }

    /// <summary>Fortschritt über alle laufenden Laufwerke (0…1).</summary>
    public double OverallProgress
    {
        get
        {
            var run = Drives.Where(d => d.IsRunning || d.State == DriveState.Queued).ToList();
            if (_batchActive && _batchTotal > 0)
                return Math.Clamp((_batchDone + run.Sum(d => d.Progress)) / _batchTotal, 0, 1);
            return run.Count == 0 ? 0 : run.Average(d => d.Progress);
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task AnalyzeAsync()
    {
        if (Selected is { } d) await d.AnalyzeAsync(Settings);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task AnalyzeCheckedAsync()
    {
        // nichts angekreuzt: alle Laufwerke neu einlesen, die gerade nicht arbeiten (der Knopf heißt dann „Alle analysieren“)
        var list = Drives.Where(d => d.IsChecked && d.Supported).ToList();
        if (list.Count == 0) list = Drives.Where(d => d.Supported && !d.IsWorking).ToList();
        await AnalyzeAllAsync(list);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task OptimizeAsync()
    {
        if (Selected is not { } d) return;
        // SSD (ohne TRIM zeigt die Karte „Optimieren“): wie Defragmentieren behandeln, mit derselben Rückfrage
        if (d.IsSsd)
        {
            await DefragmentAsync();
            return;
        }
        await StartBatchAsync([(d, JobKind.Optimize)], false);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task DefragmentAsync()
    {
        if (Selected is not { } d) return;
        if (d.IsSsd && !Dialog.Ask(L.T("Eine SSD defragmentieren?\n\nSSDs werden durch Zusammenfügen kaum schneller. Gimbo fasst nur Dateien mit mindestens "
                                           + Settings.SsdMinFragments + " Teilen an, um Schreiblast zu sparen. Für SSDs ist TRIM die eigentliche Pflege.",
                                       "Defragment an SSD?\n\nSSDs barely get faster from joining files. Gimbo only touches files with at least "
                                           + Settings.SsdMinFragments + " pieces to save writes. For SSDs, TRIM is the real maintenance."),
                L.T("Trotzdem defragmentieren", "Defragment anyway"), L.T("Abbrechen", "Cancel"), defaultNo: true))
            return;
        await StartBatchAsync([(d, JobKind.Defragment)], false);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task TrimAsync() => StartBatchAsync(Selected is { } d ? [(d, JobKind.Retrim)] : [], false);

    /// <summary>Nur freien Platz zusammenfassen.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ConsolidateAsync() => StartBatchAsync(Selected is { } d ? [(d, JobKind.Consolidate)] : [], false);

    /// <summary>Boot-Optimierung: Start-Layout von Windows erneuern und Startdateien in Ladereihenfolge nach vorn.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task BootOptimizeAsync() => Selected is { } d ? BootOptimizeDriveAsync(d) : Task.CompletedTask;

    /// <summary>Dateisystem des gewählten Laufwerks prüfen (chkdsk /scan).</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task CheckDriveAsync() => StartBatchAsync(Selected is { } d ? [(d, JobKind.Check)] : [], false);

    /// <summary>Eigene Regeln für das gewählte Laufwerk.</summary>
    [RelayCommand]
    private void ShowRules()
    {
        if (Selected is not { } d) return;
        var before = string.Join("|", Settings.DriveRules.GetValueOrDefault(d.Letter)?.Exclusions ?? []);
        var w = new Views.DriveRulesWindow(Settings, d) { Owner = Application.Current.MainWindow };
        if (w.ShowDialog() != true) return;
        Settings.Save();
        SettingsChanged(); // auch die Empfehlung: sie hängt an „Lücken schließen“ des Laufwerks
        var after = string.Join("|", Settings.DriveRules.GetValueOrDefault(d.Letter)?.Exclusions ?? []);
        // Ausschlüsse geändert: vor dem nächsten Lauf im Speicher neu einordnen, auch wenn das Laufwerk wartet oder arbeitet
        if (before != after) d.NeedsReclassify = true;
    }

    /// <summary>Dateien und Ordner zusammenfügen, je Laufwerk ein Lauf; false, wenn nichts gestartet werden konnte.</summary>
    public async Task<bool> DefragFilesAsync(IEnumerable<string> paths, bool quiet = false)
    {
        var groups = paths.Where(p => !string.IsNullOrWhiteSpace(p))
            .GroupBy(p => CommandLine.DriveOf(p.Trim().Trim('"').Length >= 2 ? p.Trim().Trim('"')[..2] : p) ?? "?", StringComparer.OrdinalIgnoreCase).ToList();
        var jobs = new List<(DriveViewModel, JobKind)>();
        var map = new Dictionary<DriveViewModel, List<string>>();
        var problems = new List<string>();
        foreach (var g in groups)
        {
            if (g.Key == "?")
            {
                // ohne Laufwerksbuchstaben (z. B. Netzwerkpfad \\server\…): klar sagen, welcher Pfad gemeint ist
                problems.AddRange(g.Select(p => L.T($"Pfad ohne Laufwerk: {p.Trim().Trim('"')}", $"Path without a drive: {p.Trim().Trim('"')}")));
                continue;
            }
            var d = Drives.FirstOrDefault(x => x.Letter.Equals(g.Key, StringComparison.OrdinalIgnoreCase));
            if (d == null) { problems.Add(L.T($"{g.Key} ist kein lokales Laufwerk", $"{g.Key} is not a local drive")); continue; }
            if (!d.Supported) { problems.Add(L.T($"{d.Name}: {d.Info.FileSystem} wird nicht unterstützt", $"{d.Name}: {d.Info.FileSystem} is not supported")); continue; }
            if (d.IsWorking) { problems.Add(L.T($"{d.Name} ist gerade beschäftigt", $"{d.Name} is busy right now")); continue; }
            if (d.Blocked) { problems.Add(L.T($"{d.Name}: Windows sperrt hier den Zugriff auf einzelne Dateien", $"{d.Name}: Windows blocks access to single files here")); continue; }
            jobs.Add((d, JobKind.Files));
            map[d] = g.ToList();
        }
        if (problems.Count > 0) StatusLine = string.Join(" · ", problems);
        if (jobs.Count == 0)
        {
            if (problems.Count > 0) Notify?.Invoke(new Notice(NoticeKind.Warning, L.T("Nicht möglich", "Not possible"), string.Join("\n", problems)));
            return false;
        }
        Selected = jobs[0].Item1;
        NavigateRequested?.Invoke("drives");
        return await StartBatchAsync(jobs, false, map, quiet: quiet);
    }

    /// <summary>Auftrag von der Befehlszeile oder aus dem Explorer ausführen. Rückgabe: Ergebniszeilen für die Konsole.</summary>
    public async Task<string> ExecuteAsync(CliCommand cmd)
    {
        CommandFailed = true;
        if (!CanWork) return L.T("Administratorrechte nötig.", "Administrator rights needed.");
        List<DriveViewModel> Pick()
        {
            if (cmd.AllDrives) return Drives.Where(d => d.Supported && !d.Info.Removable).ToList();
            return cmd.Drives.Select(l => Drives.FirstOrDefault(d => d.Letter.Equals(l, StringComparison.OrdinalIgnoreCase))).OfType<DriveViewModel>().Where(d => d.Supported).ToList();
        }
        var list = Pick();
        var missing = cmd.Drives.Where(l => list.All(d => !d.Letter.Equals(l, StringComparison.OrdinalIgnoreCase))).ToList();
        // mit --exit z. B. aus einer eigenen Aufgabe der Aufgabenplanung: niemand beantwortet Rückfragen, der Prozess hinge die Nacht über
        bool quiet = cmd.Exit;
        switch (cmd.Action)
        {
            case CliAction.Analyze:
                await AnalyzeAllAsync(list);
                break;
            case CliAction.Maintain:
                if (cmd.Drives.Count == 0 && !cmd.AllDrives) list = Drives.Where(d => d.Supported && AutoPlan.Includes(Settings, d.Letter) && AutoRemovableOk(d)).ToList();
                await MaintainAsync(list.Where(d => !d.IsWorking).ToList(), automatic: false, force: false, quiet: quiet);
                break;
            case CliAction.Run when cmd.Job == JobKind.Files:
                await DefragFilesAsync(cmd.Paths, quiet);
                list = Drives.Where(d => cmd.Drives.Contains(d.Letter, StringComparer.OrdinalIgnoreCase)).ToList();
                break;
            case CliAction.Run when cmd.Job == JobKind.BootOptimize:
                if (list.Count == 0 && Drives.FirstOrDefault(d => d.Info.IsSystem) is { } sys) list = [sys];
                foreach (var d in list)
                {
                    int gen = _stopGeneration;
                    await BootOptimizeDriveAsync(d, quiet);
                    if (gen != _stopGeneration) break; // „Alle stoppen“: keine weiteren Laufwerke
                }
                break;
            case CliAction.Run:
                if (list.Count > 0) Selected = list[0];
                await StartBatchAsync(list.Select(d => (d, cmd.Job)).ToList(), false, quiet: quiet);
                break;
        }
        var lines = list.Select(d => $"{d.Name}: " + (cmd.Action == CliAction.Analyze ? d.FragText : d.ResultText.Length > 0 ? d.ResultText : L.T("nichts gestartet", "nothing started"))).ToList();
        lines.AddRange(missing.Select(l => L.T($"{l}: nicht gefunden oder nicht unterstützt", $"{l}: not found or not supported")));
        // erledigt ist nur, was gelang: auch abgelehnt, übersprungen und gestoppt zählt als nicht erledigt
        CommandFailed = lines.Count == 0 || missing.Count > 0 || cmd.Action switch
        {
            CliAction.Analyze => list.Any(d => d.State == DriveState.Failed || d.LastAnalysisFailed || d.AnalysisStopped),
            CliAction.Maintain => list.Any(d => d.State != DriveState.Done && !d.Info.ReadOnly && d.ResultText != NothingToDo),
            _ when cmd.Job == JobKind.Files => cmd.Paths.Any(p => CommandLine.DriveOf(p.Length >= 2 ? p[..2] : p) is not { } l
                || Drives.FirstOrDefault(d => d.Letter.Equals(l, StringComparison.OrdinalIgnoreCase)) is not { State: DriveState.Done }),
            _ => list.Any(d => d.State != DriveState.Done),
        };
        return string.Join(Environment.NewLine, lines);
    }

    private static string NothingToDo => L.T("Nichts zu tun: alles in Ordnung", "Nothing to do: all fine");

    /// <summary>Der letzte Auftrag der Befehlszeile ging nicht oder nicht für jedes Laufwerk (Exit-Code 1).</summary>
    public bool CommandFailed { get; private set; }

    private async Task BootOptimizeDriveAsync(DriveViewModel d, bool quiet = false)
    {
        if (!d.Info.IsSystem)
        {
            string only = L.T("Die Boot-Optimierung gilt nur für das Windows-Laufwerk.", "Boot optimization only applies to the Windows drive.");
            if (quiet) { d.ResultTone = UiTone.Warn; d.ResultText = only; }
            else Dialog.Info(only);
            return;
        }
        if (d.IsWorking) return;
        // gesperrt: nicht erst minutenlang das Start-Layout neu erstellen lassen, um dann abzulehnen
        if (d.Blocked)
        {
            d.ResultTone = UiTone.Warn;
            d.ResultText = DriveViewModel.OnlyWindowsText;
            return;
        }
        if (Settings.RefreshBootLayout && !Demo)
        {
            StatusLine = L.T("Windows erstellt das Start-Layout neu …", "Windows is rebuilding the boot layout …");
            // solange als „wartet“ markieren, damit kein anderer Lauf auf C: dazwischen startet; „Stoppen“ bricht ab
            var prep = BeginPrep(d);
            d.State = DriveState.Queued;
            d.Phase = StatusLine;
            bool stopped;
            try
            {
                try { await SystemTools.RefreshBootLayoutAsync(prep.Token); }
                catch (OperationCanceledException) { }
            }
            finally
            {
                stopped = prep.IsCancellationRequested;
                d.State = DriveState.Idle;
                d.Phase = "";
                EndPrep(prep);
            }
            if (stopped)
            {
                d.ResultTone = UiTone.Warn;
                d.ResultText = L.T("Abgebrochen", "Cancelled");
                StatusLine = L.T("Gestoppt", "Stopped");
                ForgetAfterIfIdle();
                return;
            }
            if (ShuttingDown) return; // Programm endet gerade: keinen Lauf mehr starten
            d.Model = null; // neu einlesen, damit die Startdateien stimmen
        }
        await StartBatchAsync([(d, JobKind.BootOptimize)], false, quiet: quiet);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task MftOptimizeAsync() => StartBatchAsync(Selected is { } d ? [(d, JobKind.MftOptimize)] : [], false);

    private static string MftHint(VolumeModel model)
    {
        var mft = model.Files.FirstOrDefault(f => (f.Flags & FileFlags.Mft) != 0);
        if (mft == null) return model.ScanMethod;
        return mft.Fragments <= 1 ? L.T("1 Stück", "1 piece") : L.T($"{mft.Fragments} Teile", $"{mft.Fragments} pieces");
    }

    /// <summary>Frei oder nur in einer Analyse: die wartet <see cref="MaintainAsync"/> ab, statt das Laufwerk auszulassen.</summary>
    private static bool FreeSoon(DriveViewModel d) => !d.IsWorking || d.State == DriveState.Analyzing;

    /// <summary>Ausgewählte Laufwerke pflegen: HDDs optimieren, SSDs TRIM, jeweils was nötig ist.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task MaintainCheckedAsync()
    {
        var list = Drives.Where(d => d.IsChecked && d.Supported && FreeSoon(d)).ToList();
        if (list.Count == 0) return;
        await MaintainAsync(list, automatic: false, force: true);
    }

    /// <summary>Pflege, nur wo nötig. "schedule"/"idle": unbeaufsichtigt (pausiert bei Benutzung, keine Rückfragen); "manual"/"tray": wie ein normaler Lauf.</summary>
    /// <param name="only">nur diese Laufwerke (wegen Hitze verschobene Zeitplan-Pflege, ohne erneute Terminprüfung)</param>
    public async Task RunAutomaticAsync(string reason, List<DriveViewModel>? only = null)
    {
        bool unattended = reason is "schedule" or "idle";
        if (AnyRunning)
        {
            // von Hand angestoßen: nicht still nichts tun
            if (!unattended)
                Dialog.Info(L.T("Es läuft schon ein Durchgang. Die automatische Pflege lässt sich danach starten.",
                                "A run is already in progress. Automatic maintenance can be started after it."));
            return;
        }
        if (!CanWork)
        {
            if (unattended) FinishEmpty(new BatchOutcome(true, 0));
            return;
        }
        // vorheriger Zeitplan-Termin: endet das Programm vor dem Start der Pflege, gilt der Termin als nicht erledigt
        DateTime? prevScheduled = null;
        // bei unlesbaren Einstellungen gelten Standardwerte (Zeitplan aus): die vom Nutzer eingerichtete Aufgabe trotzdem pflegen
        if (reason == "schedule" && only == null && !Demo && !Settings.LoadFailed)
        {
            // veraltete Windows-Aufgabe: nur pflegen, wenn laut Einstellungen ein Termin fällig ist, sonst die Aufgabe richtigstellen
            var now = DateTime.Now;
            if (!ScheduleCheck.IsDue(Settings, now, Settings.LastScheduledRun))
            {
                StatusLine = L.T("Zeitplan: heute kein Termin, Aufgabe wird geprüft", "Schedule: no run due today, checking the task");
                await VerifyScheduleAsync();
                FinishEmpty(new BatchOutcome(true, 0));
                return;
            }
            prevScheduled = Settings.LastScheduledRun;
            Settings.LastScheduledRun = now;
        }
        _hotPostponed = false;
        _hotDrives.Clear();
        _maintainSettled = false;
        AutomaticRun = unattended;
        _autoTrigger = unattended ? reason : null;
        // fällt die Pflege ganz aus, zählt sie nicht, sonst sperrte ein verschobener Lauf bei „wöchentlich“/„monatlich“ die ganze Frist
        var prevAutoRun = Settings.LastAutoRun;
        var prevAutoTrigger = Settings.LastAutoTrigger;
        Settings.LastAutoRun = DateTime.Now;
        Settings.LastAutoTrigger = reason;
        Settings.Save();
        // auch geplante und Leerlauf-Läufe frischen die Seite Zeitplan auf
        OnPropertyChanged(nameof(LastAutoRunText));
        _autoUndo = (prevAutoRun, prevAutoTrigger, prevScheduled);
        try
        {
            int stops = _stopGeneration;
            var list = (only ?? Drives.ToList()).Where(d => Drives.Contains(d) && d.Supported && AutoPlan.Includes(Settings, d.Letter) && FreeSoon(d) && AutoRemovableOk(d)).ToList();
            // sobald der Durchgang läuft, zählt die Pflege (wird er beim Beenden unterbrochen, setzt „Fortsetzen“ ihn fort)
            bool started = await MaintainAsync(list, automatic: unattended, force: false, idle: reason == "idle", started: () => _autoUndo = null);
            _autoUndo = null;
            // die Aufgabe startet erst zum nächsten Termin wieder: zu warme Laufwerke in dieser Sitzung nachholen
            if (stops != _stopGeneration) _hotDrives.Clear(); // „Alle stoppen“ gilt auch dafür
            else if (reason == "schedule") PlanHeatRetry(again: only != null);
            if (!started && !_maintainSettled)
            {
                // auch beim Beenden: eine abgebrochene Vorbereitung hat nichts gepflegt
                Settings.LastAutoRun = prevAutoRun;
                Settings.LastAutoTrigger = prevAutoTrigger;
                if (ShuttingDown && prevScheduled is { } ps) Settings.LastScheduledRun = ps;
                Settings.Save();
                OnPropertyChanged(nameof(LastAutoRunText));
                // der Leerlauf versucht es frühestens in zwei Stunden wieder (nicht in jedem Takt, nicht ständig Meldungen)
                if (reason == "idle") _idleRetryAfter = DateTime.Now.AddHours(2);
            }
        }
        finally
        {
            _autoUndo = null;
            AutomaticRun = false;
            _autoTrigger = null;
            _hotDrives.Clear();
        }
    }

    /// <summary>Stand vor einer automatischen Pflege, die noch vorbereitet wird (Analyse, Rückfragen).</summary>
    private (DateTime AutoRun, string Trigger, DateTime? Scheduled)? _autoUndo;

    /// <summary>Abmelden oder Herunterfahren vor dem Speichern: eine noch nicht gestartete Pflege zählt nicht als erledigt (sonst ruhte sie die ganze Frist).</summary>
    public void ForgetUnstartedAutoRun()
    {
        if (_autoUndo is not { } u) return;
        _autoUndo = null;
        // schon erledigt (z. B. nichts zu tun): das Beenden läuft dann noch innerhalb der Pflege an, bevor sie _autoUndo leert
        if (_maintainSettled) return;
        Settings.LastAutoRun = u.AutoRun;
        Settings.LastAutoTrigger = u.Trigger;
        if (u.Scheduled is { } s) Settings.LastScheduledRun = s;
    }

    /// <summary>Letzte Pflege erledigt (gestartet, nichts zu tun oder gestoppt); falsch, wenn sie ausfiel (zu warm, kein Laufwerk, Analyse gescheitert, abgelehnt).</summary>
    private bool _maintainSettled;

    /// <summary>Auslöser des laufenden unbeaufsichtigten Laufs ("schedule"/"idle"), für Verlauf und Grund je Laufwerk.</summary>
    private string? _autoTrigger;

    /// <summary>Wechseldatenträger pflegt die Automatik nur, wenn sie in der Auswahl ausdrücklich angehakt sind (nicht bei „alle“).</summary>
    private bool AutoRemovableOk(DriveViewModel d) => !d.Info.Removable || Settings.AutoDrives.Count > 0;

    private async Task<bool> MaintainAsync(List<DriveViewModel> list, bool automatic, bool force, bool idle = false, Action? started = null, bool quiet = false)
    {
        // schreibgeschützt (Schalter an der SD-Karte, VHD): nichts zu pflegen, kein Fehler und kein Grund, es später erneut zu versuchen
        var readOnly = list.Where(d => d.Info.ReadOnly).ToList();
        foreach (var d in readOnly) d.ResultText = L.T("Schreibgeschützt: nichts zu pflegen", "Write-protected: nothing to maintain");
        if (readOnly.Count > 0 && readOnly.Count == list.Count)
        {
            _maintainSettled = true;
            FinishEmpty(new BatchOutcome(automatic, 0, IdleOnly: idle));
            return false;
        }
        list = list.Except(readOnly).ToList();
        if (list.Count == 0)
        {
            // keine stille Erfolgsmeldung, wenn gar nichts gepflegt werden konnte; die Leerlauf-Pflege versucht es leise später
            if (!idle) Notify?.Invoke(new Notice(NoticeKind.Info, L.T("Keine Pflege möglich", "No maintenance possible"),
                L.T("Keines der gewählten Laufwerke ist verfügbar (nicht angeschlossen oder beschäftigt).",
                    "None of the selected drives is available (not connected or busy).")));
            FinishEmpty(new BatchOutcome(automatic, 0, IdleOnly: idle));
            return false;
        }
        // Analyse vorab; „Stoppen“ wirkt hier spätestens nach dem laufenden Laufwerk, danach startet nichts mehr
        var prep = BeginPrep(null);
        bool stopped;
        try
        {
            // SSDs ohne Analyse; gesperrte HDDs neu messen (defrag /A); unbeaufsichtigt keine alte Analyse (Fenster offen gelassen)
            // zuletzt abgebrochen oder gescheitert: erneut versuchen, sonst bliebe das Laufwerk ausgenommen
            foreach (var d in list)
            {
                // wird es gerade von Hand analysiert, das abwarten: beschäftigt fiele es sonst bis zum nächsten Termin aus der Pflege
                bool waited = d.State == DriveState.Analyzing;
                await AnalysesDoneAsync([d], prep);
                if (prep.IsCancellationRequested || ShuttingDown) break;
                if (waited && d.AnalysisStopped) continue; // vom Nutzer gestoppt: nicht gleich wieder anfangen
                if (!d.IsSsd && (d.Model == null || d.Blocked || d.LastAnalysisFailed || (automatic || quiet) && DateTime.UtcNow - d.AnalyzedAt > TimeSpan.FromHours(idle ? 3 : 1)))
                    await d.AnalyzeAsync(Settings, prep.Token);
            }
            // HDDs: Wiederherstellungspunkte kennen, bevor entschieden wird (Schonmodus ändert, ob Lücken zählen)
            foreach (var d in list.Where(d => !d.IsSsd && !d.Blocked && d.Model != null && d.Shadows == null && !d.Demo))
            {
                if (prep.IsCancellationRequested || ShuttingDown) break;
                try { await d.LoadShadowsAsync(); }
                catch (Exception ex) { Debug.WriteLine(ex); } // ohne Antwort bleibt es schonend
            }
            // auf einem schon abgehakten Laufwerk kann inzwischen eine Analyse begonnen haben
            await AnalysesDoneAsync(list, prep);
        }
        finally
        {
            stopped = prep.IsCancellationRequested;
            EndPrep(prep);
        }
        if (ShuttingDown) return false; // Programm endet gerade: nichts mehr starten, keine Meldung
        if (stopped)
        {
            _maintainSettled = true;
            StatusLine = L.T("Gestoppt", "Stopped");
            FinishEmpty(new BatchOutcome(automatic, 0, Stopped: true, IdleOnly: idle));
            return false;
        }
        var jobs = new List<(DriveViewModel, JobKind)>();
        var unread = new List<DriveViewModel>();
        int stoppedByUser = 0;
        foreach (var d in list)
        {
            // Analyse oder Neumessung gescheitert: nicht nach dem alten Stand loslegen (auch nicht erzwungen)
            // Wert von Windows unbekannt: nicht als 0 % werten, außer die Pflege ist erzwungen
            if (d.AnalysisStopped && !d.IsSsd) { stoppedByUser++; continue; } // vom Nutzer gestoppt: so gewollt, keine Warnung
            if (!d.IsSsd && (d.Model == null && !d.Blocked || d.LastAnalysisFailed || d.FragUnknown && !force)) { unread.Add(d); continue; }
            var job = ChooseJob(d, d.Stats);
            if (job == null && force) job = d.CanTrim ? JobKind.Retrim : d.IsSsd ? null : JobKind.Optimize;
            d.RunTrigger = automatic ? _autoTrigger : null;
            d.RunReason = automatic && !force && job == JobKind.Optimize ? ChooseReason(d, d.Stats) : null;
            if (job is { } j) jobs.Add((d, j));
            else d.ResultText = NothingToDo;
        }
        Notice UnreadNotice() => new(NoticeKind.Warning, L.T("Pflege nicht möglich", "Maintenance not possible"),
            string.Join("\n", unread.Select(d => $"{d.Name}: {(d.FragUnknown && !d.LastAnalysisFailed ? L.T("Fragmentierung unbekannt", "fragmentation unknown") : d.ResultText.Length > 0 ? d.ResultText : L.T("nicht eingelesen", "not read"))}")));
        if (jobs.Count == 0)
        {
            _maintainSettled = unread.Count == 0;
            if (stoppedByUser > 0 && unread.Count == 0)
            {
                FinishEmpty(new BatchOutcome(automatic, 0, Stopped: true, IdleOnly: idle));
                return false;
            }
            // die Leerlauf-Pflege warnt nicht (sie versucht es alle zwei Stunden wieder, etwa bei einem gesperrten Laufwerk)
            if (!idle || unread.Count == 0) Notify?.Invoke(unread.Count > 0
                ? UnreadNotice()
                : new Notice(NoticeKind.Done, L.T("Alles in Ordnung", "All fine"),
                    L.T($"{list.Count} {(list.Count == 1 ? "Laufwerk" : "Laufwerke")} geprüft, keine Pflege nötig.", $"{list.Count} {(list.Count == 1 ? "drive" : "drives")} checked, no maintenance needed.")));
            FinishEmpty(new BatchOutcome(automatic, 0, IdleOnly: idle));
            return false;
        }
        // andere Laufwerke laufen: die ausgelassenen trotzdem nennen, die Meldung am Ende zählt nur die gelaufenen
        if (unread.Count > 0 && !idle) Notify?.Invoke(UnreadNotice());
        if (await StartBatchAsync(jobs, automatic, idle: idle, started: started, quiet: quiet)) return _maintainSettled = true;
        // nur „zu warm“ holt die Pflege später nach; übersprungen wegen Gesundheit oder abgelehnt gilt als erledigt
        _maintainSettled = !_hotPostponed && !ShuttingDown;
        FinishEmpty(new BatchOutcome(automatic, 0, IdleOnly: idle));
        return false;
    }

    private async Task AnalysesDoneAsync(List<DriveViewModel> drives, CancellationTokenSource prep)
    {
        while (drives.Any(d => d.State == DriveState.Analyzing) && !prep.IsCancellationRequested && !ShuttingDown) await Task.Delay(250);
    }

    /// <summary>Beim Start eines Durchgangs ausgelassen, weil gerade beschäftigt: ein fortgesetzter Lauf kommt dafür später wieder dran.</summary>
    private readonly HashSet<DriveViewModel> _droppedBusy = [];

    /// <summary>Beschäftigte Laufwerke auslassen; Dateiaufträge (Explorer, --files) sagen das, sonst gingen sie still verloren.</summary>
    private void DropBusy(List<(DriveViewModel Drive, JobKind Job)> jobs, Dictionary<DriveViewModel, List<string>>? paths)
    {
        // kurz getrennt und wieder da: das alte Objekt steht nicht mehr in der Liste, ein Lauf darauf wäre unsichtbar und nicht zu stoppen; mit
        // dem neuen weitermachen (der Lauf liest es selbst ein)
        for (int i = 0; i < jobs.Count; i++)
        {
            var old = jobs[i].Drive;
            if (Drives.Contains(old) || Drives.FirstOrDefault(d => SameVolume(d, old.Letter, old.Info.VolumeId)) is not { } now) continue;
            now.RunTrigger = old.RunTrigger;
            now.RunReason = old.RunReason;
            if (paths != null && paths.Remove(old, out var p)) paths[now] = p;
            jobs[i] = (now, jobs[i].Job);
        }
        var gone = jobs.Where(j => j.Job == JobKind.Files && !Drives.Contains(j.Drive)).Select(j => j.Drive.Name).Distinct().ToList();
        _droppedBusy.UnionWith(jobs.Where(j => j.Drive.Supported && (j.Drive.IsWorking || !Drives.Contains(j.Drive))).Select(j => j.Drive));
        jobs.RemoveAll(j => !Drives.Contains(j.Drive));
        var busy = jobs.Where(j => j.Job == JobKind.Files && j.Drive.Supported && j.Drive.IsWorking).Select(j => j.Drive.Name).Distinct().ToList();
        jobs.RemoveAll(j => !j.Drive.Supported || j.Drive.IsWorking);
        if (busy.Count + gone.Count > 0 && !ShuttingDown)
            Notify?.Invoke(new Notice(NoticeKind.Warning, L.T("Nicht möglich", "Not possible"),
                string.Join("\n", busy.Select(n => L.T($"{n} ist gerade beschäftigt", $"{n} is busy right now"))
                    .Concat(gone.Select(n => L.T($"{n} ist nicht mehr angeschlossen", $"{n} is no longer connected"))))));
    }

    /// <summary>Verschiedene Platten gleichzeitig, dieselbe nacheinander. resumed: Fortsetzen ohne Rückfragen (schon beim ursprünglichen Start beantwortet).</summary>
    private async Task<bool> StartBatchAsync(List<(DriveViewModel Drive, JobKind Job)> jobs, bool automatic, Dictionary<DriveViewModel, List<string>>? paths = null,
        bool resumed = false, bool idle = false, Action? started = null, bool quiet = false)
    {
        // SSD: „Optimieren“ defragmentiert nur sehr zersplitterte Dateien statt umzuordnen; so stimmen auch Bericht und Verlauf
        jobs = jobs.Select(j => j.Job == JobKind.Optimize && j.Drive.IsSsd ? (j.Drive, Job: JobKind.Defragment) : j).ToList();
        DropBusy(jobs, paths);
        if (jobs.Count == 0 || !CanWork || ShuttingDown)
        {
            ForgetAfterIfIdle();
            return false;
        }

        // als Vorbereitung zählen, damit weder Leerlauf noch Zeitplan dazwischen starten; „Alle stoppen“ verwirft sie
        var prep = BeginPrep(null);
        try
        {
            // SMART kann sich seit dem Start geändert haben (die Automatik läuft evtl. Tage später): vor dem Schreiben neu lesen
            try { await Task.WhenAll(jobs.Where(j => j.Job is not (JobKind.Retrim or JobKind.Check)).Select(j => j.Drive).Distinct().Select(d => d.LoadHealthAsync())); }
            catch (Exception ex) { Debug.WriteLine(ex); } // dann gilt der zuletzt gelesene Stand (ebenso, wenn das Lesen keine Werte brachte)
            // Wiederherstellungspunkte kennen, sonst fehlen die Rückfragen bei noch nicht analysierten Laufwerken
            if (!automatic && !resumed && !Demo)
                foreach (var d in jobs.Where(j => j.Job is not (JobKind.Retrim or JobKind.Check or JobKind.Analyze)).Select(j => j.Drive).Distinct()
                                      .Where(d => !d.IsSsd && !d.Blocked && d.Shadows == null).ToList())
                {
                    if (prep.IsCancellationRequested || ShuttingDown) break;
                    try { await d.LoadShadowsAsync(); }
                    catch (Exception ex) { Debug.WriteLine(ex); }
                }
            // die Pflege hat gerade darauf gewartet; begann während des Lesens der Gesundheit die nächste Analyse, auch auf die
            if (automatic && !resumed) await AnalysesDoneAsync(jobs.Select(j => j.Drive).ToList(), prep);
            if (!prep.IsCancellationRequested) AskBeforeStart(jobs, automatic, resumed, quiet);
        }
        finally
        {
            if (prep.IsCancellationRequested)
            {
                // Fortsetzen vom Nutzer gestoppt (nicht beim Beenden): nicht beim nächsten Start erneut aufnehmen
                if (resumed && !ShuttingDown && jobs.Sum(j => Settings.Pending.RemoveAll(x => IsFor(x, j.Drive))) > 0) Settings.Save();
                jobs.Clear();
            }
            EndPrep(prep);
        }
        // während der Rückfragen kann ein Laufwerk anders in Arbeit gegangen sein (Analyse, Fortsetzen, zweiter Klick)
        DropBusy(jobs, paths);
        // ein Dialog kann lange offen stehen: endet das Programm inzwischen, nichts mehr starten
        if (jobs.Count == 0 || ShuttingDown)
        {
            ForgetAfterIfIdle();
            return false;
        }

        if (_outstanding == 0)
        {
            // aus der Vorbereitung wird ein neuer Durchgang: dessen Ende entscheidet über die Danach-Aktion
            _deferredAfter = null;
            _batchTotal = 0;
            _batchDone = 0;
            lock (_batchResults) _batchResults.Clear();
            _batchAutomatic = automatic;
            _batchIdleOnly = idle;
            _batchResumedOnly = resumed;
            _batchQuiet = quiet;
            _batchLightOnly = true;
            _batchStarted = DateTime.Now;
            _userStopped = false;
            _keepAwake = true;
            Power.KeepAwake(true); // Windows soll während der Läufe nicht einschlafen
        }
        else
        {
            _batchAutomatic &= automatic;
            _batchIdleOnly &= idle;
            _batchResumedOnly &= resumed;
            _batchQuiet |= quiet;
        }
        _batchLightOnly &= jobs.All(j => j.Job is JobKind.Files or JobKind.Check or JobKind.Retrim);
        _outstanding += jobs.Count;
        // die Leiste „Danach:“ zeigt für diesen Durchgang, was wirklich passiert (erst jetzt zählt er als laufend)
        OnPropertyChanged(nameof(AfterThisRunIndex));
        _batchTotal += jobs.Count;
        foreach (var (d, _) in jobs) _batchDrives.Add(d);
        started?.Invoke();
        if (automatic) foreach (var (d, _) in jobs) _autoJobs.Add(d);
        var pending = new Dictionary<DriveViewModel, PendingRun>();
        foreach (var (d, job) in jobs)
        {
            if (job is JobKind.Check or JobKind.Analyze || Demo) continue;
            // fortgesetzt: erste Startzeit bleibt, sonst begänne die Drei-Tage-Frist neu und ein stets abbrechender Lauf käme ewig wieder
            // je Laufwerk ein Eintrag; die Aufgabe kann sich geändert haben (inzwischen als SSD erkannt)
            var earlier = resumed ? Settings.Pending.FirstOrDefault(x => IsFor(x, d)) : null;
            var p = new PendingRun
            {
                Drive = d.Letter, Job = job, Automatic = automatic, Started = earlier?.Started ?? DateTime.UtcNow, Paths = paths?.GetValueOrDefault(d),
                TotalBytes = d.Info.TotalBytes, VolumeId = d.Info.VolumeId,
            };
            // ein Dateiauftrag oder TRIM verdrängt kein unterbrochenes Optimieren dieses Laufwerks (es fiele sonst mit seinem Ende weg)
            if (job is JobKind.Files or JobKind.Retrim && Settings.Pending.Any(x => IsFor(x, d) && x.Job is not (JobKind.Files or JobKind.Retrim))) continue;
            Settings.Pending.RemoveAll(x => IsFor(x, d));
            Settings.Pending.Add(p);
            pending[d] = p;
        }
        if (pending.Count > 0)
        {
            Settings.Save();
            SetResumeTask(true);
        }
        var tasks = jobs.Select(async j =>
        {
            RunReport? report = null;
            try
            {
                // vor der ersten Optimierung einmal das Dateisystem prüfen (wenn eingestellt)
                bool check = Settings.CheckBeforeFirstOptimize && !Demo && j.Job is JobKind.Optimize or JobKind.Consolidate or JobKind.Defragment
                             && !j.Drive.Blocked && !Settings.WasChecked(j.Drive.Letter, j.Drive.Info.TotalBytes);
                if (check)
                {
                    await j.Drive.RunAsync(JobKind.Check, Settings, GateFor(j.Drive), automatic);
                    if (j.Drive.LastCheck is not { Ok: true })
                    {
                        if (j.Drive.LastCheck is { Problems: true }) j.Drive.State = DriveState.Failed;
                        return;
                    }
                }
                report = await j.Drive.RunAsync(j.Job, Settings, GateFor(j.Drive), automatic, default, paths?.GetValueOrDefault(j.Drive));
                if (report is { Cancelled: false, DryRun: false } && j.Job is not (JobKind.Retrim or JobKind.Check) && !Demo
                    && !j.Drive.FragUnknown && !j.Drive.LastRunUnmeasured && j.Drive.Stats is { } st)
                {
                    FragHistory.Add(FragHistory.KeyOf(j.Drive.Letter, j.Drive.Info.TotalBytes), new FragPoint(DateTime.Now, st.Fragmentation, true, st.ActionableFragmentation));
                    if (j.Drive == Selected) RefreshFragChart();
                }
            }
            finally
            {
                // Programmende oder verschwundenes Laufwerk: Lauf bleibt zum Fortsetzen stehen (regulär fertige oder gescheiterte nicht)
                bool interrupted = (ShuttingDown && (report is null || report.Cancelled) && j.Drive.State != DriveState.Failed) || j.Drive.Vanished;
                if (pending.TryGetValue(j.Drive, out var p))
                {
                    if (!interrupted)
                    {
                        Settings.Pending.Remove(p);
                        Settings.Save();
                    }
                    else if (j.Drive.Vanished && !ShuttingDown && !_leftovers.Contains(p)) _leftovers.Add(p);
                }
                _batchDone++;
                j.Drive.RunTrigger = null;
                j.Drive.RunReason = null;
                lock (_batchResults) _batchResults.Add((j.Drive, j.Job, report));
                _autoJobs.Remove(j.Drive);
                // erst zählen: ein Fehler beim Auffrischen der Anzeige ließe sonst den Durchgang für immer „laufend“
                bool last = --_outstanding == 0;
                if (j.Drive == Selected)
                {
                    try { RefreshSelected(); }
                    catch (Exception ex) { Debug.WriteLine(ex); }
                }
                if (last) FinishBatch();
                RaiseRunState();
            }
        }).ToList();
        if (_pausePrepared)
        {
            // „Alle pausieren“ kam, während diese Laufwerke noch vorbereitet wurden
            _pausePrepared = false;
            foreach (var (d, _) in jobs)
                if (d.CanPause) d.Pause(); else d.StartPaused = d.IsWorking;
        }
        RaiseRunState();
        await Task.WhenAll(tasks);
        return true;
    }

    /// <summary>Nach dem aktuellen Ereignis auf dem Oberflächen-Thread ausführen (nicht verschachtelt).</summary>
    private static void Later(Action a) => Application.Current?.Dispatcher.BeginInvoke(a);

    /// <summary>Die Automatik hat zuletzt ein Laufwerk wegen Hitze verschoben (siehe <see cref="RunAutomaticAsync"/>).</summary>
    private bool _hotPostponed;

    /// <summary>Im letzten automatischen Durchgang wegen Hitze ausgelassen.</summary>
    private readonly HashSet<DriveViewModel> _hotDrives = new();

    /// <summary>Zeitplan-Pflege wegen Hitze verschoben: diese Laufwerke ab _heatRetryAt erneut, bis _heatRetryUntil.</summary>
    // Schlüssel statt Objekte: „Laufwerke neu einlesen“ und kurzes Trennen bauen die Objekte neu auf
    private readonly HashSet<(string Letter, string VolumeId)> _heatRetry = new();
    private static (string, string) HeatKey(DriveViewModel d) => (d.Letter, d.Info.VolumeId);
    private IEnumerable<DriveViewModel> HeatRetryDrives => Drives.Where(d => _heatRetry.Any(h => SameVolume(d, h.Letter, h.VolumeId)));

    /// <summary>Derselbe Datenträger; eine gerade nicht lesbare Kennung (leer) zählt wie bei <see cref="PendingRun.SameDisk"/> als passend.</summary>
    private static bool SameVolume(DriveViewModel d, string letter, string volumeId) => d.Letter.Equals(letter, StringComparison.OrdinalIgnoreCase)
        && (volumeId.Length == 0 || d.Info.VolumeId.Length == 0 || volumeId.Equals(d.Info.VolumeId, StringComparison.OrdinalIgnoreCase));
    private DateTime _heatRetryAt, _heatRetryUntil;

    /// <summary>Fortgesetzte Läufe, die wegen Hitze warten.</summary>
    private readonly Dictionary<PendingRun, (DateTime At, DateTime Until)> _heatLeftovers = new(ReferenceEqualityComparer.Instance);

    /// <summary>Etwas wartet, bis ein zu warmes Laufwerk abgekühlt ist (ein kurzlebiger Start bleibt so lange).</summary>
    public bool HeatWaiting => HeatRetryDrives.Any() || _heatRetrying || AutomaticRun && _hotDrives.Count > 0
        || _heatLeftovers.Any(kv => kv.Value.Until > DateTime.Now && _leftovers.Contains(kv.Key) && DriveOf(kv.Key) != null);

    /// <summary>Eine Nachholung liest gerade die Temperatur oder startet.</summary>
    private bool _heatRetrying;

    private void PlanHeatRetry(bool again)
    {
        if (_hotDrives.Count == 0 || ShuttingDown) return;
        var drives = _hotDrives.ToList();
        _hotDrives.Clear();
        if (AutoPlan.HeatRetry(DateTime.Now, again ? _heatRetryUntil : null) is { } r)
        {
            _heatRetry.UnionWith(drives.Select(HeatKey));
            (_heatRetryAt, _heatRetryUntil) = r;
            return;
        }
        string names = string.Join(", ", drives.Select(d => d.Name));
        Notify?.Invoke(new Notice(NoticeKind.Warning, L.T("Pflege ausgelassen", "Maintenance skipped"),
            L.T($"{names}: seit Stunden zu warm. Die Pflege folgt beim nächsten Termin.", $"{names}: too warm for hours. Maintenance follows at the next scheduled time.")));
    }

    /// <summary>Im Takt: wegen Hitze verschobene Zeitplan-Pflege nach der Wartezeit erneut versuchen.</summary>
    private void CheckHeatRetry()
    {
        if (_heatRetry.Count == 0 || _heatRetrying) return;
        // Zeitplan inzwischen ausgeschaltet: nichts nachholen
        if (!Settings.ScheduleEnabled && !Settings.LoadFailed) { _heatRetry.Clear(); return; }
        if (DateTime.Now < _heatRetryAt) return;
        if (Demo || ShuttingDown || !CanWork || AnyRunning || PowerWaits > 0 || SchedulePending || Drives.Any(d => d.State == DriveState.Analyzing)) return;
        var list = HeatRetryDrives.ToList();
        if (list.Count == 0)
        {
            // gerade abgesteckt: kommt es rechtzeitig wieder, wird es nachgeholt
            if (DateTime.Now > _heatRetryUntil) _heatRetry.Clear();
            return;
        }
        _heatRetry.RemoveWhere(h => list.Any(d => SameVolume(d, h.Letter, h.VolumeId)));
        _ = HeatRetryAsync(list);
    }

    private async Task HeatRetryAsync(List<DriveViewModel> list)
    {
        _heatRetrying = true;
        int stops = _stopGeneration;
        try
        {
            // erst die Temperatur: eine noch warme Platte nicht jedes Mal ganz einlesen
            try { await Task.WhenAll(list.Select(d => d.LoadHealthAsync())); } catch { }
            if (stops != _stopGeneration) return;
            var hot = list.Where(d => d.Health is { Hot: true }).ToList();
            var cool = list.Except(hot).ToList();
            // inzwischen läuft etwas (Lauf oder Analyse von Hand): beim nächsten Takt erneut, nicht still verlieren
            if (cool.Count > 0 && (AnyRunning || PowerWaits > 0 || SchedulePending || cool.Any(d => d.IsWorking))) { _heatRetry.UnionWith(cool.Select(HeatKey)); cool.Clear(); }
            if (cool.Count > 0 && !ShuttingDown) await RunAutomaticAsync("schedule", cool);
            if (stops != _stopGeneration) return;
            _hotDrives.UnionWith(hot);
            PlanHeatRetry(again: true);
        }
        finally { _heatRetrying = false; }
    }

    /// <summary>Rückfragen vor dem Start, abgelehnte fallen heraus. quiet (--exit): niemand antwortet, es gilt „Nein“, Gesundheit wie beim Fortsetzen.</summary>
    private void AskBeforeStart(List<(DriveViewModel Drive, JobKind Job)> jobs, bool automatic, bool resumed, bool quiet)
    {
        var quietSkipped = new List<string>();
        bool Confirm(DriveViewModel d, string question, string yes, DialogKind kind, string reason)
        {
            if (!quiet) return Dialog.Ask(question, yes, L.T("Auslassen", "Skip"), kind, defaultNo: true);
            d.ResultTone = UiTone.Warn;
            d.ResultText = L.T("Übersprungen (ohne Rückfrage nicht gestartet): ", "Skipped (not started without asking): ") + reason;
            quietSkipped.Add($"{d.Name}: {reason}");
            return false;
        }

        // Wiederherstellungspunkte: Lücken schließen verschiebt viel und kann ältere Punkte verdrängen
        if (!automatic && !resumed)
        {
            foreach (var (d, job) in jobs.ToList())
            {
                if (d.Shadows is not { Any: true } sh) continue;
                // shortcut: ohne Analyse (kein Modell) keine Schätzung, also nur die Frage zum Schonmodus; Optimieren läuft dann
                // ohnehin schonend. Vorher einlesen hieße Platten-Sperre und Parallelität des Laufs nachbauen, erst bei Bedarf
                var g = Growth(d, job);
                string grow = g is { Bytes: > 0 } e
                    ? L.T($"Der Lauf lässt sie um {BoundText(e.Bound)} {Fmt.Bytes(e.Bytes)} wachsen", $"This run grows them by {BoundText(e.Bound)} {Fmt.Bytes(e.Bytes)}")
                    : "";
                if (job != JobKind.Consolidate || !Settings.ShadowCopyGentle)
                {
                    // mehr, als der Speicher der Wiederherstellungspunkte noch fassen kann: Windows löscht dann ältere
                    if (g is { } est && sh.Room is { } room && est.Bytes > room
                        && !Confirm(d, L.T($"Wiederherstellungspunkte auf {d.Name}\n\nDas Laufwerk hat {sh.Text}. {grow}, es ist aber nur noch {Fmt.Bytes(room)} Platz dafür frei. Windows löscht dann ältere Wiederherstellungspunkte.",
                                           $"Restore points on {d.Name}\n\nThe drive has {sh.Text}. {grow}, but only {Fmt.Bytes(room)} room is left for them. Windows will then delete older restore points."),
                            L.T("Trotzdem starten", "Start anyway"), DialogKind.Warning,
                            L.T("würde ältere Wiederherstellungspunkte verdrängen", "would push out older restore points")))
                        jobs.RemoveAll(j => j.Drive == d);
                    continue;
                }
                string extra = grow.Length > 0 ? "\n\n" + grow + "." : "";
                if (!Confirm(d, L.T($"Lücken auf {d.Name} schließen?\n\nDas Laufwerk hat {sh.Text}. {ShadowInfo.Why}{extra}", $"Close gaps on {d.Name}?\n\nThe drive has {sh.Text}. {ShadowInfo.Why}{extra}"),
                        L.T("Trotzdem schließen", "Close anyway"), DialogKind.Question,
                        L.T("Lücken schließen ließe die Wiederherstellungspunkte wachsen (Schonmodus)", "closing gaps would grow the restore points (gentle mode)")))
                    jobs.RemoveAll(j => j.Drive == d);
            }
            // eine Aufgabe der Aufgabenplanung hat keine Konsole: sonst bliebe keine Spur
            if (quietSkipped.Count > 0)
                Notify?.Invoke(new Notice(NoticeKind.Warning, L.T("Lauf übersprungen", "Run skipped"), string.Join("\n", quietSkipped)));
        }

        // SMART-Schutz: viel Schreiben auf einem angeschlagenen Laufwerk ist riskant
        if (Settings.CheckHealthFirst && !automatic && !resumed && !quiet)
        {
            foreach (var (d, job) in jobs.ToList())
            {
                if (job is JobKind.Retrim or JobKind.Check || d.Health is not { WarnBeforeWriting: true } h) continue;
                string text = L.T($"{d.Name}: Gesundheitswerte auffällig ({h.Summary})\n\n{string.Join(" ", h.Notes)}\nOptimieren schreibt viele Daten um. Bitte vorher wichtige Daten sichern.",
                                  $"{d.Name}: health values look bad ({h.Summary})\n\n{string.Join(" ", h.Notes)}\nOptimizing rewrites a lot of data. Please back up important data first.");
                if (!Dialog.Ask(text, L.T("Trotzdem optimieren", "Optimize anyway"), L.T("Auslassen", "Skip"), DialogKind.Warning, defaultNo: true)) jobs.RemoveAll(j => j.Drive == d);
            }
        }
        else if (automatic || ((resumed || quiet) && Settings.CheckHealthFirst))
        {
            // Automatik und Fortsetzen nach Neustart schreiben nie ungefragt auf Laufwerke mit Warnung (kein Dialog: evtl. sitzt niemand davor)
            // Option: die Automatik pflegt auch auffällige Laufwerke; kritische bleiben immer ausgenommen
            bool allowWarning = automatic && Settings.AutoDespiteHealthWarning;
            var skipped = new List<string>();
            foreach (var (d, job) in jobs.ToList())
                if (job is not (JobKind.Retrim or JobKind.Check) && d.Health is { WarnBeforeWriting: true } h
                    && !(allowWarning && h.State == HealthState.Warning))
                {
                    jobs.RemoveAll(j => j.Drive == d);
                    // Fortsetzen übersprungen: der Eintrag ist erledigt (sonst käme er bei jedem Start wieder)
                    if (resumed && Settings.Pending.RemoveAll(x => IsFor(x, d)) > 0) Settings.Save();
                    bool bad = h.State == HealthState.Bad;
                    d.ResultText = resumed
                        ? L.T("Fortsetzen übersprungen: Gesundheitswerte auffällig", "Resume skipped: health values look bad")
                        : !automatic
                        ? L.T("Übersprungen: Gesundheitswerte auffällig", "Skipped: health values look bad")
                        : bad
                            ? L.T("Automatik übersprungen: Gesundheitswerte kritisch", "Automatic run skipped: health values critical")
                            : L.T("Automatik übersprungen: Gesundheitswerte auffällig (unter Zeitplan erlaubbar)", "Automatic run skipped: health values look bad (can be allowed under Schedule)");
                    skipped.Add(d.Name);
                }
            // reine Hitze sperrt nicht (kein Defekt), aber die Automatik schreibt nicht auf ein gerade zu warmes Laufwerk
            if (automatic)
                foreach (var (d, job) in jobs.ToList())
                    if (job is not (JobKind.Retrim or JobKind.Check) && d.Health is { Hot: true })
                    {
                        jobs.RemoveAll(j => j.Drive == d);
                        _hotPostponed = true;
                        _hotDrives.Add(d);
                        d.ResultText = L.T("Laufwerk zu warm, Pflege verschoben", "Drive too warm, maintenance postponed");
                    }
            // auch bei --exit: eine Aufgabe der Aufgabenplanung hat keine Konsole, sonst bliebe keine Spur
            if ((resumed || quiet) && !automatic && skipped.Count > 0)
                Notify?.Invoke(new Notice(NoticeKind.Warning, resumed ? L.T("Fortsetzen übersprungen", "Resume skipped") : L.T("Lauf übersprungen", "Run skipped"),
                    L.T($"{string.Join(", ", skipped)}: Die Gesundheitswerte sind auffällig. Bitte wichtige Daten sichern und den Lauf bei Bedarf selbst neu starten.",
                        $"{string.Join(", ", skipped)}: the health values look bad. Please back up important data and restart the run yourself if needed.")));
        }
    }

    /// <summary>Das Programm endet gerade (Herunterfahren, Beenden, Neustart): angehaltene Läufe bleiben zum Fortsetzen stehen.</summary>
    public bool ShuttingDown { get; set; }

    private bool _resumeTask;

    /// <summary>Aufrufe der Aufgabenplanung der Reihe nach (sonst kann das Löschen vor dem Anlegen fertig sein).</summary>
    private Task _resumeChain = Task.CompletedTask;

    /// <summary>Noch laufendes Anlegen oder Löschen der Aufgabe „Fortsetzen“ (vor dem Beenden abwarten).</summary>
    public Task ResumeTaskPending => _resumeChain;

    /// <summary>
    /// Beim Start mit wartenden Läufen: die Aufgabe nicht nur als vorhanden annehmen (fehlte sie, legte ein späteres SetResumeTask(true) sie nie an),
    /// sondern dem gewünschten Stand angleichen, auch eine übrig gebliebene entfernen, wenn Gimbo jetzt mit Windows startet.
    /// </summary>
    private void EnsureResumeTask()
    {
        _resumeTask = !(Settings.ResumeAfterRestart && !Settings.StartWithWindows);
        SetResumeTask(true);
    }

    /// <summary>Aufgabe „Fortsetzen“ nur, solange ein Lauf aktiv ist und Gimbo nicht ohnehin mit Windows startet.</summary>
    private void SetResumeTask(bool on)
    {
        if (Demo || App.ExePath.Length == 0) return;
        on &= Settings.ResumeAfterRestart && !Settings.StartWithWindows;
        if (on == _resumeTask) return;
        _resumeTask = on;
        QueueResumeTask(on);
    }

    private bool _resumeWarned;

    private void QueueResumeTask(bool on)
    {
        string exe = App.ExePath;
        _resumeChain = _resumeChain.ContinueWith(_ =>
        {
            string? err = WindowsTasks.SetResume(on, exe);
            // Windows 10 ohne Schutz: Gimbo startet nach dem Anmelden nicht selbst, weiter geht es erst beim nächsten Start; einmal sagen warum
            if (on && Core.Util.ProcessGuard.GuardMissing && WindowsTasks.RefusedAsUnsafe(err, exe) && !_resumeWarned)
            {
                _resumeWarned = true;
                Later(() => Notify?.Invoke(new Notice(NoticeKind.Info, L.T("Weiter erst beim nächsten Start", "Continues at the next start"), err)));
            }
            // portabel oder fremde Aufgabe (RefusedAsUnsafe) und fehlende Programmteile melden schon andere Stellen
            else if (on && err != null && !_resumeWarned && !WindowsTasks.RefusedAsUnsafe(err, exe) && !WindowsTasks.NeedsRepair(exe))
            {
                _resumeWarned = true;
                Later(() =>
                {
                    _resumeTask = false; // beim nächsten Lauf noch einmal versuchen
                    Notify?.Invoke(new Notice(NoticeKind.Warning, L.T("Fortsetzen nach einem Neustart nicht eingerichtet", "Resuming after a restart not set up"),
                        L.T($"Startet Windows mitten im Lauf neu, geht es erst weiter, wenn du Gimbo öffnest.\n{err}", $"If Windows restarts during a run, it only continues once you open Gimbo.\n{err}")));
                });
            }
        }, TaskScheduler.Default);
    }

    private void RemoveResumeTask()
    {
        if (Demo || App.ExePath.Length == 0) return;
        _resumeTask = false;
        QueueResumeTask(false);
    }

    /// <summary>Unterbrochene Läufe, deren Laufwerk beim Start fehlte oder beschäftigt war: werden später erneut versucht.</summary>
    private readonly List<PendingRun> _leftovers = new();

    /// <summary>Laufwerk des Eintrags; ein anderes Laufwerk unter demselben Buchstaben (andere Größe) zählt nicht, der Eintrag wartet dann bis zum Ablauf.</summary>
    private DriveViewModel? DriveOf(PendingRun p) => Drives.FirstOrDefault(d => IsFor(p, d));

    private static bool IsFor(PendingRun p, DriveViewModel d) => d.Letter.Equals(p.Drive, StringComparison.OrdinalIgnoreCase) && p.SameDisk(d.Info);

    /// <summary>Neustart gescheitert: gemerkte Läufe in dieser Sitzung fortsetzen, sobald ihr Laufwerk frei ist, statt sie als „gestoppt“ stehen zu lassen.</summary>
    public void RequeueInterrupted(AfterRunAction? after = null)
    {
        if (Demo || !Settings.ResumeAfterRestart) return;
        foreach (var p in Settings.Pending)
            if (!_leftovers.Contains(p) && DriveOf(p) is not { IsWorking: true }) _leftovers.Add(p);
        // wie nach dem gelungenen Neustart: gilt für den ersten weitergehenden Durchgang
        if (after != null && _leftovers.Count > 0) _resumeAfter = after;
    }

    /// <summary>Beim Start: Läufe fortsetzen, die beim letzten Mal mittendrin endeten (höchstens drei Tage alt).</summary>
    /// <param name="after">vor einem Update gewählte Danach-Aktion: gilt für die fortgesetzten Läufe, sobald sie starten</param>
    public async Task<bool> ResumePendingAsync(AfterRunAction? after = null)
    {
        _leftovers.Clear();
        if (!Settings.ResumeAfterRestart || !CanWork)
        {
            if (Settings.Pending.Count > 0)
            {
                Settings.Pending.Clear();
                Settings.Save();
            }
            RemoveResumeTask();
            return false;
        }
        // abgelaufene und nicht mehr unterstützte verwerfen; beschäftigte oder fehlende Laufwerke werden später erneut versucht
        int before = Settings.Pending.Count;
        Settings.Pending.RemoveAll(p => p.Expired(DateTime.Now) || DriveOf(p) is { Supported: false });
        if (Settings.Pending.Count != before) Settings.Save();
        if (AnyRunning)
        {
            // es läuft schon etwas (z. B. die geplante Pflege): nicht dazwischenfunken, ResumeLeftovers übernimmt danach
            _leftovers.AddRange(Settings.Pending);
            if (Settings.Pending.Count > 0) EnsureResumeTask();
            else RemoveResumeTask(); // alles abgelaufen: die Aufgabe auch wirklich entfernen
            return false;
        }
        var jobs = Settings.Pending.Select(p => (Run: p, Drive: DriveOf(p))).Where(x => x.Drive is { IsWorking: false }).ToList();
        _leftovers.AddRange(Settings.Pending.Where(p => jobs.All(j => !ReferenceEquals(j.Run, p))));
        if (jobs.Count == 0)
        {
            // nichts fortzusetzen: eine übrig gebliebene Aufgabe „Fortsetzen“ entfernen, aber nur, wenn auch nichts mehr wartet
            if (Settings.Pending.Count == 0) RemoveResumeTask();
            else EnsureResumeTask();
            return false;
        }
        EnsureResumeTask(); // wird nach getaner Arbeit entfernt
        // nur für die jetzt weitergehenden Läufe; später fortgesetzte bekommen keine, sonst ginge der PC womöglich Tage später aus
        _resumeAfter = after;
        try { await StartResumedAsync(jobs.Select(j => (j.Run, j.Drive!)).ToList()); }
        finally { _resumeAfter = null; }
        return true;
    }

    /// <summary>Warten noch unterbrochene Läufe darauf, dass etwas anderes fertig wird?</summary>
    public bool HasLeftovers => _leftovers.Count > 0;

    /// <summary>Im Takt: übrig gebliebene unterbrochene Läufe starten, sobald ihr Laufwerk da und frei ist.</summary>
    public void ResumeLeftovers()
    {
        if (_leftovers.Count == 0 || ShuttingDown || Demo) return;
        // abgelaufen, nicht mehr unterstützt oder inzwischen anders erledigt (neuer Lauf auf dem Laufwerk): vergessen
        var expired = _leftovers.Where(p => p.Expired(DateTime.Now) || DriveOf(p) is { Supported: false }).ToList();
        if (expired.Count > 0)
        {
            Settings.Pending.RemoveAll(p => expired.Any(e => ReferenceEquals(e, p)));
            Settings.Save();
        }
        _leftovers.RemoveAll(p => expired.Any(e => ReferenceEquals(e, p)) || !Settings.Pending.Any(x => ReferenceEquals(x, p)));
        foreach (var p in _heatLeftovers.Keys.Where(p => !_leftovers.Contains(p)).ToList()) _heatLeftovers.Remove(p);
        if (_leftovers.Count == 0)
        {
            if (!AnyRunning && Settings.Pending.Count == 0) SetResumeTask(false);
            return;
        }
        // wartet „Danach“ auf Ruhe, bräche ein neuer Lauf Herunterfahren oder Ruhezustand ab; der Eintrag bleibt für danach
        if (!Settings.ResumeAfterRestart || !CanWork || AnyRunning || PowerWaits > 0) return;
        // ein mitten im Lauf verschwundenes Laufwerk erst, wenn es wirklich wieder eingesteckt ist
        var ready = _leftovers.Select(p => (Run: p, Drive: DriveOf(p)))
            .Where(x => !(_heatLeftovers.TryGetValue(x.Run, out var w) && DateTime.Now < w.At))
            .Where(x => x.Drive is { Supported: true, IsWorking: false } && !_vanished.Contains(x.Drive.Letter) && (!x.Drive.Vanished || Directory.Exists(x.Drive.Letter.TrimEnd('\\') + "\\")))
            .ToList();
        if (ready.Count == 0) return;
        _ = StartResumedAsync(ready.Select(x => (x.Run, x.Drive!)).ToList());
    }

    /// <summary>Unterbrochene Läufe starten; StartBatchAsync legt für sie neue Einträge an.</summary>
    private async Task StartResumedAsync(List<(PendingRun Run, DriveViewModel Drive)> jobs)
    {
        int stops = _stopGeneration;
        // nur aus der Warteliste nehmen; startet ein Laufwerk nicht (Beenden, zu warm), bleibt sein gespeicherter Eintrag stehen
        foreach (var (run, drive) in jobs) { _leftovers.Remove(run); _droppedBusy.Remove(drive); }
        // ein erneuter Versuch nach Hitze meldet sich nicht jedes Mal
        if (!jobs.All(j => _heatLeftovers.ContainsKey(j.Run)))
            Notify?.Invoke(new Notice(NoticeKind.Info, L.T("Unterbrochene Läufe gehen weiter", "Interrupted runs continue"),
                string.Join("\n", jobs.Select(j => $"{j.Drive.Name}: {new HistoryRow(new HistoryEntry { Job = j.Run.Job }).Job}"))
                + L.T("\nSchon Erledigtes bleibt erledigt, nur der Rest wird gemacht.", "\nWhat is done stays done, only the rest is handled.")));
        // die Rückfragen hat der Nutzer beim ursprünglichen Start schon beantwortet (evtl. sitzt jetzt niemand davor)
        var tasks = jobs.GroupBy(j => j.Run.Automatic).Select(g => StartBatchAsync(
            g.Select(j => (j.Drive, j.Run.Job)).ToList(), g.Key,
            g.Where(j => j.Run.Paths != null).ToDictionary(j => j.Drive, j => j.Run.Paths!), resumed: true,
            // beim Start setzen (danach liefe es schon zu spät); eine inzwischen selbst getroffene Wahl bleibt
            started: () =>
            {
                if (_resumeAfter is { } a && AfterThisRun == null) AfterThisRun = a;
                _resumeAfter = null; // nur dieses eine Mal
            }));
        var untils = new Dictionary<PendingRun, DateTime?>(ReferenceEqualityComparer.Instance);
        foreach (var (run, _) in jobs) untils[run] = _heatLeftovers.Remove(run, out var w) ? w.Until : null;
        await Task.WhenAll(tasks);
        // während der Vorbereitung anderweitig belegt (z. B. Analyse von Hand): später erneut versuchen, nicht erst beim nächsten Start
        var now = DateTime.Now;
        foreach (var (run, drive) in jobs)
        {
            bool hot = _hotDrives.Remove(DriveOf(run) ?? drive), busy = _droppedBusy.Remove(drive);
            var until = untils[run];
            if (ShuttingDown || !Settings.Pending.Any(p => ReferenceEquals(p, run)) || _leftovers.Contains(run)) continue;
            // inzwischen „Alle stoppen“: das gilt auch für die, die noch gar nicht starten konnten
            if (stops != _stopGeneration && (hot || busy)) { Forget([run]); continue; }
            // zu warm: nach der Wartezeit erneut, höchstens 6 h lang (danach beim nächsten Start)
            if (hot && AutoPlan.HeatRetry(now, until) is { } r)
            {
                _heatLeftovers[run] = r;
                _leftovers.Add(run);
            }
            else if (!hot && busy)
                _leftovers.Add(run);
        }
        if (!AnyRunning && Settings.Pending.Count == 0) SetResumeTask(false);
    }

    /// <summary>Vor einem Update gewählte Danach-Aktion für die beim Start fortgesetzten Läufe, bis der erste von ihnen startet.</summary>
    private AfterRunAction? _resumeAfter;

    /// <summary>Danach-Aktion nur für den laufenden Durchgang, null: keine eigene Wahl; wird mit seinem Ende vergessen.</summary>
    public AfterRunAction? AfterThisRun
    {
        get => _afterThisRun;
        set
        {
            // ohne laufenden Durchgang gilt die Wahl als Einstellung, sonst griffe sie Tage später bei einem anderen Durchgang
            if (value is { } v && !AnyRunning)
            {
                _afterThisRun = null;
                AfterRunIndex = (int)v;
                return;
            }
            // eigener Stempel für „nach einem Stopp gewählt“: auch dieselbe Wahl noch einmal zählt, die Einstellungsseite nicht
            if (value != null) _afterPicked = DateTime.Now;
            if (_afterThisRun == value) return;
            _afterThisRun = value;
            // nur eine Wahl stempelt: das Vergessen am Ende des Durchgangs setzte sonst „seit wann Ruhe“ auf jetzt
            if (value != null) _afterChosen = DateTime.Now;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AfterThisRunIndex));
        }
    }

    private AfterRunAction? _afterThisRun;

    /// <summary>Wann „Danach“ während des Laufs gewählt wurde: Ruhe am PC zählt erst ab da.</summary>
    private DateTime _afterChosen;

    /// <summary>Letzter Stopp durch den Nutzer: eine spätere Danach-Wahl gilt trotzdem.</summary>
    private DateTime _lastStop, _afterPicked;

    private DateTime QuietSince => _afterChosen > _batchStarted ? _afterChosen : _batchStarted;

    /// <summary>Danach-Aktion eines früheren Durchgangs, die noch wartet (App), sonst null.</summary>
    public Func<AfterRunAction?>? HeldAfter { get; set; }

    public void HeldAfterChanged() => RaiseAfterBar();

    /// <summary>Ohne eigene Wahl: was nach diesem Durchgang wirklich passiert (<see cref="AfterRunLogic.Shown"/>).</summary>
    private AfterRunAction AfterDefault =>
        AfterRunLogic.Shown(HeldAfter?.Invoke(), Settings.After, _outstanding > 0, _batchLightOnly || _batchIdleOnly || _batchResumedOnly);

    /// <summary>Ein Durchgang endet, ohne dass etwas startete: Ergebnis melden und eine Wahl für ihn vergessen.</summary>
    private void FinishEmpty(BatchOutcome outcome)
    {
        ForgetAfterIfIdle();
        BatchFinished?.Invoke(outcome);
    }

    /// <summary>
    /// Nichts läuft oder wird vorbereitet: eigene Danach-Aktion vergessen, sonst griffe sie unsichtbar bei einem späteren Durchgang.
    /// Eine noch wartende Aktion ersetzt sie vorher („Nichts“, während die Pflege noch prüfte, was zu tun ist).
    /// </summary>
    private void ForgetAfterIfIdle()
    {
        if (_outstanding > 0 || _preparing > 0 || AfterThisRun is not { } chosen) return;
        AfterRunChosen?.Invoke(chosen);
        AfterThisRun = null;
    }

    /// <summary>Danach-Aktion eines Durchgangs, der während einer Vorbereitung endete; wird nachgereicht, wenn daraus kein neuer Durchgang wird.</summary>
    private BatchOutcome? _deferredAfter;

    /// <summary>Nach dem Ende einer Vorbereitung (auf dem Oberflächen-Thread, nach einem gleich folgenden Start): wartende Danach-Aktion nachreichen.</summary>
    private void ReleaseDeferredAfter()
    {
        if (_deferredAfter is not { } o || _outstanding > 0 || _preparing > 0) return;
        _deferredAfter = null;
        if (!ShuttingDown) BatchFinished?.Invoke(o);
    }

    /// <summary>
    /// Gestoppt, während ein Danach wartete: als gestoppt nachreichen statt verwerfen, damit das Ende ohne Aktion durchläuft und
    /// zurückgehaltene Berichte freigibt (sonst gingen sie erst mit dem nächsten Lauf auf).
    /// </summary>
    private BatchOutcome? StoppedAfter() => _deferredAfter is { } o ? o with { Completed = 0, Stopped = true } : null;

    /// <summary>Laufwerke des laufenden Durchgangs: nur deren Stopp unterdrückt die Danach-Aktion.</summary>
    private readonly HashSet<DriveViewModel> _batchDrives = [];

    /// <summary>Gehört dieses Laufwerk zum laufenden oder vorbereiteten Durchgang (nicht eine Analyse von Hand daneben)?</summary>
    public bool PartOfRun(DriveViewModel d) => _batchDrives.Contains(d) || _preps.Any(p => p.Drive == null || p.Drive == d);

    private void FinishBatch()
    {
        bool automatic = _batchAutomatic;
        _keepAwake = false;
        Power.KeepAwake(false);
        if (!ShuttingDown && Settings.Pending.Count == 0) SetResumeTask(false);
        ClearAutoPause();
        List<(DriveViewModel Drive, JobKind Job, RunReport? Report)> results;
        lock (_batchResults) results = _batchResults.ToList();
        var done = results.Where(r => r.Report is { Cancelled: false } && r.Drive.State != DriveState.Failed).ToList();
        int failed = results.Count(r => r.Drive.State == DriveState.Failed);
        // einzelne Dateien oder ein Probelauf auf einem Laufwerk, auf dem Windows das nicht erlaubt (erst im Lauf erkannt): nicht „gestoppt“
        static bool NotPossible((DriveViewModel Drive, JobKind Job, RunReport? Report) r) =>
            r.Report is null && r.Drive.LastRunNotPossible && r.Drive.State != DriveState.Failed;
        int notPossible = results.Count(NotPossible);
        // ohne Bericht und nicht fehlgeschlagen: in der Warteschlange gestoppt
        int cancelled = results.Count(r => r.Drive.State != DriveState.Failed && r.Report is null or { Cancelled: true } && !NotPossible(r));
        int fine = done.Count(r => r.Report!.Job != JobKind.Retrim && r.Report.FilesMoved == 0);
        // TRIM und Prüfen ändern die Fragmentierung nicht (Prüfberichte haben keine Werte): sonst stünde dort „0 % → 0 %“
        string frag = done.Where(r => r.Report!.Job is not (JobKind.Retrim or JobKind.Check) && r.Report.FragMeasured).Select(r => $"{r.Drive.Letter} {Fmt.Percent(r.Report!.FragmentationBefore, 0)} → {Fmt.Percent(r.Report.FragmentationAfter, 0)}").FirstOrDefault() ?? "";
        var kind = failed + notPossible > 0 ? NoticeKind.Warning : NoticeKind.Done;
        string title = notPossible > 0 && done.Count == 0 && cancelled == 0 && failed == 0 ? L.T("Nicht möglich", "Not possible")
            : cancelled > 0 && done.Count == 0 ? L.T("Gestoppt", "Stopped")
            : failed + notPossible > 0 ? L.T("Fertig mit Problemen", "Done with problems")
            : L.T("Pflege fertig", "Maintenance done");
        string text = string.Join("\n", results.Select(r => $"{r.Drive.Name}: {r.Drive.ResultText}"));
        Notify?.Invoke(new Notice(kind, title, text)
        {
            Counts = new RunCounts(done.Count - fine, fine, cancelled, failed + notPossible, frag),
            Extra = Settings.ReportAutoSave ? (L.T("Berichte", "Reports"), Services.Notifier.ActionReports) : null,
        });
        StatusLine = title;
        LoadHistory();
        var after = AfterThisRun;
        var quietSince = QuietSince;
        bool stopped = AfterRunLogic.Stopped(_userStopped, cancelled, after, _afterPicked, _lastStop, _batchStarted);
        bool filesOnly = results.Count > 0 && results.All(r => r.Job == JobKind.Files);
        bool noAfter = AfterRunLogic.Blocked(after, stopped, filesOnly, _batchIdleOnly || _batchResumedOnly || _batchLightOnly);
        // Berichte nur nach selbst gestartetem Durchgang öffnen, nicht nach einzelnen Dateien, beim Beenden oder mit --exit
        bool userRun = !automatic && !_batchIdleOnly && !_batchResumedOnly && !_batchQuiet && !filesOnly && !ShuttingDown;
        var plannedAfter = AfterRunLogic.Decide(after, Settings.After, noAfter, done.Count);
        // zurückgehaltene Berichte eines früheren selbst gestarteten Durchgangs: dessen Regeln, außer der neue ist automatisch
        // ein automatischer Durchgang lässt sie liegen: über sie entscheidet die Danach-Aktion des Laufs von Hand (nachgeholtes Herunterfahren)
        var held = automatic ? [] : _heldReports ?? [];
        if (!automatic) _heldReports = null;
        var mine = AutoSaveReports(done.Select(r => r.Drive).Distinct(), open: userRun && plannedAfter != AfterRunAction.CloseApp);
        bool show = userRun || held.Count > 0 && !automatic && !ShuttingDown;
        var reports = userRun ? held.Concat(mine).ToList() : held;
        // soll der PC danach schlafen oder ausgehen, erst zeigen, falls das ausfällt (ReleaseHeldReports)
        if (show && plannedAfter is AfterRunAction.Sleep or AfterRunAction.Hibernate or AfterRunAction.Shutdown)
            _heldReports = reports.Count > 0 ? reports : null;
        else if (show && plannedAfter == AfterRunAction.Nothing) OpenReports(reports);
        // wird noch etwas vorbereitet, nicht mittendrin herunterfahren: die eigene Wahl gilt für den daraus entstehenden Durchgang
        bool preparing = _preparing > 0;
        int completed = noAfter || preparing ? 0 : done.Count;
        if (!preparing) AfterThisRun = null;
        OnPropertyChanged(nameof(AfterThisRunIndex));
        _userStopped = false;
        _batchDrives.Clear();
        BatchFinished?.Invoke(new BatchOutcome(automatic, completed, stopped, _batchIdleOnly, _batchLightOnly, quietSince, after));
        // die Danach-Aktion nachreichen, falls aus der Vorbereitung kein neuer Durchgang wird (sonst ginge sie verloren)
        _deferredAfter = preparing && !noAfter && done.Count > 0
            ? new BatchOutcome(automatic, done.Count, false, _batchIdleOnly, _batchLightOnly, quietSince, after)
            : null;
    }

    /// <summary>Pausen der Automatik vergessen (Durchgang zu Ende oder vom Nutzer gestoppt).</summary>
    private void ClearAutoPause()
    {
        _autoPaused = false;
        _batteryPaused = false;
        _autoPausedDrives.Clear();
        _batteryPausedDrives.Clear();
        _batterySeen.Clear();
    }

    /// <summary>Alles melden, was davon abhängt, ob ein Durchgang läuft oder vorbereitet wird (Leiste, „Alle pausieren“).</summary>
    private void RaiseRunState()
    {
        if (!AnyRunning) _pausePrepared = false;
        OnPropertyChanged(nameof(AnyRunning));
        RaiseAfterBar();
        RaisePauseAll();
    }

    /// <summary>Vorbereitung beginnen (Analyse vor der Pflege, Start-Layout, Rückfragen): zählt als „läuft“, „Stoppen“ bricht sie ab.</summary>
    private CancellationTokenSource BeginPrep(DriveViewModel? d)
    {
        var cts = new CancellationTokenSource();
        _preps.Add((cts, d));
        _preparing++;
        RaiseRunState();
        return cts;
    }

    private void EndPrep(CancellationTokenSource cts)
    {
        _preps.RemoveAll(p => p.Cts == cts);
        cts.Dispose();
        _preparing--;
        RaiseRunState();
        if (_preparing == 0 && _deferredAfter != null) Later(ReleaseDeferredAfter);
    }

    [RelayCommand]
    private void PauseSelected()
    {
        if (Selected is not { } d) return;
        bool resume = d.IsPaused;
        d.PauseResume();
        // wie „Alle pausieren“, nur für dieses Laufwerk: von Hand pausiert setzt die Automatik nicht fort, von Hand fortgesetzt pausiert sie nicht wieder
        _autoPausedDrives.Remove(d);
        _batteryPausedDrives.Remove(d);
        if (resume) _autoJobs.Remove(d);
        if (resume) _pausePrepared = false; // „Alle pausieren“ gilt damit nicht mehr
        // im Akkubetrieb von Hand fortgesetzt: die Akku-Prüfung soll es nicht gleich wieder anhalten
        if (resume && OnBattery()) _batterySeen.Add(d);
    }

    [RelayCommand]
    private void StopSelected()
    {
        if (Selected is not { } d) return;
        // gehört das Laufwerk zum laufenden Durchgang, folgt keine Danach-Aktion (Herunterfahren usw.)
        if (_outstanding > 0 && d.IsWorking && _batchDrives.Contains(d))
        {
            _userStopped = true;
            _lastStop = DateTime.Now;
        }
        foreach (var (cts, drive) in _preps.ToList())
            if (drive == d) { cts.Cancel(); _deferredAfter = StoppedAfter(); } // wer stoppt, will weiterarbeiten: kein nachgereichtes Danach
        d.Stop();
    }

    /// <summary>Läuft noch etwas, das sich anhalten lässt? Dann pausiert der Knopf, sonst setzt er fort.</summary>
    private bool AnyPausableRunning => Drives.Any(d => d.State == DriveState.Running && d.CanPause);

    public string PauseAllLabel => AnyPausableRunning || !AnyPaused ? L.T("Alle pausieren", "Pause all") : L.T("Alle fortsetzen", "Resume all");

    public Wpf.Ui.Controls.SymbolRegular PauseAllSymbol => AnyPausableRunning || !AnyPaused ? Wpf.Ui.Controls.SymbolRegular.Pause24 : Wpf.Ui.Controls.SymbolRegular.Play24;

    public bool CanPauseAll => AnyPausableRunning || AnyPaused;

    private void RaisePauseAll()
    {
        OnPropertyChanged(nameof(PauseAllLabel));
        OnPropertyChanged(nameof(PauseAllSymbol));
        OnPropertyChanged(nameof(CanPauseAll));
    }

    /// <summary>Läufe des aktuellen Durchgangs insgesamt (0 ohne Durchgang) und davon fertig (für den Infobereich).</summary>
    public int BatchTotal => _outstanding > 0 ? _batchTotal : 0;

    public int BatchDone => _batchDone;

    /// <summary>Von der Automatik pausiert, weil der PC benutzt wird.</summary>
    public bool AutoPaused => _autoPaused;

    public bool BatteryPaused => _batteryPaused;

    /// <summary>„Alle pausieren“ während einer Vorbereitung: was sie startet, beginnt pausiert.</summary>
    private bool _pausePrepared;

    [RelayCommand]
    public void PauseAll()
    {
        bool anyActive = AnyPausableRunning;
        var running = Drives.Where(d => d.IsRunning).ToList();
        // noch wartende oder erst eingelesene Laufwerke des Durchgangs gehören dazu, sonst fingen sie trotz Pause an
        _pausePrepared = anyActive && _preparing > 0;
        foreach (var d in Drives) d.StartPaused = anyActive && _batchDrives.Contains(d) && d.IsWorking && !d.IsPaused && !d.CanPause;
        foreach (var d in running)
        {
            if (anyActive) d.Pause(); else d.Resume();
        }
        if (anyActive)
        {
            ClearAutoPause();
            StatusLine = L.T("Vom Nutzer pausiert", "Paused by user");
        }
        else
        {
            // Fortsetzen: der Nutzer übernimmt, die Pause bei PC-Nutzung greift für diese Läufe nicht mehr
            // _autoPaused/_batteryPaused bleiben gesetzt, sonst pausiert die Automatik im nächsten Takt gleich wieder
            _autoJobs.ExceptWith(running);
            _autoPausedDrives.Clear();
            _batteryPausedDrives.Clear();
            // „Alle pausieren“ davor hat vergessen, was im Akkubetrieb schon weiterlaufen durfte
            if (OnBattery()) _batterySeen.UnionWith(running);
        }
    }

    [RelayCommand]
    public void StopAll()
    {
        _stopGeneration++;
        if (_outstanding > 0 || _preparing > 0)
        {
            _userStopped = true;
            _lastStop = DateTime.Now;
        }
        _pausePrepared = false;
        // auch wartende unterbrochene Läufe: „Alle stoppen“ heißt, danach startet nichts mehr von selbst (abgesteckte Laufwerke bleiben vorgemerkt)
        if (!ShuttingDown) _heatRetry.Clear();
        if (!ShuttingDown) Forget(_leftovers.Where(p => DriveOf(p) != null).ToList());
        // Vorbereitungen abbrechen: nach der laufenden Analyse bzw. dem Start-Layout startet nichts mehr
        foreach (var (cts, _) in _preps.ToList()) cts.Cancel();
        _deferredAfter = StoppedAfter(); // wer stoppt, will weiterarbeiten: auch kein nachgereichtes Danach (Schließen, Herunterfahren)
        foreach (var d in Drives.Where(d => d.IsWorking)) d.Stop();
        ClearAutoPause();
    }

    /// <summary>Unterbrochene Läufe nicht mehr fortsetzen.</summary>
    private void Forget(List<PendingRun> runs)
    {
        if (runs.Count == 0) return;
        foreach (var p in runs)
        {
            _leftovers.Remove(p);
            _heatLeftovers.Remove(p);
        }
        if (Settings.Pending.RemoveAll(p => runs.Any(r => ReferenceEquals(r, p))) > 0) Settings.Save();
        if (!AnyRunning && Settings.Pending.Count == 0) SetResumeTask(false);
    }

    /// <summary>Neue Laufwerke aufnehmen und verschwundene entfernen, ohne laufende Läufe zu stören; ein arbeitendes Laufwerk bleibt stehen.</summary>
    public void SyncDrives() => _ = SyncDrivesAsync();

    private int _syncGeneration;

    private async Task SyncDrivesAsync()
    {
        if (Demo) return;
        int gen = ++_syncGeneration;
        List<VolumeInfo> now;
        // eine anlaufende oder kranke Platte hält die Abfrage Sekunden lang auf: nicht im UI-Thread
        try { now = await Task.Run(DriveProbe.ListDrives); }
        catch { return; }
        if (gen != _syncGeneration) return; // ein neuerer Abgleich läuft schon
        var reportDrive = ReportDrive?.Letter;
        bool changed = false;
        foreach (var d in Drives.ToList())
        {
            var info = now.FirstOrDefault(i => i.Letter.Equals(d.Letter, StringComparison.OrdinalIgnoreCase));
            // derselbe Datenträger: gleiche Größe, gleiches Dateisystem und (wenn bekannt) dieselbe Platte
            bool same = info != null && info.TotalBytes == d.Info.TotalBytes && info.FileSystem == d.Info.FileSystem
                        && (info.DiskNumber == d.Info.DiskNumber || info.DiskNumber < 0 || d.Info.DiskNumber < 0);
            if (d.IsWorking)
            {
                // arbeitet: bleibt stehen, aber nach dem Lauf erneut abgleichen (sonst bleibt es als Geist in der Liste)
                if (!same)
                {
                    _resyncPending = true;
                    if (info == null) _vanished.Add(d.Letter);
                }
                continue;
            }
            if (same)
            {
                if (_vanished.Remove(d.Letter))
                {
                    // fehlte während eines Laufs und ist wieder da: alte Karte und Fehlerzustand nicht weiterverwenden
                    d.Model = null;
                    if (d.State == DriveState.Failed) d.State = DriveState.Idle;
                }
                if (info != d.Info) d.RefreshInfo(info!);
                continue;
            }
            _vanished.Remove(d.Letter);
            d.PropertyChanged -= OnDriveChanged;
            Drives.Remove(d);
            changed = true;
        }
        foreach (var info in now)
        {
            if (Drives.Any(d => d.Letter.Equals(info.Letter, StringComparison.OrdinalIgnoreCase))) continue;
            DriveViewModel vm = null!;
            vm = new DriveViewModel(info, () => new WindowsVolume(vm.Info), false);
            int at = 0;
            while (at < Drives.Count && string.Compare(Drives[at].Letter, vm.Letter, StringComparison.OrdinalIgnoreCase) < 0) at++;
            Drives.Insert(at, vm);
            vm.PropertyChanged += OnDriveChanged;
            _ = vm.LoadHealthAsync();
            changed = true;
        }
        if (!changed) return;
        KeepReportDrive(reportDrive);
        if (Selected == null || !Drives.Contains(Selected))
            Selected = Drives.FirstOrDefault(d => d.IsHdd && d.Supported) ?? Drives.FirstOrDefault(d => d.Supported) ?? Drives.FirstOrDefault();
        ApplyKnown();
    }

    [RelayCommand]
    private async Task RefreshDrives()
    {
        // während eines Laufs oder seiner Vorbereitung nur abgleichen, laufende bleiben unberührt
        if (AnyRunning || Drives.Any(d => d.IsWorking))
        {
            SyncDrives();
            return;
        }
        List<VolumeInfo>? now = null;
        // eine anlaufende Platte hält die Abfrage Sekunden lang auf: nicht im UI-Thread (wie SyncDrivesAsync)
        if (!Demo)
            try { now = await Task.Run(DriveProbe.ListDrives); }
            catch { return; }
        // inzwischen gestartet: nicht mehr alles neu aufbauen
        if (AnyRunning || Drives.Any(d => d.IsWorking))
        {
            SyncDrives();
            return;
        }
        var keep = Selected?.Letter;
        // was schon eingelesen war, wird wieder eingelesen (der Knopf ist ausdrücklich „neu laden“)
        var analysed = Drives.Where(d => d.Model != null || d.Blocked).Select(d => d.Letter).ToHashSet();
        LoadDrives(now);
        Selected = Drives.FirstOrDefault(d => d.Letter == keep) ?? Selected;
        if (CanWork && !Settings.AnalyzeOnStart) _ = AnalyzeLettersAsync(analysed);
    }

    private async Task AnalyzeLettersAsync(HashSet<string> letters)
    {
        int gen = _stopGeneration;
        foreach (var d in Drives.Where(d => letters.Contains(d.Letter)).OrderByDescending(d => d == Selected).ToList())
        {
            if (gen != _stopGeneration || ShuttingDown) break; // „Alle stoppen“ oder Beenden: keine weiteren Laufwerke
            if (d.Model == null && d.Supported && !d.IsWorking) await d.AnalyzeAsync(Settings);
        }
    }

    [RelayCommand]
    private void Navigate(string page) => NavigateRequested?.Invoke(page);

    /// <summary>Fenster auf die ursprüngliche Größe und mittig auf seinen Bildschirm zurücksetzen (erledigt das Fenster).</summary>
    public event Action? ResetWindowRequested;

    [RelayCommand]
    private void ResetWindow() => ResetWindowRequested?.Invoke();

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public int BatteryLifeTime, BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);

    private static bool OnBattery() => GetSystemPowerStatus(out var ps) && ps.ACLineStatus == 0;

    private bool _batteryPaused;

    private void CheckBattery()
    {
        if (Demo) return;
        if (!Settings.PauseOnBattery)
        {
            // Pause bei Akku inzwischen ausgeschaltet: was der Akku angehalten hat, geht gleich weiter
            if (_batteryPaused)
            {
                foreach (var d in _batteryPausedDrives.Where(d => d.IsPaused && !_autoPausedDrives.Contains(d))) d.Resume();
                _batteryPausedDrives.Clear();
                _batterySeen.Clear();
                _batteryPaused = false;
                StatusLine = L.T("Pause bei Akku aus: geht weiter", "Pause on battery off: resumed");
            }
            return;
        }
        bool battery = OnBattery();
        // ein beendeter Lauf zählt nicht mehr als behandelt: startet das Laufwerk neu, wird es wieder pausiert
        _batterySeen.RemoveWhere(d => !d.IsWorking);
        if (battery)
        {
            // nur Anhaltbares (in der Vorbereitung gibt es nichts zu pausieren); später Startendes pausiert der nächste Takt
            var fresh = Drives.Where(d => d.State == DriveState.Running && d.CanPause && !d.IsPaused && !_batterySeen.Contains(d)).ToList();
            if (fresh.Count == 0) return;
            foreach (var d in fresh)
            {
                d.Pause();
                _batteryPausedDrives.Add(d);
                _batterySeen.Add(d);
            }
            _batteryPaused = true;
            StatusLine = L.T("Akkubetrieb: pausiert", "On battery: paused");
        }
        else if (_batteryPaused)
        {
            // nur fortsetzen, was der Akku pausiert hat (nicht, was der Nutzer selbst angehalten hat)
            foreach (var d in _batteryPausedDrives.Where(d => d.IsPaused && !_autoPausedDrives.Contains(d))) d.Resume();
            _batteryPausedDrives.Clear();
            _batterySeen.Clear();
            _batteryPaused = false;
            StatusLine = L.T("Netzbetrieb: geht weiter", "On mains power: resumed");
        }
    }

    /// <summary>Automatische Läufe pausieren, solange jemand am PC arbeitet oder ein Vollbild läuft.</summary>
    private void CheckUserPresence()
    {
        if (Demo) return;
        if (!Settings.PauseWhenUserActive && _autoPaused)
        {
            // Pause bei PC-Nutzung inzwischen ausgeschaltet: was sie angehalten hat, geht gleich weiter
            foreach (var d in _autoPausedDrives.Where(d => d.IsPaused && !_batteryPausedDrives.Contains(d))) d.Resume();
            _autoPausedDrives.Clear();
            _autoPaused = false;
            StatusLine = L.T("Pause bei PC-Nutzung aus: geht weiter", "Pause on PC use off: resumed");
            return;
        }
        // nur Läufe von Zeitplan und Leerlauf; was der Nutzer selbst startet, läuft weiter
        if ((_autoJobs.Count == 0 && !_autoPaused) || !Settings.PauseWhenUserActive) return;
        string? busy = UserPresence.BusyReason(Settings.PauseOnFullscreen);
        if (busy != null)
        {
            // nur Anhaltbares, später Startendes pausiert der nächste Takt; vom Nutzer fortgesetzte sind nicht mehr in _autoJobs
            var fresh = _autoJobs.Where(d => d.State == DriveState.Running && d.CanPause && !d.IsPaused && !_autoPausedDrives.Contains(d)).ToList();
            if (fresh.Count == 0) return;
            foreach (var d in fresh)
            {
                d.Pause();
                _autoPausedDrives.Add(d);
            }
            if (!_autoPaused) StatusLine = L.T("Pausiert: PC wird benutzt", "Paused: PC in use");
            _autoPaused = true;
        }
        else if (busy == null && _autoPaused)
        {
            foreach (var d in _autoPausedDrives.Where(d => d.IsPaused && !_batteryPausedDrives.Contains(d))) d.Resume();
            _autoPausedDrives.Clear();
            _autoPaused = false;
            StatusLine = L.T("PC frei: geht weiter", "PC free: resumed");
        }
    }

    /// <summary>Ausgefallene Leerlauf-Pflege (zu warm, kein Laufwerk) nicht vor diesem Zeitpunkt neu versuchen.</summary>
    private DateTime _idleRetryAfter;

    /// <summary>Nach einem kurzen Lauf warten Energiesparen/Herunterfahren auf Ruhe (App.WaitForQuietAsync).</summary>
    public int PowerWaits { get; set; }

    /// <summary>Eine Zeitplan-Pflege wartet auf ihren Start (App.AutoAfterAnalysisAsync): der Leerlauf darf ihr nicht zuvorkommen.</summary>
    public bool SchedulePending { get; set; }

    /// <summary>Im Leerlauf höchstens so oft wie eingestellt (täglich, wöchentlich, monatlich) automatisch pflegen.</summary>
    private void CheckIdleAutomation()
    {
        if (PowerWaits > 0 || SchedulePending || _heatRetrying) return;
        // auch nicht, solange eine Platte noch eingelesen wird (sie fiele sonst bis zum nächsten Termin aus der Pflege) oder beim Beenden
        if (!Settings.IdleAutomation || Demo || !CanWork || AnyRunning || ShuttingDown || Drives.Any(d => d.State == DriveState.Analyzing)) return;
        if (DateTime.Now < _idleRetryAfter) return;
        if (!ScheduleCheck.IdleDue(Settings, DateTime.Now)) return;
        if (OnBattery()) return;
        if (UserPresence.QuietTime() < TimeSpan.FromMinutes(Math.Max(AppSettings.MinIdleMinutes, Settings.IdleMinutes))) return;
        if (Settings.PauseOnFullscreen && UserPresence.FullscreenApp() != null) return;
        if (OtherSessions.InUse()) return;
        _ = RunAutomaticAsync("idle");
    }
}
