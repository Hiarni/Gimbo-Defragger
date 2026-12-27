using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboDefragger.App.Controls;
using GimboDefragger.App.Services;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App.ViewModels;

public sealed record ReportRow(ReportFile File)
{
    public string Title => File.Subject;

    public override string ToString() => Title; // Sprachausgabe und Tippsuche in der Liste

    public string KindText => File.Kind switch
    {
        ReportKind.Drive => L.T("Laufwerk", "Drive"),
        ReportKind.Overall => L.T("Gesamt", "Overall"),
        ReportKind.Runs => L.T("Läufe", "Runs"),
        _ => "HTML",
    };

    public UiTone Tone => File.Kind switch
    {
        ReportKind.Drive => UiTone.Accent,
        ReportKind.Overall => UiTone.Purple,
        ReportKind.Runs => UiTone.Info,
        _ => UiTone.Neutral,
    };

    public Wpf.Ui.Controls.SymbolRegular Symbol => File.Kind switch
    {
        ReportKind.Drive => Wpf.Ui.Controls.SymbolRegular.HardDrive20,
        ReportKind.Overall => Wpf.Ui.Controls.SymbolRegular.DataPie24,
        ReportKind.Runs => Wpf.Ui.Controls.SymbolRegular.History24,
        _ => Wpf.Ui.Controls.SymbolRegular.Document24,
    };

    public string Time => File.Created.ToString(L.German ? "dd.MM.yyyy HH:mm" : "yyyy-MM-dd HH:mm", L.Culture);

    public string Detail => $"{Time} · {Fmt.Bytes(File.Size)} · {File.FileName}";
}

public sealed record RunRange(int Days, string Text)
{
    public override string ToString() => Text;
}

public sealed partial class MainViewModel
{
    public ObservableCollection<ReportRow> Reports { get; } = new();

    public IReadOnlyList<RunRange> RunRanges { get; } =
    [
        new(1, L.T("Heute", "Today")),
        new(7, L.T("Letzte 7 Tage", "Last 7 days")),
        new(30, L.T("Letzte 30 Tage", "Last 30 days")),
        new(90, L.T("Letzte 90 Tage", "Last 90 days")),
        new(0, L.T("Alle Läufe", "All runs")),
    ];

    public RunRange SelectedRunRange
    {
        get => RunRanges.FirstOrDefault(r => r.Days == Settings.ReportRunDays) ?? RunRanges[2];
        set
        {
            if (value == null) return;
            Settings.ReportRunDays = value.Days;
            Settings.Save();
            OnPropertyChanged();
        }
    }

    /// <summary>Laufwerk für den Laufwerksbericht (Standard: das gewählte).</summary>
    [ObservableProperty] private DriveViewModel? _reportDrive;

    public string ReportFolder => ReportWriter.FolderFor(Settings);

    public string ReportFolderDisplay => ReportWriter.Friendly(ReportWriter.ConfiguredFolder(Settings));

    public bool ReportFolderIsDefault => ReportWriter.ConfiguredFolder(Settings) == ReportWriter.DefaultFolder;

    public bool ReportAutoSave
    {
        get => Settings.ReportAutoSave;
        set { Settings.ReportAutoSave = value; Settings.Save(); OnPropertyChanged(); }
    }

    public bool ReportOpenAfter
    {
        get => Settings.ReportOpenAfter;
        set { Settings.ReportOpenAfter = value; Settings.Save(); OnPropertyChanged(); }
    }

    public bool ReportInApp
    {
        get => Settings.ReportInApp;
        set { Settings.ReportInApp = value; Settings.Save(); OnPropertyChanged(); }
    }

    /// <summary>
    /// Die Liste der Laufwerke wurde neu aufgebaut: die Auswahl auf der Seite Berichte verliert dabei ihr Laufwerk, und der Bericht
    /// ginge still über ein anderes. Dasselbe wieder wählen, sonst das ausgewählte.
    /// </summary>
    private void KeepReportDrive(string? letter)
    {
        OnPropertyChanged(nameof(ReportOverallHint));
        if (letter == null || ReportDrive != null && Drives.Contains(ReportDrive)) return;
        ReportDrive = Drives.FirstOrDefault(d => d.Letter == letter) ?? Selected ?? Drives.FirstOrDefault();
    }

    /// <summary>Welche Laufwerke der Gesamtbericht enthält.</summary>
    public string ReportOverallHint =>
        string.Join(" ", Drives.Select(d => d.Letter)) + " · " + (Drives.Count == 1 ? L.T("1 Laufwerk", "1 drive") : L.T($"{Drives.Count} Laufwerke", $"{Drives.Count} drives"));

