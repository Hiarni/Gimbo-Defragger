using System.Collections.ObjectModel;
using System.ComponentModel;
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

public sealed record StatRow(string Label, string Value, string? Hint = null);

public sealed record LegendItem(ClusterKind Kind, string Name, string Percent, string Description)
{
    public Brush Brush => Palette.BrushOf(Kind);
}

public sealed record FragmentedRow(string Name, string Folder, int Fragments, string Size)
{
    public string FragmentsText => L.T($"{Fragments} Teile", $"{Fragments} pieces");
}

public sealed record HealthRow(string Label, string Value, UiTone Tone = UiTone.Neutral, string Tip = "");

/// <summary>Ergebnis eines Durchgangs: automatisch gestartet (Zeitplan/Leerlauf) und wie viele Läufe wirklich fertig wurden.</summary>
public sealed record BatchOutcome(bool Automatic, int Completed);

public sealed partial class MainViewModel : ObservableObject
{
    private readonly DispatcherTimer _tick;
    private readonly Dictionary<int, SemaphoreSlim> _diskGates = new();
    private int _cells = 4000;
    private int _tickCount;
    // Durchgang: offene Läufe werden gezählt; erst bei 0 ist er fertig (auch wenn ein Laufwerk zwischendurch neu einliest)
    private int _outstanding;
    private int _preparing;
    private bool _batchAutomatic;
    private bool _batchActive => _outstanding > 0;
    private int _batchTotal, _batchDone;
    private readonly List<(DriveViewModel Drive, RunReport? Report)> _batchResults = new();
    /// <summary>Laufwerke, die gerade automatisch (Zeitplan/Leerlauf) gepflegt werden.</summary>
    private readonly HashSet<DriveViewModel> _autoJobs = new();
    /// <summary>Von der Automatik pausiert (PC in Benutzung bzw. Akku); nur diese werden wieder fortgesetzt.</summary>
    private readonly HashSet<DriveViewModel> _autoPausedDrives = new(), _batteryPausedDrives = new();
    private bool _autoPaused;

