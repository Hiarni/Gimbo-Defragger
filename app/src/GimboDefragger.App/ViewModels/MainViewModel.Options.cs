using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboDefragger.App.Controls;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App.ViewModels;

public sealed record HistoryRow(HistoryEntry Entry)
{
    public string Time => Entry.Time.ToString(L.German ? "dd.MM. HH:mm" : "MMM dd, HH:mm", L.Culture);
    public string Drive => string.IsNullOrEmpty(Entry.Label) ? Entry.Drive : $"{Entry.Drive} {Entry.Label}";
    public string Job => Entry.Job switch
    {
        JobKind.Optimize => L.T("Optimieren", "Optimize"),
        JobKind.Defragment => L.T("Defragmentieren", "Defragment"),
        JobKind.Retrim => "TRIM",
        JobKind.BootOptimize => L.T("Startdateien", "Boot files"),
        JobKind.Consolidate => L.T("Lücken schließen", "Close gaps"),
        JobKind.MftOptimize => L.T("MFT zusammenfügen", "Join MFT"),
        JobKind.Files => L.T("Dateien zusammenfügen", "Join files"),
        JobKind.Check => L.T("Laufwerk prüfen", "Drive check"),
        _ => L.T("Analyse", "Analysis"),
    };
    public string Outcome => Entry.Failed ? L.T("Fehler", "Error") : Entry.Cancelled ? L.T("gestoppt", "stopped") : Entry.DryRun ? L.T("Probelauf", "dry run") : L.T("fertig", "done");
    public UiTone Tone => Entry.Failed ? UiTone.Error : Entry.Cancelled ? UiTone.Warn : Entry.DryRun ? UiTone.Purple : UiTone.Ok;
    public string Detail
    {
        get
        {
            var parts = new List<string>();
            if (Entry.Job != JobKind.Retrim && !Entry.Failed)
                parts.Add($"{Fmt.Percent(Entry.FragmentationBefore)} → {Fmt.Percent(Entry.FragmentationAfter)}");
            if (Entry.FilesMoved > 0) parts.Add(L.T($"{Fmt.Number(Entry.FilesMoved)} Dateien, {Fmt.Bytes(Entry.BytesMoved)}", $"{Fmt.Number(Entry.FilesMoved)} files, {Fmt.Bytes(Entry.BytesMoved)}"));
            if (Entry.Duration > TimeSpan.Zero) parts.Add(Fmt.Duration(Entry.Duration));
            if (Entry.Automatic) parts.Add(L.T("automatisch", "automatic"));
            if (Entry.Text.Length > 0) parts.Add(Entry.Text);
            return string.Join(" · ", parts);
        }
    }
}

/// <summary>Ein anderer Defragmentierer mit Schalter (an = darf laufen).</summary>
public sealed partial class ForeignToggle : ObservableObject
{
    private readonly Func<ForeignDefragger, bool, string?> _set;
    private bool _busy;

    public ForeignToggle(ForeignDefragger item, Func<ForeignDefragger, bool, string?> set)
    {
        Item = item;
        _set = set;
        _enabled = item.Enabled;
    }

    public ForeignDefragger Item { get; }

    public string Display => Item.Display;

    public string Kind => Item.Kind == "service" ? L.T("Dienst", "Service") : L.T("Geplante Aufgabe", "Scheduled task");

    public string Hint => Item.IsWindows
        ? L.T("Schaltest du das ab, übernimmt Gimbo Defragmentieren und TRIM nach seinem Zeitplan. Die manuelle Optimierung in Windows bleibt möglich.",
              "If you turn this off, Gimbo takes over defragmenting and TRIM on its schedule. Manual optimization in Windows remains possible.")
        : Kind;

    [ObservableProperty] private bool _enabled;
    [ObservableProperty] private string _error = "";

    partial void OnEnabledChanged(bool value)
    {
        if (_busy) return;
        var err = _set(Item, value);
        if (err == null) { Error = ""; return; }
        Error = err;
        _busy = true;
        Enabled = !value;
        _busy = false;
    }
}

/// <summary>Ein Laufwerk zum Ankreuzen für die Automatik.</summary>
public sealed partial class AutoDriveChoice(string letter, string name, Action changed) : ObservableObject
{
    public string Letter { get; } = letter;
    public string Name { get; } = name;

    [ObservableProperty] private bool _isOn;

    partial void OnIsOnChanged(bool value) => changed();
}

public sealed partial class MainViewModel
{
    public ObservableCollection<HistoryRow> History { get; } = new();

    public ObservableCollection<AutoDriveChoice> AutoDriveChoices { get; } = new();