    public string ReportSummary
    {
        get
        {
            if (_reportFolderAsleep) return L.T("Der Berichtsordner antwortet nicht (Netzlaufwerk im Ruhezustand?).", "The report folder is not responding (network drive asleep?).");
            if (Reports.Count == 0) return L.T("Noch keine Berichte gespeichert.", "No reports saved yet.");
            long size = Reports.Sum(r => r.File.Size);
            return Reports.Count == 1 ? L.T($"1 Bericht · {Fmt.Bytes(size)}", $"1 report · {Fmt.Bytes(size)}")
                : L.T($"{Reports.Count} Berichte · {Fmt.Bytes(size)}", $"{Reports.Count} reports · {Fmt.Bytes(size)}");
        }
    }

    private bool _oldReportsMoved, _reportFolderAsleep;

    /// <summary>Antwortet der Ordner nicht rechtzeitig (schlafendes Netzlaufwerk), meldet es und gibt false; sonst fröre das Fenster über eine Minute ein.</summary>
    private bool FolderResponds(string folder, bool warn)
    {
        if (ReportFiles.Responds(folder, ReportFiles.ProbeTimeout)) return true;
        if (warn) Dialog.Info(L.T($"{ReportWriter.Friendly(folder)} antwortet nicht (Netzlaufwerk im Ruhezustand?). Bitte gleich noch einmal versuchen.",
                                  $"{ReportWriter.Friendly(folder)} is not responding (network drive asleep?). Please try again in a moment."), DialogKind.Warning);
        return false;
    }

    private bool _folderRefusedTold;

    public void LoadReports()
    {
        // alte Berichte aus „Dokumente“ einmal in den Standardordner holen
        if (!_oldReportsMoved && !Demo && ReportFolderIsDefault)
        {
            _oldReportsMoved = true;
            try { ReportFiles.MoveOld(ReportWriter.OldDocumentsFolder, ReportWriter.DefaultFolder); }
            catch (Exception ex) { Debug.WriteLine(ex); }
        }
        if (!_folderRefusedTold && ReportWriter.FolderRefused(Settings))
        {
            _folderRefusedTold = true;
            Notify?.Invoke(new Notice(NoticeKind.Warning, L.T("Berichtsordner nicht nutzbar", "Reports folder not usable"),
                L.T($"In {ReportWriter.Friendly(Settings.ReportFolder!)} dürfen nur Administratoren schreiben. Berichte liegen deshalb im Standardordner; unter „Berichte“ lässt sich ein anderer wählen.",
                    $"Only administrators may write to {ReportWriter.Friendly(Settings.ReportFolder!)}. Reports are therefore in the default folder; you can choose another one under “Reports”.")));
        }
        ReportDrive ??= Selected ?? Drives.FirstOrDefault();
        Reports.Clear();
        _reportFolderAsleep = !FolderResponds(ReportFolder, warn: false);
        if (!_reportFolderAsleep)
            foreach (var f in ReportFiles.List(ReportFolder)) Reports.Add(new ReportRow(f));
        OnPropertyChanged(nameof(ReportSummary));
        OnPropertyChanged(nameof(ReportOverallHint));
        OnPropertyChanged(nameof(ReportsEmpty));
    }

    /// <summary>„Noch keine Berichte“ nur, wenn der Ordner geantwortet hat; sonst sagt die Zeile darüber, dass er schläft.</summary>
    public bool ReportsEmpty => Reports.Count == 0 && !_reportFolderAsleep;

    private List<HistoryEntry> AllHistory() => RunHistory.Load();

    private void CreateReport(Func<string> write)
    {
        if (!FolderResponds(ReportWriter.FolderFor(Settings), warn: true)) return;
        try
        {
            string file = write();
            LoadReports();
            StatusLine = L.T("Bericht gespeichert: ", "Report saved: ") + file;
            if (Settings.ReportOpenAfter && App.ScreenshotFolder == null) Views.ReportWindow.Show(file, Settings.ReportInApp);
        }
        catch (Exception ex)
        {
            Dialog.Info(L.T("Bericht konnte nicht gespeichert werden: ", "Could not save the report: ") + ex.Message, DialogKind.Warning);
        }
    }

    [RelayCommand]
    private void ReportOverall() => CreateReport(() => ReportWriter.WriteOverall(Drives.ToList(), AllHistory(), Settings));

    [RelayCommand]
    private void ReportForDrive()
    {
        if ((ReportDrive ?? Selected) is not { } d) return;
        CreateReport(() => ReportWriter.WriteDrive(d, AllHistory(), Settings));
    }

    [RelayCommand]
    private void ReportRuns() => CreateReport(() => ReportWriter.WriteRuns(AllHistory(), Settings.ReportRunDays, Settings));

    /// <summary>Bericht zum gewählten Laufwerk (Knopf auf der Laufwerksseite).</summary>
    [RelayCommand]
    private void Report()
    {
        if (Selected is not { } d) return;
        CreateReport(() => ReportWriter.WriteDrive(d, AllHistory(), Settings));
    }