    public MainViewModel(AppSettings settings, bool demo)
    {
        Settings = settings;
        Demo = demo;
        _tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _tick.Tick += (_, _) => Tick();
        _tick.Start();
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

    public ObservableCollection<FragmentedRow> TopFragmented { get; } = new();

    public ObservableCollection<HealthRow> HealthRows { get; } = new();

    /// <summary>Die Karte des gewählten Laufwerks hat sich geändert.</summary>
    public event Action<ClusterMap?>? MapChanged;

    /// <summary>Hinweis an den Nutzer (Benachrichtigung).</summary>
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

    public string CheckedText => CheckedCount == 0
        ? L.T("Laufwerke ankreuzen, um mehrere auf einmal zu pflegen", "Tick drives to maintain several at once")
        : L.T($"{CheckedCount} ausgewählt", $"{CheckedCount} selected");

    public string RunningText
    {
        get
        {
            int n = RunningCount;
            if (n == 0) return L.T("Bereit", "Ready");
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
            bool on = value != false;
            foreach (var d in Drives.Where(d => d.Supported)) d.IsChecked = on;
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
            OnPropertyChanged();
        }
    }

    /// <summary>Aussehen der Kästchen.</summary>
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

    public bool PrimaryIsTrim => Selected?.CanTrim == true;

    public bool CanStartSelected => Selected is { Supported: true, IsWorking: false } && CanWork;

    public bool SelectedRunning => Selected?.IsRunning == true;

    public string SelectedTitle => Selected == null ? "" : $"{Selected.Letter}  {Selected.Title}";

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

    // ================= Laufwerke =================

    private void LoadDrives()
    {
        foreach (var d in Drives) d.PropertyChanged -= OnDriveChanged;
        Drives.Clear();
        if (Demo)
        {
            foreach (var d in DemoDrives()) Drives.Add(d);
        }
        else
        {
            foreach (var info in DriveProbe.ListDrives())
            {
                var i = info;
                Drives.Add(new DriveViewModel(i, () => new WindowsVolume(i), false));
            }
        }
        OnPropertyChanged(nameof(DrivesCountText));
        foreach (var d in Drives)
        {
            d.PropertyChanged += OnDriveChanged;
            _ = d.LoadHealthAsync();
        }
        Selected = Drives.FirstOrDefault(d => d.Letter.Equals(Settings.LastDrive, StringComparison.OrdinalIgnoreCase))
            ?? Drives.FirstOrDefault(d => d.IsHdd && d.Supported)
            ?? Drives.FirstOrDefault(d => d.Supported)
            ?? Drives.FirstOrDefault();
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
        var old = Settings.Known.GetValueOrDefault(d.Letter);
        if (old != null && Math.Abs(old.Fragmentation - s.Fragmentation) < 0.0005 && old.TotalBytes == d.Info.TotalBytes
            && DateTime.Now - old.Time < TimeSpan.FromHours(1)) return;
        var k = new KnownDrive(s.Fragmentation, DateTime.Now, d.Info.TotalBytes);
        Settings.Known[d.Letter] = k;
        d.Known = k;
        Settings.Save();
    }

    private async Task AnalyzeMissingAsync()
    {
        foreach (var d in Drives.OrderByDescending(d => d == Selected).ToList())
            if (d.Model == null && d.Supported && !d.IsWorking) await d.AnalyzeAsync(Settings);
    }

    private static IEnumerable<DriveViewModel> DemoDrives()
    {
        var specs = new[]
        {
            // 64-KB-Cluster: mit überschaubar vielen Clustern realistische Größen
            new SimDemo.Options { Root = @"C:\", Label = L.T("System", "System"), Media = MediaKind.Ssd, Model = "Demo NVMe SSD", Bus = "NVMe", ClusterSize = 65536, TotalClusters = 1_900_000, Files = 9000, Fill = 0.55, Churn = 0.15, Seed = 4 },
            new SimDemo.Options { Root = @"D:\", Label = L.T("Daten", "Data"), Media = MediaKind.Hdd, Model = "Demo HDD 7200", Bus = "SATA", ClusterSize = 65536, TotalClusters = 3_800_000, Files = 14000, Fill = 0.64, Churn = 0.28, Seed = 7, LargeShare = 0.012 },
            new SimDemo.Options { Root = @"E:\", Label = L.T("Archiv", "Archive"), Media = MediaKind.Hdd, Model = "Demo HDD 5400", Bus = "USB", ClusterSize = 65536, TotalClusters = 2_400_000, Files = 6000, Fill = 0.78, Churn = 0.12, Seed = 21, LargeShare = 0.01 },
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
                OnPropertyChanged(nameof(CheckedCount));
                OnPropertyChanged(nameof(HasChecked));
                OnPropertyChanged(nameof(CheckedText));
                OnPropertyChanged(nameof(AllChecked));
                break;
            case nameof(DriveViewModel.State):
                OnPropertyChanged(nameof(RunningCount));
                OnPropertyChanged(nameof(RunningText));
                OnPropertyChanged(nameof(AnyRunning));
                OnPropertyChanged(nameof(AnyPaused));
                if (d == Selected)
                {
                    OnPropertyChanged(nameof(CanStartSelected));
                    OnPropertyChanged(nameof(SelectedRunning));
                    OnPropertyChanged(nameof(SelectedAnalyzing));
                    if (d.Model == null) RefreshStats(full: true);
                }
                RememberStats(d);
                break;
            case nameof(DriveViewModel.Stats):
                RememberStats(d);
                if (d == Selected && d.Blocked) RefreshSelected();
                break;
            case nameof(DriveViewModel.Model) when d == Selected:
                RefreshSelected();
                break;
            case nameof(DriveViewModel.Health) when d == Selected:
                RefreshHealth();
                break;
        }
    }

    partial void OnSelectedChanged(DriveViewModel? value)
    {
        if (value != null) Settings.LastDrive = value.Letter;
        OnPropertyChanged(nameof(PrimaryIsTrim));
        OnPropertyChanged(nameof(CanStartSelected));
        OnPropertyChanged(nameof(SelectedRunning));
        OnPropertyChanged(nameof(SelectedTitle));
        OnPropertyChanged(nameof(SelectedAnalyzing));
        RefreshSelected();
    }

    public ClusterMap? RequestMap(int cells)
    {
        _cells = Math.Max(1, cells);
        var m = Selected?.Model;
        if (m == null) return null;
        var map = m.BuildMap(_cells);
        UpdateMapInfo(map);
        return map;
    }

    private void UpdateMapInfo(ClusterMap? map)
    {
        if (map == null || Selected == null) { MapInfo = ""; return; }
        long bytes = map.PerCell * Selected.Info.ClusterSize;
        MapInfo = L.T($"  ·  {Fmt.Number(map.Cells)} Kästchen · je {Fmt.Bytes(bytes)}", $"  ·  {Fmt.Number(map.Cells)} blocks · {Fmt.Bytes(bytes)} each");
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
            Recommendation = d.Known is { } k && d.State != DriveState.Analyzing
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
            new(L.T("Dateien", "Files"), Fmt.Number(s.Files), L.T($"{Fmt.Number(s.Folders)} Ordner", $"{Fmt.Number(s.Folders)} folders")),
            new(L.T("Fragmentiert", "Fragmented"), Fmt.Number(s.FragmentedFiles), Fmt.Bytes(s.Bytes(s.FragmentedClusters))),
            new(L.T("Überzählig", "Extra pieces"), Fmt.Number(s.ExcessFragments), L.T("Teile", "pieces")),
            new(L.T("Frei", "Free"), Fmt.Bytes(s.Bytes(s.FreeClusters)), Fmt.Percent((double)s.FreeClusters / Math.Max(1, model.TotalClusters), 0)),
            new(L.T("Freie Lücken", "Free gaps"), Fmt.Number(s.FreeGaps), L.T($"größte {Fmt.Bytes(s.Bytes(s.LargestGap))}", $"largest {Fmt.Bytes(s.Bytes(s.LargestGap))}")),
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
        Fragmentation = s.Fragmentation;
        FragmentationText = Fmt.Percent(s.Fragmentation);
        if (d.IsSsd)
        {
            (FragmentationVerdict, VerdictTone) = s.Fragmentation < 0.02
                ? (L.T("Bestens in Ordnung", "In great shape"), UiTone.Ok)
                : (L.T("Für eine SSD unkritisch", "No issue for an SSD"), UiTone.Info);
            Recommendation = L.T("TRIM hält die SSD schnell. Defragmentiert werden nur sehr zersplitterte Dateien.", "TRIM keeps the SSD fast. Only heavily split files get defragmented.");
            return;
        }
        (FragmentationVerdict, VerdictTone) = s.Fragmentation switch
        {
            < 0.02 => (L.T("Bestens in Ordnung", "In great shape"), UiTone.Ok),
            < 0.08 => (L.T("Leicht fragmentiert", "Slightly fragmented"), UiTone.Warn),
            _ => (L.T("Stark fragmentiert", "Heavily fragmented"), UiTone.Error),
        };
        Recommendation = AutoPlan.Choose(d.Info, s, Settings) == JobKind.Optimize || s.Fragmentation >= 0.02
            ? L.T("Empfohlen: Optimieren", "Recommended: optimize")
            : L.T("Keine Optimierung nötig", "No optimization needed");
    }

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
        if (items.Count == Legend.Count && items.Select(i => i.Kind).SequenceEqual(Legend.Select(i => i.Kind)))
        {
            for (int i = 0; i < items.Count; i++)
                if (Legend[i] != items[i]) Legend[i] = items[i];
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
        if (h.Temperature is { } t) HealthRows.Add(new(L.T("Temperatur", "Temperature"), $"{t} °C", t >= 55 ? UiTone.Warn : UiTone.Neutral, SmartExplain.Ata(194)));
        if (h.PowerOnHours is { } hrs) HealthRows.Add(new(L.T("Betriebsstunden", "Power-on hours"), Fmt.Number(hrs) + " h", UiTone.Neutral, SmartExplain.Ata(9)));
        if (h.PowerCycles is { } pc) HealthRows.Add(new(L.T("Einschaltvorgänge", "Power cycles"), Fmt.Number(pc), UiTone.Neutral, SmartExplain.Ata(12)));
        if (h.Wear is { } w) HealthRows.Add(new(L.T("Lebensdauer verbraucht", "Life used"), $"{w} %", w >= 90 ? UiTone.Error : w >= 70 ? UiTone.Warn : UiTone.Ok, SmartExplain.Nvme("used")));
        if (h.BytesWritten is { } bw && bw > 0) HealthRows.Add(new(L.T("Geschrieben", "Written"), Fmt.Bytes(bw), UiTone.Neutral, SmartExplain.Nvme("written")));
        if (h.Reallocated is { } ra) HealthRows.Add(new(L.T("Neu zugewiesen", "Reallocated"), Fmt.Number(ra), ra > 0 ? UiTone.Warn : UiTone.Ok, SmartExplain.Ata(5)));
        if (h.Pending is { } pe) HealthRows.Add(new(L.T("Schwebend", "Pending"), Fmt.Number(pe), pe > 0 ? UiTone.Warn : UiTone.Ok, SmartExplain.Ata(197)));
        if (h.ReadErrorsUncorrected is { } re) HealthRows.Add(new(L.T("Lesefehler", "Read errors"), Fmt.Number(re), re > 0 ? UiTone.Error : UiTone.Ok, SmartExplain.Ata(187)));
        if (h.UnsafeShutdowns is { } us) HealthRows.Add(new(L.T("Unsicher aus", "Unsafe shutdowns"), Fmt.Number(us), UiTone.Neutral, SmartExplain.Nvme("unsafe")));
        if (h.StartStopCycles is { } c && h.PowerCycles == null) HealthRows.Add(new(L.T("Starts", "Start/stops"), Fmt.Number(c), UiTone.Neutral, SmartExplain.Ata(4)));
        if (h.SpindleRpm is { } rpm) HealthRows.Add(new(L.T("Drehzahl", "Spindle"), L.T($"{Fmt.Number(rpm)} U/min", $"{Fmt.Number(rpm)} rpm"), UiTone.Neutral, L.T("Umdrehungen pro Minute der Platte: 5400 leise und sparsam, 7200 schneller.", "Revolutions per minute: 5400 quiet and frugal, 7200 faster.")));
        HasSmartDetails = h.HasDetails;
    }

    // ================= Takt =================

    /// <summary>Hauptfenster sichtbar; versteckt wird weniger oft neu gerechnet.</summary>
    public bool WindowVisible { get; set; } = true;

    private void Tick()
    {
        _tickCount++;
        foreach (var d in Drives) if (d.IsRunning) d.Poll();
        if (_tickCount % 4 == 0)
        {
            // Fenster versteckt (Infobereich): Statistik nur alle 10 s statt jede Sekunde neu rechnen
            if (WindowVisible || _tickCount % 40 == 0)
            {
                if (Selected?.IsRunning == true) RefreshStats(full: false);
                foreach (var d in Drives) if (d.IsRunning && d != Selected) d.RefreshStats();
            }
            OnPropertyChanged(nameof(RunningText));
            OnPropertyChanged(nameof(OverallProgress));
            CheckBattery();
            CheckUserPresence();
        }
        if (_tickCount % 120 == 0) CheckIdleAutomation();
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

    // ================= Aktionen =================

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task AnalyzeAsync()
    {
        if (Selected is { } d) await d.AnalyzeAsync(Settings);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task AnalyzeCheckedAsync()
    {
        var list = Drives.Where(d => d.IsChecked && d.Supported).ToList();
        if (list.Count == 0 && Selected != null) list.Add(Selected);
        await Task.WhenAll(list.Select(d => d.AnalyzeAsync(Settings)));
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OptimizeAsync() => StartBatchAsync(Selected is { } d ? [(d, JobKind.Optimize)] : [], false);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task DefragmentAsync()
    {
        if (Selected is not { } d) return;
        if (d.IsSsd && !Dialog.Ask(L.T("Eine SSD defragmentieren?\n\nSSDs werden durch Zusammenfügen kaum schneller. Gimbo fasst nur Dateien mit mindestens "
                                           + Settings.SsdMinFragments + " Teilen an, um Schreiblast zu sparen. Für SSDs ist TRIM die eigentliche Pflege.",
                                       "Defragment an SSD?\n\nSSDs barely get faster from joining files. Gimbo only touches files with at least "
                                           + Settings.SsdMinFragments + " pieces to save writes. For SSDs, TRIM is the real maintenance."), DialogKind.Question, defaultNo: true))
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
    private async Task BootOptimizeAsync()
    {
        if (Selected is not { } d) return;
        if (!d.Info.IsSystem)
        {
            Dialog.Info(L.T("Die Boot-Optimierung gilt nur für das Windows-Laufwerk.", "Boot optimization only applies to the Windows drive."));
            return;
        }
        if (d.IsWorking) return;
        if (Settings.RefreshBootLayout && !Demo)
        {
            StatusLine = L.T("Windows erstellt das Start-Layout neu …", "Windows is rebuilding the boot layout …");
            // solange als „wartet“ markieren, damit kein anderer Lauf auf C: dazwischen startet
            _preparing++;
            d.State = DriveState.Queued;
            d.Phase = StatusLine;
            try { await SystemTools.RefreshBootLayoutAsync(CancellationToken.None); }
            finally
            {
                d.State = DriveState.Idle;
                d.Phase = "";
                _preparing--;
            }
            d.Model = null; // neu einlesen, damit die Startdateien stimmen
        }
        await StartBatchAsync([(d, JobKind.BootOptimize)], false);
    }

    /// <summary>MFT zusammenfügen.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task MftOptimizeAsync() => StartBatchAsync(Selected is { } d ? [(d, JobKind.MftOptimize)] : [], false);

    private static string MftHint(VolumeModel model)
    {
        var mft = model.Files.FirstOrDefault(f => (f.Flags & FileFlags.Mft) != 0);
        if (mft == null) return model.ScanMethod;
        return mft.Fragments <= 1 ? L.T("1 Stück", "1 piece") : L.T($"{mft.Fragments} Teile", $"{mft.Fragments} pieces");
    }

    /// <summary>Ausgewählte Laufwerke pflegen: HDDs optimieren, SSDs TRIM, jeweils was nötig ist.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task MaintainCheckedAsync()
    {
        var list = Drives.Where(d => d.IsChecked && d.Supported && !d.IsWorking).ToList();
        if (list.Count == 0) return;
        await MaintainAsync(list, automatic: false, force: true);
    }

    /// <summary>
    /// Pflege laut Einstellungen, nur wo nötig. reason "schedule"/"idle" läuft unbeaufsichtigt (pausiert bei Benutzung,
    /// keine Rückfragen); "manual"/"tray" hat der Nutzer selbst angestoßen und läuft wie ein normaler Lauf.
    /// </summary>
    public async Task RunAutomaticAsync(string reason)
    {
        bool unattended = reason is "schedule" or "idle";
        if (AnyRunning) return;
        if (!CanWork)
        {
            if (unattended) BatchFinished?.Invoke(new BatchOutcome(true, 0));
            return;
        }
        AutomaticRun = unattended;
        Settings.LastAutoRun = DateTime.Now;
        Settings.Save();
        try
        {
            var list = Drives.Where(d => d.Supported && AutoPlan.Includes(Settings, d.Letter) && !d.IsWorking && !d.Info.Removable).ToList();
            await MaintainAsync(list, automatic: unattended, force: false);
        }
        finally
        {
            AutomaticRun = false;
        }
    }

    private async Task MaintainAsync(List<DriveViewModel> list, bool automatic, bool force)
    {
        _preparing++;
        try
        {
            foreach (var d in list.Where(d => d.Model == null && !d.Blocked)) await d.AnalyzeAsync(Settings);
        }
        finally
        {
            _preparing--;
        }
        var jobs = new List<(DriveViewModel, JobKind)>();
        foreach (var d in list)
        {
            var job = AutoPlan.Choose(d.Info, d.Stats, Settings);
            if (job == null && force) job = d.CanTrim ? JobKind.Retrim : d.IsSsd ? null : JobKind.Optimize;
            if (job is { } j) jobs.Add((d, j));
            else d.ResultText = L.T("Nichts zu tun: alles in Ordnung", "Nothing to do: all fine");
        }
        if (jobs.Count == 0)
        {
            Notify?.Invoke(new Notice(NoticeKind.Done, L.T("Alles in Ordnung", "All fine"),
                L.T($"{list.Count} {(list.Count == 1 ? "Laufwerk" : "Laufwerke")} geprüft, keine Pflege nötig.", $"{list.Count} {(list.Count == 1 ? "drive" : "drives")} checked, no maintenance needed.")));
            BatchFinished?.Invoke(new BatchOutcome(automatic, 0));
            return;
        }
        if (!await StartBatchAsync(jobs, automatic)) BatchFinished?.Invoke(new BatchOutcome(automatic, 0));
    }

    /// <summary>Startet Läufe; verschiedene Platten gleichzeitig, dieselbe Platte nacheinander.</summary>
    private async Task<bool> StartBatchAsync(List<(DriveViewModel Drive, JobKind Job)> jobs, bool automatic)
    {
        jobs = jobs.Where(j => j.Drive.Supported && !j.Drive.IsWorking).ToList();
        if (jobs.Count == 0 || !CanWork) return false;

        // SMART-Schutz: viel Schreiben auf einem angeschlagenen Laufwerk ist riskant
        if (Settings.CheckHealthFirst && !automatic)
        {
            foreach (var (d, job) in jobs.ToList())
            {
                if (job == JobKind.Retrim || d.Health is not { WarnBeforeWriting: true } h) continue;
                string text = L.T($"{d.Name}: Die Gesundheitswerte sind auffällig ({h.Summary}).\n\n{string.Join(" ", h.Notes)}\nOptimieren schreibt viele Daten um. Bitte vorher wichtige Daten sichern. Trotzdem fortfahren?",
                                  $"{d.Name}: the health values look bad ({h.Summary}).\n\n{string.Join(" ", h.Notes)}\nOptimizing rewrites a lot of data. Please back up important data first. Continue anyway?");
                if (!Dialog.Ask(text, DialogKind.Warning, defaultNo: true)) jobs.RemoveAll(j => j.Drive == d);
            }
        }
        else if (automatic)
        {
            // Automatik schreibt nie auf Laufwerke mit Warnung
            foreach (var (d, job) in jobs.ToList())
                if (job != JobKind.Retrim && d.Health is { WarnBeforeWriting: true })
                {
                    jobs.RemoveAll(j => j.Drive == d);
                    d.ResultText = L.T("Automatik übersprungen: Gesundheitswerte auffällig", "Automatic run skipped: health values look bad");
                }
        }
        if (jobs.Count == 0) return false;

        if (_outstanding == 0)
        {
            _batchTotal = 0;
            _batchDone = 0;
            lock (_batchResults) _batchResults.Clear();
            _batchAutomatic = automatic;
            Power.KeepAwake(true); // Windows soll während der Läufe nicht einschlafen
        }
        else
        {
            _batchAutomatic &= automatic;
        }
        _outstanding += jobs.Count;
        _batchTotal += jobs.Count;
        if (automatic) foreach (var (d, _) in jobs) _autoJobs.Add(d);
        var tasks = jobs.Select(async j =>
        {
            RunReport? report = null;
            try
            {
                report = await j.Drive.RunAsync(j.Job, Settings, GateFor(j.Drive), automatic);
            }
            finally
            {
                _batchDone++;
                lock (_batchResults) _batchResults.Add((j.Drive, report));
                _autoJobs.Remove(j.Drive);
                if (j.Drive == Selected) RefreshSelected();
                if (--_outstanding == 0) FinishBatch();
            }
        }).ToList();
        OnPropertyChanged(nameof(AnyRunning));
        await Task.WhenAll(tasks);
        return true;
    }

    private void FinishBatch()
    {
        bool automatic = _batchAutomatic;
        Power.KeepAwake(false);
        ClearAutoPause();
        List<(DriveViewModel Drive, RunReport? Report)> results;
        lock (_batchResults) results = _batchResults.ToList();
        var done = results.Where(r => r.Report is { Cancelled: false } && r.Drive.State != DriveState.Failed).ToList();
        int failed = results.Count(r => r.Drive.State == DriveState.Failed);
        // ohne Bericht und nicht fehlgeschlagen: in der Warteschlange gestoppt
        int cancelled = results.Count(r => r.Drive.State != DriveState.Failed && r.Report is null or { Cancelled: true });
        long moved = done.Sum(r => r.Report!.FilesMoved);
        int fine = done.Count(r => r.Report!.Job != JobKind.Retrim && r.Report.FilesMoved == 0);
        string frag = done.Where(r => r.Report!.Job != JobKind.Retrim).Select(r => $"{r.Drive.Letter} {Fmt.Percent(r.Report!.FragmentationBefore, 0)} → {Fmt.Percent(r.Report.FragmentationAfter, 0)}").FirstOrDefault() ?? "";
        var kind = failed > 0 ? NoticeKind.Warning : NoticeKind.Done;
        string title = cancelled > 0 && done.Count == 0 ? L.T("Gestoppt", "Stopped") : failed > 0 ? L.T("Fertig mit Problemen", "Done with problems") : L.T("Pflege fertig", "Maintenance done");
        string text = string.Join("\n", results.Select(r => $"{r.Drive.Name}: {r.Drive.ResultText}"));
        Notify?.Invoke(new Notice(kind, title, text)
        {
            Counts = new RunCounts(done.Count - fine, fine, cancelled, failed, frag),
        });
        StatusLine = title;
        LoadHistory();
        AutoSaveReports(done.Select(r => r.Drive).Distinct());
        BatchFinished?.Invoke(new BatchOutcome(automatic, done.Count));
    }

    /// <summary>Pausen der Automatik vergessen (Durchgang zu Ende oder vom Nutzer gestoppt).</summary>
    private void ClearAutoPause()
    {
        _autoPaused = false;
        _batteryPaused = false;
        _autoPausedDrives.Clear();
        _batteryPausedDrives.Clear();
    }

    [RelayCommand]
    private void PauseSelected() => Selected?.PauseResume();

    [RelayCommand]
    private void StopSelected() => Selected?.Stop();

    [RelayCommand]
    public void PauseAll()
    {
        bool anyActive = Drives.Any(d => d.State == DriveState.Running);
        foreach (var d in Drives.Where(d => d.IsRunning))
        {
            if (anyActive) d.Pause(); else d.Resume();
        }
        ClearAutoPause();
    }

    [RelayCommand]
    public void StopAll()
    {
        foreach (var d in Drives.Where(d => d.IsWorking)) d.Stop();
        ClearAutoPause();
    }

    [RelayCommand]
    private void RefreshDrives()
    {
        if (Drives.Any(d => d.IsWorking)) return;
        var keep = Selected?.Letter;
        // was schon eingelesen war, wird wieder eingelesen (der Knopf ist ausdrücklich „neu laden“)
        var analysed = Drives.Where(d => d.Model != null || d.Blocked).Select(d => d.Letter).ToHashSet();
        LoadDrives();
        Selected = Drives.FirstOrDefault(d => d.Letter == keep) ?? Selected;
        if (CanWork && !Settings.AnalyzeOnStart) _ = AnalyzeLettersAsync(analysed);
    }

    private async Task AnalyzeLettersAsync(HashSet<string> letters)
    {
        foreach (var d in Drives.Where(d => letters.Contains(d.Letter)).OrderByDescending(d => d == Selected).ToList())
            if (d.Model == null && d.Supported && !d.IsWorking) await d.AnalyzeAsync(Settings);
    }

    [RelayCommand]
    private void Navigate(string page) => NavigateRequested?.Invoke(page);

    // ================= Akku, PC-Nutzung, Leerlauf =================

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
        if (!Settings.PauseOnBattery || Demo) return;
        bool battery = OnBattery();
        if (battery && !_batteryPaused && Drives.Any(d => d.State == DriveState.Running))
        {
            foreach (var d in Drives.Where(d => d.State == DriveState.Running))
            {
                d.Pause();
                _batteryPausedDrives.Add(d);
            }
            _batteryPaused = true;
            StatusLine = L.T("Akkubetrieb: pausiert", "On battery: paused");
        }
        else if (!battery && _batteryPaused)
        {
            // nur fortsetzen, was der Akku pausiert hat (nicht, was der Nutzer selbst angehalten hat)
            foreach (var d in _batteryPausedDrives.Where(d => d.State == DriveState.Paused && !_autoPausedDrives.Contains(d))) d.Resume();
            _batteryPausedDrives.Clear();
            _batteryPaused = false;
            StatusLine = L.T("Netzbetrieb: geht weiter", "On mains power: resumed");
        }
    }

    /// <summary>Automatische Läufe pausieren, solange jemand am PC arbeitet oder ein Vollbild läuft.</summary>
    private void CheckUserPresence()
    {
        // nur Läufe von Zeitplan und Leerlauf; was der Nutzer selbst startet, läuft weiter
        if ((_autoJobs.Count == 0 && !_autoPaused) || !Settings.PauseWhenUserActive || Demo) return;
        string? busy = UserPresence.BusyReason(Settings.PauseOnFullscreen, true, 2);
        if (busy != null && !_autoPaused && _autoJobs.Any(d => d.State == DriveState.Running))
        {
            foreach (var d in _autoJobs.Where(d => d.State == DriveState.Running).ToList())
            {
                d.Pause();
                _autoPausedDrives.Add(d);
            }
            _autoPaused = true;
            StatusLine = L.T("Pausiert: PC wird benutzt", "Paused: PC in use");
        }
        else if (busy == null && _autoPaused)
        {
            foreach (var d in _autoPausedDrives.Where(d => d.State == DriveState.Paused && !_batteryPausedDrives.Contains(d))) d.Resume();
            _autoPausedDrives.Clear();
            _autoPaused = false;
            StatusLine = L.T("PC frei: geht weiter", "PC free: resumed");
        }
    }

    /// <summary>Im Leerlauf höchstens einmal am Tag automatisch pflegen.</summary>
    private void CheckIdleAutomation()
    {
        if (!Settings.IdleAutomation || Demo || !CanWork || AnyRunning) return;
        if (Settings.LastAutoRun.Date == DateTime.Today) return;
        if (OnBattery()) return;
        if (UserPresence.IdleTime() < TimeSpan.FromMinutes(Math.Max(1, Settings.IdleMinutes))) return;
        if (Settings.PauseOnFullscreen && UserPresence.FullscreenApp(null) != null) return;
        _ = RunAutomaticAsync("idle");
    }
}