    /// <summary>Design, Sprache und Start-Optionen sofort anwenden (setzt die App).</summary>
    public Action? ApplyTheme { get; set; }

    public Action? ApplyStartOptions { get; set; }

    public Func<bool, Task>? CheckUpdate { get; set; }

    public Func<Task>? InstallUpdate { get; set; }

    public Action? RestartApp { get; set; }

    [ObservableProperty] private string _updateStatus = "";
    [ObservableProperty] private bool _updateAvailable;
    [ObservableProperty] private string _scheduleStatus = "";
    [ObservableProperty] private bool _languageChanged;

    public string VersionText => "Version " + AppVersion;

    /// <summary>"1.1.0" oder "1.2.0-beta" (aus der InformationalVersion, ohne Commit-Kennung).</summary>
    public static string AppVersion =>
        (System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(typeof(App).Assembly)?.InformationalVersion ?? typeof(App).Assembly.GetName().Version?.ToString(3) ?? "?").Split('+')[0];

    // ---------------- Darstellung ----------------

    public int ThemeIndex
    {
        get => (int)Settings.Theme;
        set
        {
            Settings.Theme = (ThemeChoice)Math.Clamp(value, 0, 2);
            Settings.Save();
            ApplyTheme?.Invoke();
            OnPropertyChanged();
        }
    }

    public int LanguageIndex
    {
        get => (int)Settings.Language;
        set
        {
            if ((int)Settings.Language == value) return;
            Settings.Language = (UiLanguage)Math.Clamp(value, 0, 2);
            Settings.Save();
            LanguageChanged = true;
            OnPropertyChanged();
        }
    }

    [RelayCommand]
    private void Restart() => RestartApp?.Invoke();

    // ---------------- Start und Infobereich ----------------

    public bool StartWithWindows
    {
        get => Settings.StartWithWindows;
        set { Settings.StartWithWindows = value; Settings.Save(); ApplyStartOptions?.Invoke(); OnPropertyChanged(); }
    }

    public bool StartMinimized
    {
        get => Settings.StartMinimized;
        set { Settings.StartMinimized = value; Settings.Save(); ApplyStartOptions?.Invoke(); OnPropertyChanged(); }
    }

    public bool CloseToTray
    {
        get => Settings.CloseToTray;
        set { Settings.CloseToTray = value; Settings.Save(); OnPropertyChanged(); }
    }

    public bool TrayIcon
    {
        get => Settings.TrayIcon;
        set { Settings.TrayIcon = value; Settings.Save(); ApplyStartOptions?.Invoke(); OnPropertyChanged(); }
    }

    public int AfterRunIndex
    {
        get => (int)Settings.After;
        set { Settings.After = (AfterRunAction)Math.Clamp(value, 0, 4); Settings.Save(); OnPropertyChanged(); }
    }

    public string ExclusionsText
    {
        get => string.Join(Environment.NewLine, Settings.Exclusions);
        set
        {
            if (Drives.Any(d => d.IsWorking)) return;
            var list = value.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (list.SequenceEqual(Settings.Exclusions)) return;
            Settings.Exclusions = list;
            Settings.Save();
            Reclassify();
        }
    }

    /// <summary>Ausschlüsse oder schnelle Ordner geändert: was schon eingelesen war, neu einordnen (nur diese Laufwerke, keine schlafenden wecken).</summary>
    private void Reclassify()
    {
        var analysed = Drives.Where(d => d.Model != null).Select(d => d.Letter).ToHashSet();
        foreach (var d in Drives) d.Model = null;
        _ = AnalyzeLettersAsync(analysed);
    }

    public string FastFoldersText
    {
        get => string.Join(Environment.NewLine, Settings.FastFolders);
        set
        {
            if (Drives.Any(d => d.IsWorking)) return;
            var list = value.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (list.SequenceEqual(Settings.FastFolders)) return;
            Settings.FastFolders = list;
            Settings.Save();
            Reclassify();
        }
    }

    /// <summary>Ordner zu den schnellen Ordnern (aus der Karte).</summary>
    public void AddFastFolder(string folder)
    {
        if (Settings.FastFolders.Any(f => f.TrimEnd('\\').Equals(folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))) return;
        FastFoldersText = string.Join(Environment.NewLine, Settings.FastFolders.Append(folder));
        OnPropertyChanged(nameof(FastFoldersText));
    }