    [RelayCommand]
    private void OpenReport(ReportRow? row)
    {
        if (row != null && RowResponds(row)) Views.ReportWindow.Show(row.File.Path, Settings.ReportInApp);
    }

    /// <summary>Wie bei den übrigen Befehlen: ein inzwischen eingeschlafenes Netzlaufwerk nicht im UI-Thread anfassen.</summary>
    private bool RowResponds(ReportRow row) => FolderResponds(Path.GetDirectoryName(row.File.Path) ?? row.File.Path, warn: true);

    [RelayCommand]
    private void ShowReportInFolder(ReportRow? row)
    {
        if (row == null || !RowResponds(row) || !File.Exists(row.File.Path)) return;
        try { Views.ReportWindow.ShowInFolder(row.File.Path); } catch (Exception ex) { Debug.WriteLine(ex); }
    }

    [RelayCommand]
    private void DeleteReport(ReportRow? row)
    {
        if (row == null || !RowResponds(row)) return;
        try
        {
            Core.Settings.AppSettings.ThrowIfLinked(row.File.Path);
            if (File.Exists(row.File.Path))
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(row.File.Path,
                    Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Dialog.Info(L.T("Bericht konnte nicht gelöscht werden: ", "Could not delete the report: ") + ex.Message, DialogKind.Warning);
        }
        LoadReports();
    }

    [RelayCommand]
    private void OpenReportFolder()
    {
        if (!FolderResponds(ReportFolder, warn: true)) return;
        try
        {
            Directory.CreateDirectory(ReportFolder);
            Views.ReportWindow.OpenOutside(ReportFolder);
        }
        catch (Exception ex)
        {
            Dialog.Info(ex.Message, DialogKind.Warning);
        }
    }

    [RelayCommand]
    private void ChooseReportFolder()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog
        {
            Title = L.T("Ordner für Berichte wählen", "Choose a folder for reports"),
            InitialDirectory = ReportFiles.Responds(ReportWriter.ConfiguredFolder(Settings), ReportFiles.ProbeTimeout) && Directory.Exists(ReportWriter.ConfiguredFolder(Settings))
                ? ReportWriter.ConfiguredFolder(Settings) : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (dlg.ShowDialog() != true) return;
        if (!ReportFiles.UserMayWrite(dlg.FolderName))
        {
            Dialog.Info(L.T($"In {ReportWriter.Friendly(dlg.FolderName)} dürfen nur Administratoren schreiben. Bitte einen Ordner wählen, in dem du selbst Dateien anlegen kannst.",
                            $"Only administrators may write to {ReportWriter.Friendly(dlg.FolderName)}. Please choose a folder where you can create files yourself."), DialogKind.Warning);
            return;
        }
        Settings.ReportFolder = dlg.FolderName;
        Settings.Save();
        ReportFolderChanged();
    }

    [RelayCommand]
    private void ResetReportFolder()
    {
        Settings.ReportFolder = null;
        Settings.Save();
        ReportFolderChanged();
    }

    private void ReportFolderChanged()
    {
        OnPropertyChanged(nameof(ReportFolder));
        OnPropertyChanged(nameof(ReportFolderDisplay));
        OnPropertyChanged(nameof(ReportFolderIsDefault));
        LoadReports();
    }

    /// <summary>Berichte, die noch aufs Netzlaufwerk warten: Beenden und Ausschalten warten darauf, sonst gingen sie verloren.</summary>
    public Task LateReports { get; private set; } = Task.CompletedTask;

    /// <summary>Nach einem Durchgang je fertigem Laufwerk einen Bericht ablegen; gibt die geschriebenen zurück.</summary>
    private List<string> AutoSaveReports(IEnumerable<DriveViewModel> drives, bool late = false, bool open = false)
    {
        var list = drives.ToList();
        if (!Settings.ReportAutoSave || list.Count == 0) return [];
        Exception? first = null;
        var written = new List<string>();
        string target = ReportWriter.FolderFor(Settings);
        if (!ReportFiles.Responds(target, ReportFiles.ProbeTimeout))
        {
            // sitzt niemand davor (Nachtpflege): im Hintergrund bis zu zwei Minuten aufs Anlaufen des Netzlaufwerks warten, dann speichern;
            // im UI-Thread fröre so lange das Fenster ein (und die Danach-Aktion wartete mit)
            if (!late && Services.UserPresence.IdleTime() >= TimeSpan.FromMinutes(2))
            {
                var saved = new TaskCompletionSource();
                LateReports = Task.WhenAll(LateReports, saved.Task);
                _ = Task.Run(() => ReportFiles.Responds(target, TimeSpan.FromMinutes(2)))
                    .ContinueWith(_ => Later(() =>
                    {
                        try
                        {
                            var files = AutoSaveReports(list, late: true);
                            // Lauf von Hand: die Danach-Aktion wartet auf LateReports und zeigt oder verwirft sie dann wie die übrigen
                            if (open && files.Count > 0) _heldReports = [.. _heldReports ?? [], .. files];
                        }
                        finally { saved.TrySetResult(); }
                    }), TaskScheduler.Default);
                return [];
            }
            Notify?.Invoke(new Notice(NoticeKind.Warning, L.T("Bericht nicht gespeichert", "Report not saved"),
                L.T($"{ReportWriter.Friendly(target)} antwortet nicht (Netzlaufwerk im Ruhezustand?).", $"{ReportWriter.Friendly(target)} is not responding (network drive asleep?).")));
            return [];
        }
        try
        {
            var history = AllHistory();
            // je Laufwerk: ein gescheiterter Bericht soll die der übrigen Laufwerke nicht verhindern
            foreach (var d in list)
            {
                try { written.Add(ReportWriter.WriteDrive(d, history, Settings, auto: true)); }
                catch (Exception ex) { Debug.WriteLine(ex); first ??= ex; }
            }
            // alte selbst abgelegte Berichte löschen (Frist wie der Verlauf), ohne Dialog, weil nachts niemand klickt; von Hand gespeicherte bleiben
            // eigener Ordner liegt außerhalb von AppData, dort prüft ThrowIfLinked nichts: Verknüpfung selbst ausschließen
            string folder = Path.GetFullPath(ReportWriter.FolderFor(Settings));
            bool linked = ReportFiles.IsLink(folder) || Path.GetDirectoryName(folder) is { } parent && ReportFiles.IsLink(parent);
            foreach (var old in linked ? [] : ReportFiles.OldDriveReports(folder, Settings.HistoryKeepDays, DateTime.Now))
            {
                try
                {
                    Core.Settings.AppSettings.ThrowIfLinked(old);
                    File.Delete(old);
                }
                catch (Exception ex) { Debug.WriteLine(ex); } // gerade offen: beim nächsten Durchgang
            }
        }
        catch (Exception ex) { Debug.WriteLine(ex); first ??= ex; }
        // z. B. Berichtsordner auf einem abgezogenen Laufwerk: Bescheid geben statt still zu scheitern
        if (first != null)
            Notify?.Invoke(new Notice(NoticeKind.Warning, L.T("Bericht nicht gespeichert", "Report not saved"),
                L.T($"Der Bericht konnte nicht in {ReportWriter.Friendly(ReportWriter.FolderFor(Settings))} gespeichert werden: {first.Message}",
                    $"The report could not be saved to {ReportWriter.Friendly(ReportWriter.FolderFor(Settings))}: {first.Message}")));
        try { LoadReports(); } catch (Exception ex) { Debug.WriteLine(ex); }
        return written;
    }

    /// <summary>Wollte der PC danach schlafen gehen, unterblieb das aber: diese Berichte noch zeigen (sonst null).</summary>
    private List<string>? _heldReports;

    /// <summary>Die Danach-Aktion steht fest: zurückgehaltene Berichte zeigen (show, etwa weil jemand am PC arbeitet) oder vergessen.</summary>
    public void ReleaseHeldReports(bool show)
    {
        // Vorbereitung läuft oder Danach-Aktion wartet noch: weiter zurückhalten, sonst gingen Berichte kurz vor dem Herunterfahren auf
        if (_preparing > 0 || _deferredAfter != null) return;
        var held = _heldReports;
        _heldReports = null;
        if (show && held != null) OpenReports(held);
    }

    /// <summary>Ein Bericht: gleich sein Fenster; mehrere: das Hauptfenster mit der Seite Berichte statt eines Fensters je Laufwerk.</summary>
    private void OpenReports(List<string> written)
    {
        if (!Settings.ReportOpenAfter || App.ScreenshotFolder != null || written.Count == 0) return;
        if (written.Count == 1)
        {
            Views.ReportWindow.Show(written[0], Settings.ReportInApp);
            return;
        }
        Navigate("reports");
        ShowWindowRequested?.Invoke(); // sonst bliebe ein verstecktes Fenster (nur im Infobereich) unsichtbar
    }

    /// <summary>Für Ruhezustand oder Herunterfahren zurückgehaltene Berichte.</summary>
    public int HeldReportCount => _heldReports?.Count ?? 0;

    /// <summary>Seite Berichte zeigen (Berichte eines abgebrochenen Herunterfahrens), wenn Berichte nach dem Lauf aufgehen sollen.</summary>
    public void ShowReportsPage()
    {
        if (!Settings.ReportOpenAfter || App.ScreenshotFolder != null) return;
        Navigate("reports");
        ShowWindowRequested?.Invoke();
    }

    /// <summary>Das Hauptfenster zeigen (erledigt die App).</summary>
    public event Action? ShowWindowRequested;

}