    /// <summary>Pfad ausschließen (aus der Karte).</summary>
    public void AddExclusion(string path)
    {
        if (Settings.Exclusions.Any(f => f.Equals(path, StringComparison.OrdinalIgnoreCase))) return;
        ExclusionsText = string.Join(Environment.NewLine, Settings.Exclusions.Append(path));
        OnPropertyChanged(nameof(ExclusionsText));
    }

    public bool ExplorerMenuEnabled
    {
        get => Settings.ExplorerMenu;
        set
        {
            if (Settings.ExplorerMenu == value) return;
            Settings.ExplorerMenu = value;
            Settings.Save();
            if (!Demo && ExePath.Length > 0)
            {
                var err = ExplorerMenu.Set(value, ExePath);
                if (err != null) Dialog.Info(L.T("Kontextmenü nicht änderbar: ", "Could not change the context menu: ") + err, DialogKind.Warning);
            }
            OnPropertyChanged();
        }
    }

    /// <summary>Pfad der EXE (von der App gesetzt).</summary>
    public string ExePath { get; set; } = "";

    // ---------------- Leistung ----------------

    public int ProcessPriorityIndex
    {
        get => Math.Clamp(Settings.ProcessPriority, 0, 3);
        set
        {
            Settings.ProcessPriority = Math.Clamp(value, 0, 3);
            Settings.Save();
            ApplyProcessPriority(Settings);
            OnPropertyChanged();
        }
    }

    public static void ApplyProcessPriority(AppSettings s)
    {
        try
        {
            System.Diagnostics.Process.GetCurrentProcess().PriorityClass = s.ProcessPriority switch
            {
                0 => System.Diagnostics.ProcessPriorityClass.Idle,
                1 => System.Diagnostics.ProcessPriorityClass.BelowNormal,
                3 => System.Diagnostics.ProcessPriorityClass.AboveNormal,
                _ => System.Diagnostics.ProcessPriorityClass.Normal,
            };
        }
        catch
        {
            // nicht kritisch
        }
    }

    // ---------------- Andere Defragmentierer ----------------

    public ObservableCollection<ForeignToggle> Others { get; } = new();

    [ObservableProperty] private bool _othersLoading;
    [ObservableProperty] private string _othersStatus = "";

    public async Task LoadOthersAsync()
    {
        if (OthersLoading) return;
        OthersLoading = true;
        OthersStatus = L.T("Suche nach Defragmentier-Aufgaben …", "Looking for defragmentation tasks …");
        List<ForeignDefragger> found;
        if (Demo)
        {
            await Task.Delay(300);
            found = [new ForeignDefragger("task", SystemTools.WindowsDefragTask, L.T("Windows: Laufwerke optimieren (Zeitplan)", "Windows: Optimize drives (schedule)"), true),
                     new ForeignDefragger("task", @"\Beispiel Defrag\Täglich", @"Beispiel Defrag\Täglich", true)];
        }
        else
        {
            found = await Task.Run(SystemTools.FindOthers);
            if (!found.Any(f => f.IsWindows) && SystemTools.WindowsDefragEnabled() is { } on)
                found.Insert(0, new ForeignDefragger("task", SystemTools.WindowsDefragTask, L.T("Windows: Laufwerke optimieren (Zeitplan)", "Windows: Optimize drives (schedule)"), on));
        }
        Others.Clear();
        foreach (var f in found) Others.Add(new ForeignToggle(f, SetForeign));
        OthersStatus = found.Count == 0 ? L.T("Keine anderen Defragmentierer gefunden.", "No other defragmenters found.") : "";
        OthersLoading = false;
    }

    private string? SetForeign(ForeignDefragger f, bool enabled)
    {
        if (Demo) return null;
        return f.Kind == "service" ? SystemTools.SetService(f.Name, enabled) : SystemTools.SetTask(f.Name, enabled);
    }

    public int MftZoneIndex
    {
        get => _mftZone ??= Demo ? 1 : SystemTools.MftZone() ?? 1;
        set
        {
            int v = Math.Clamp(value, 1, 4);
            if (!Demo && SystemTools.SetMftZone(v) is { } err) { Dialog.Info(err, DialogKind.Warning); return; }
            _mftZone = v;
            MftZoneNote = L.T("Gilt nach dem nächsten Neustart von Windows.", "Applies after the next Windows restart.");
            OnPropertyChanged();
        }
    }

    private int? _mftZone;

    [ObservableProperty] private string _mftZoneNote = "";

    /// <summary>Für die Auswahlliste: 0 = 12,5 % … 3 = 50 %.</summary>
    public int MftZoneUi
    {
        get => MftZoneIndex - 1;
        set { MftZoneIndex = value + 1; OnPropertyChanged(); }
    }

    /// <summary>Geplante Laufwerksoptimierung von Windows an/aus (null = unbekannt).</summary>
    public bool WindowsDefragOn
    {
        get => _winDefrag ??= Demo ? true : SystemTools.WindowsDefragEnabled() ?? true;
        set
        {
            if (!Demo && SystemTools.SetTask(SystemTools.WindowsDefragTask, value) is { } err)
            {
                Dialog.Info(err, DialogKind.Warning);
                OnPropertyChanged();
                return;
            }
            _winDefrag = value;
            OnPropertyChanged();
            foreach (var o in Others.Where(o => o.Item.IsWindows)) o.Enabled = value;
        }
    }

    private bool? _winDefrag;

    // ---------------- Zeitplan ----------------

    public bool ScheduleEnabled
    {
        get => Settings.ScheduleEnabled;
        set { Settings.ScheduleEnabled = value; OnPropertyChanged(); SaveSchedule(); }
    }

    public int ScheduleFrequencyIndex
    {
        get => (int)Settings.ScheduleFrequency;
        set
        {
            Settings.ScheduleFrequency = (ScheduleFrequency)Math.Clamp(value, 0, 2);
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsWeekly));
            OnPropertyChanged(nameof(IsMonthly));
            SaveSchedule();
        }
    }

    public bool IsWeekly => Settings.ScheduleFrequency == ScheduleFrequency.Weekly;

    public bool IsMonthly => Settings.ScheduleFrequency == ScheduleFrequency.Monthly;

    public string ScheduleTime
    {
        get => Settings.ScheduleTime;
        set
        {
            if (!TimeOnly.TryParse(value, L.Culture, out var t)) { OnPropertyChanged(); return; }
            Settings.ScheduleTime = t.ToString("HH:mm");
            OnPropertyChanged();
            SaveSchedule();
        }
    }

    public int ScheduleMonthDay
    {
        get => Settings.ScheduleMonthDay;
        set { Settings.ScheduleMonthDay = Math.Clamp(value, 1, 28); OnPropertyChanged(); SaveSchedule(); }
    }

    // Wochentage Mo…So (Windows: 0 = Sonntag)
    public bool Mon { get => Day(1); set => SetDay(1, value); }
    public bool Tue { get => Day(2); set => SetDay(2, value); }
    public bool Wed { get => Day(3); set => SetDay(3, value); }
    public bool Thu { get => Day(4); set => SetDay(4, value); }
    public bool Fri { get => Day(5); set => SetDay(5, value); }
    public bool Sat { get => Day(6); set => SetDay(6, value); }
    public bool Sun { get => Day(0); set => SetDay(0, value); }

    private bool Day(int d) => Settings.ScheduleDays.Contains(d);

    private void SetDay(int d, bool on)
    {
        if (on && !Settings.ScheduleDays.Contains(d)) Settings.ScheduleDays.Add(d);
        if (!on) Settings.ScheduleDays.Remove(d);
        if (Settings.ScheduleDays.Count == 0) Settings.ScheduleDays.Add(d); // mindestens ein Tag
        OnPropertyChanged(nameof(Mon)); OnPropertyChanged(nameof(Tue)); OnPropertyChanged(nameof(Wed)); OnPropertyChanged(nameof(Thu));
        OnPropertyChanged(nameof(Fri)); OnPropertyChanged(nameof(Sat)); OnPropertyChanged(nameof(Sun));
        SaveSchedule();
    }

    public double AutoMinFragmentation
    {
        get => Settings.AutoMinFragmentation;
        set { Settings.AutoMinFragmentation = Math.Clamp(value, 0, 50); Settings.Save(); OnPropertyChanged(); }
    }

    public bool AutoTrimSsd
    {
        get => Settings.AutoTrimSsd;
        set { Settings.AutoTrimSsd = value; Settings.Save(); OnPropertyChanged(); }
    }

    public bool IdleAutomation
    {
        get => Settings.IdleAutomation;
        set { Settings.IdleAutomation = value; Settings.Save(); OnPropertyChanged(); }
    }

    public int IdleMinutes
    {
        get => Settings.IdleMinutes;
        set { Settings.IdleMinutes = Math.Clamp(value, 1, 240); Settings.Save(); OnPropertyChanged(); }
    }

    public string LastAutoRunText => Settings.LastAutoRun == default
        ? L.T("noch nie", "never")
        : Settings.LastAutoRun.ToString(L.German ? "dd.MM.yyyy HH:mm" : "MMM dd, yyyy HH:mm", L.Culture);

    private void SaveSchedule()
    {
        Settings.Save();
        if (Demo)
        {
            ScheduleStatus = Settings.ScheduleEnabled
                ? L.T("Vorführung: Der Zeitplan wird nicht in Windows eingetragen.", "Demo: the schedule is not registered with Windows.")
                : "";
            return;
        }
        var err = WindowsTasks.SetSchedule(Settings, App.ExePath);
        ScheduleStatus = err != null
            ? L.T("Zeitplan konnte nicht eingetragen werden: ", "Could not register the schedule: ") + err
            : Settings.ScheduleEnabled
                ? L.T("In der Windows-Aufgabenplanung eingetragen. Nächster Lauf: ", "Registered with Windows Task Scheduler. Next run: ") + WindowsTasks.NextRun(WindowsTasks.ScheduleName)
                : "";
    }

    private bool _loadingAuto;

    public void LoadAutoDrives()
    {
        _loadingAuto = true;
        AutoDriveChoices.Clear();
        foreach (var d in Drives.Where(d => d.Supported))
        {
            var c = new AutoDriveChoice(d.Letter, d.Name + " · " + d.Info.MediaText, SaveAutoDrives);
            c.IsOn = AutoPlan.Includes(Settings, d.Letter);
            AutoDriveChoices.Add(c);
        }
        _loadingAuto = false;
    }

    private void SaveAutoDrives()
    {
        if (_loadingAuto || AutoDriveChoices.Count == 0) return;
        var on = AutoDriveChoices.Where(c => c.IsOn).Select(c => c.Letter).ToList();
        Settings.AutoDrives = on.Count == AutoDriveChoices.Count ? new() : on;
        Settings.Save();
    }

    [RelayCommand]
    private Task RunAutomaticNowAsync() => RunAutomaticAsync("manual");

    // ---------------- Verlauf ----------------

    /// <summary>Gezeigter Zeitraum im Verlauf: alle, 7, 30, 90 oder 365 Tage.</summary>
    [ObservableProperty] private int _historyRangeIndex;

    partial void OnHistoryRangeIndexChanged(int value) => LoadHistory();

    private static readonly int[] HistoryRanges = [0, 7, 30, 90, 365];

    /// <summary>Text, wenn die Liste leer ist: noch nie gelaufen oder nur im gewählten Zeitraum nichts.</summary>
    [ObservableProperty] private string _historyEmptyText = "";

    public void LoadHistory()
    {
        RunHistory.Prune();
        var all = RunHistory.Load();
        int days = HistoryRanges[Math.Clamp(HistoryRangeIndex, 0, HistoryRanges.Length - 1)];
        var since = days > 0 ? DateTime.Now.AddDays(-days) : DateTime.MinValue;
        History.Clear();
        foreach (var e in all.Where(e => e.Time >= since).Take(200)) History.Add(new HistoryRow(e));
        HistoryEmptyText = all.Count == 0 ? L.T("Noch keine Läufe", "No runs yet") : L.T("Keine Läufe in diesem Zeitraum", "No runs in this period");
    }

    [RelayCommand]
    private void ClearHistory()
    {
        if (!Dialog.Ask(L.T("Den ganzen Verlauf löschen?", "Delete the whole history?"), DialogKind.Question, defaultNo: true)) return;
        RunHistory.Clear();
        LoadHistory();
    }

    // ---------------- Update ----------------

    [RelayCommand]
    private async Task CheckUpdateNowAsync()
    {
        if (CheckUpdate != null) await CheckUpdate(true);
    }

    [RelayCommand]
    private async Task InstallUpdateNowAsync()
    {
        if (InstallUpdate != null) await InstallUpdate();
    }

    [RelayCommand]
    private static void OpenGitHub()
    {
        try { Process.Start(new ProcessStartInfo("https://github.com/" + AppUpdate.Repo) { UseShellExecute = true }); } catch { }
    }

    [RelayCommand]
    private static void ShowLicenses()
    {
        var w = new Views.LicensesWindow { Owner = System.Windows.Application.Current.MainWindow };
        w.ShowDialog();
    }

    public string LegalText => L.T(
        $"© {DateTime.Now.Year:0000} Hiarni · MIT-Lizenz. Bereitgestellt ohne Gewähr: Vor dem Optimieren wichtiger Laufwerke Daten sichern. Microsoft, Windows, Xbox und NTFS sind Marken der Microsoft-Unternehmensgruppe.",
        $"© {DateTime.Now.Year:0000} Hiarni · MIT License. Provided without warranty: back up your data before optimizing important drives. Microsoft, Windows, Xbox and NTFS are trademarks of the Microsoft group of companies.");
}
