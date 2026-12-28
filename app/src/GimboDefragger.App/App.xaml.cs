using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GimboDefragger.App.Controls;
using GimboDefragger.App.Services;
using GimboDefragger.App.ViewModels;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App;

/// <summary>Start: <c>--demo</c> simulierte Laufwerke, <c>--auto</c> Automatik (Zeitplan), <c>--tray</c> nur im Infobereich, <c>--screenshots &lt;Ordner&gt; --lang de|en</c> fotografiert die Oberfläche unsichtbar mit Demodaten.</summary>
public partial class App
{
    public static string Title => "Gimbo Defragger";

    public static string? ScreenshotFolder { get; private set; }

    /// <summary>Wirklicher Pfad (vor dem Schutz vor Verknüpfungen aufgelöst, sonst scheiterte der Neustart über eine Junction).</summary>
    public static string ExePath { get; private set; } = Environment.ProcessPath ?? "";

    /// <summary>Startet Gimbo neu; scheitert der Start hinter dem Starter (etwa die eben getauschte EXE blockiert), eine Ausnahme wie beim
    /// direkten Start, damit ein Update zurückgerollt wird und diese Instanz weiterläuft.</summary>
    private static void StartGimbo(string exe, string args)
    {
        string launch = LaunchPath(exe);
        using var p = Process.Start(new ProcessStartInfo(launch, args) { UseShellExecute = false })!;
        // der Starter endet gleich nach dem Start und gibt dessen Fehlercode zurück
        if (!ReferenceEquals(launch, exe) && p.WaitForExit(10_000) && p.ExitCode != 0) throw new System.ComponentModel.Win32Exception(p.ExitCode);
    }

    /// <summary>
    /// Was Gimbo von außen startet: installiert der Starter neben der EXE (löscht die .NET-Variablen des Benutzers, die sonst mit
    /// Adminrechten wirken), portabel oder ohne Starter die EXE selbst.
    /// </summary>
    internal static string LaunchPath(string exe)
    {
        if (exe.Length == 0 || !InstallInfo.IsInstalled(exe)) return exe;
        try
        {
            var start = Starter.Provide(exe);
            return File.Exists(start) ? start : exe;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return exe;
        }
    }


    static App() => FocusFrames.Install();

    private AppSettings _settings = new();
    private MainViewModel? _vm;
    private MainWindow? _win;
    private TrayIcon? _tray;
    private Notifier? _notifier;
    private DriveWatcher? _drives;
    private SingleInstance? _single;

    /// <summary>Beim Start wurde eine Sicherung der Einstellungen eingespielt.</summary>
    private bool _restored;
    /// <summary>Dateien der Sicherung, die sich beim Einspielen nicht überschreiben ließen.</summary>
    private List<string> _restoreFailed = [];
    private bool _startedAuto;
    /// <summary>Von der Aufgabenplanung gestartet (Zeitplan oder Fortsetzen), nicht von Hand oder aus einem Skript.</summary>
    private bool _taskStart;
    /// <summary>Vom Zeitplan gestartet, die Laufwerke werden noch eingelesen (kein Auto-Update dazwischen).</summary>
    private bool _autoPending;
    private Task _autoTask = Task.CompletedTask;
    // Danach-Aktion, die erst nach einer wartenden Zeitplan-Pflege oder Nachholung kommt; Leiste und Infobereich zeigen sie
    private bool CloseAfterAuto { get; set { field = value; _vm?.HeldAfterChanged(); } }
    private AfterRunAction? PowerAfterAuto { get; set { field = value; _vm?.HeldAfterChanged(); } }
    /// <summary>Danach-Aktion eines fertigen Durchgangs, die nur noch wartet (Ruhe, Nachtbericht, Update): sichtbar und abwählbar.</summary>
    private readonly AfterWaits _afterWaits = new();
    private bool _windowShown;
    // Zeitpunkt des zuletzt selbst gestarteten Herunterfahrens
    private DateTime? _shutdownAt;
    private bool _exiting;
    // Während des Beendens oder Neustarts kam ein Start einer zweiten Instanz (anzeigen, Zeitplan, Auftrag): nicht verlieren
    private bool _lateShow;
    private bool _lateAuto;
    // geprüft und neu gebildet (CommandLine.ForwardArgs), nie die rohen Angaben eines anderen Prozesses
    private readonly List<string[]> _lateCommands = new();

    private bool HasLateRequest => _lateShow || _lateAuto || _lateCommands.Count > 0;

    private void ClearLateRequests()
    {
        _lateShow = _lateAuto = false;
        _lateCommands.Clear();
    }

    /// <summary>Argumente für den neuen Prozess: erster Auftrag und Zeitplan (beides, wenn beides kam), sonst nur das Fenster zeigen.</summary>
    private string LateArgs() =>
        string.Join(" ", _lateCommands.FirstOrDefault([]).Select(x => x.Length == 0 || x.Contains(' ') ? "\"" + x.TrimEnd('\\') + "\"" : x)
            .Concat(_lateAuto ? ["--auto"] : []));

    /// <summary>Die übrigen Aufträge an den neuen Prozess (der erste ging über die Befehlszeile); wartet auf dessen Pipe.</summary>
    private void SendLateRest()
    {
        foreach (var a in _lateCommands.Skip(1)) SingleInstance.SendCommand(a);
    }

    /// <summary>Neustart gescheitert, dieses Programm läuft weiter: die gemerkten Wünsche jetzt erfüllen.</summary>
    private void ReplayLateRequests()
    {
        bool show = _lateShow, auto = _lateAuto || _autoPending;
        var cmds = _lateCommands.ToList();
        ClearLateRequests();
        _single?.Listen();
        foreach (var c in cmds) _ = RunCommandAsync(CommandLine.Parse(c), startedByIt: false);
        if (auto && _vm != null && _autoTask.IsCompleted) _autoTask = AutoAfterAnalysisAsync();
        if (show) ShowMainWindow();
    }
    private AppRelease? _release;
    private bool _mapStyles;
    private bool _checkShots;
    /// <summary>Screenshots: Laufwerke wie nach dem Start ohne Analyse fotografieren (nur zwei Bilder).</summary>
    private bool _noAnalysis;

    /// <summary>Auftrag des Deinstallierens an das laufende Gimbo: sicher anhalten und beenden, ohne Rückfrage.</summary>
    public const string QuitArg = "--beenden-fuer-deinstallation";

    protected override void OnStartup(StartupEventArgs e)
    {
        // vor allem anderen: nichts aus der Umgebung des Benutzers soll den Prozess mit Adminrechten steuern
        ProcessGuard.ClearWebView2Environment();
        ProcessGuard.ResetFolderEnvironment();
        // nur wenn der Schutz den gestarteten Pfad sperrt (Junction eines Benutzers): sonst bleibt er, z. B. „Programme“ auf eine andere Platte verlegt
        string final = ExePath.Length > 0 ? ProcessGuard.FinalPath(ExePath) : ExePath;
        ProcessGuard.EnableRedirectionGuard();
        if (!File.Exists(ExePath) && File.Exists(final)) AppUpdate.RunningExe = ExePath = final;
        if (InstallInfo.IsInstalled(ExePath)) StarterLinks.UseAppId(); // vor dem ersten Fenster und den Benachrichtigungen
        base.OnStartup(e);
        CommandLine.TakeCallerDir();
        var args = e.Args;
        if (Has(args, "--deinstallieren"))
        {
            // vom Setup beim Entfernen gestartet: ohne Fenster aufräumen
            InstallInfo.Cleanup(ExePath);
            Shutdown(0);
            return;
        }
        bool demo = Has(args, "--demo");
        bool auto = Has(args, "--auto");
        bool tray = Has(args, "--tray");
        bool restart = Has(args, "--restart");
        _mapStyles = Has(args, "--map-styles");
        _checkShots = Has(args, "--kontrolle");
        _noAnalysis = Has(args, "--ohne-analyse");
        string? lang = null;
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i].Equals("--screenshots", StringComparison.OrdinalIgnoreCase)) ScreenshotFolder = args[i + 1];
            if (args[i].Equals("--lang", StringComparison.OrdinalIgnoreCase)) lang = args[i + 1];
        }
        if (ScreenshotFolder != null)
        {
            demo = !Has(args, "--real"); // --real: echte Laufwerke nur analysieren (braucht Administratorrechte)
            AppSettings.OverridePath = Path.Combine(Path.GetTempPath(), $"gimbo-defragger-shots-{Environment.ProcessId}.json");
            RunHistory.OverridePath = Path.Combine(Path.GetTempPath(), $"gimbo-defragger-shots-{Environment.ProcessId}-history.json");
        }

        // Datenordner als Verknüpfung: lesen ja (sonst gälten Standardwerte und Autostart/Zeitplan würden entfernt), schreiben nie; einmal darauf hinweisen
        try { _dataLink = ScreenshotFolder == null ? AppSettings.LinkOnPath(AppSettings.Folder) : null; }
        catch (Exception ex) { Debug.WriteLine(ex); } // nie am Start scheitern; jede Schreibstelle prüft selbst
        // Sprache vor dem Lesen der Befehlszeile festlegen, sonst kämen Fehler und Meldungen der Befehlszeile in der Sprache von Windows
        LoadSettings(lang);

        bool resume = Has(args, "--resume");
        var cmd = ScreenshotFolder == null ? CommandLine.Parse(args) : new CliCommand();
        bool helpOnly = cmd.Action == CliAction.Help || cmd.Error != null;

        if (ScreenshotFolder == null && !helpOnly)
        {
            _single = new SingleInstance(restart ? TimeSpan.FromSeconds(15) : TimeSpan.Zero);
            if (!_single.IsFirst && cmd.Action != CliAction.None)
            {
                // Auftrag an das offene Gimbo übergeben; bei --files mit absoluten Pfaden, sonst löste es relative Angaben gegen seinen eigenen Ordner auf
                bool sent = SingleInstance.SendCommand(CommandLine.ForwardArgs(cmd));
                // nicht angenommen: vielleicht beendet sich das laufende Gimbo gerade, dann den Auftrag selbst ausführen
                if (!sent)
                {
                    _single.Dispose();
                    _single = new SingleInstance(TimeSpan.FromSeconds(5));
                }
                if (sent || !_single.IsFirst)
                {
                    ConsoleOut.Write(sent ? L.T("Auftrag an das laufende Gimbo Defragger übergeben.", "Task handed to the running Gimbo Defragger.")
                                          : L.T("Auftrag konnte nicht übergeben werden.", "The task could not be handed over."));
                    Shutdown(sent ? 0 : 1);
                    return;
                }
            }
            if (!_single.IsFirst)
            {
                // Autostart (--tray) oder Fortsetzen: das schon laufende Gimbo nicht nach vorn holen
                // ein Zeitplan-Start meldet sich auch im Infobereich (das Signal holt kein Fenster nach vorn), sonst fiele der Termin aus
                if (!resume && (!tray || auto)) _single.SignalFirst(auto);
                Shutdown();
                return;
            }
            // Wiederherstellung aus einer Sicherung: jetzt einspielen, das alte Programm ist beendet
            try { _restored = SettingsArchive.ApplyPending(null, out _restoreFailed); }
            catch (Exception ex) { Debug.WriteLine(ex); _restoreFailed = ["?"]; }
            // Neustart: das alte Programm kann beim Beenden noch gespeichert haben (z. B. was fortzusetzen ist), also frisch lesen
            LoadSettings(lang);
            // Läufe, die beim Sichern gerade liefen, nicht von selbst wieder aufnehmen
            if (_restored && !_restoreFailed.Contains("settings.json") && _settings.Pending.Count > 0)
            {
                _settings.Pending.Clear();
                _settings.Save();
            }
        }

        // Bindungen in WPF nutzen sonst en-US: „2,5“ würde als Eingabe abgelehnt
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage(L.Culture.IetfLanguageTag)));

        DispatcherUnhandledException += (_, ex) =>
        {
            if (ScreenshotFolder != null)
            {
                Directory.CreateDirectory(ScreenshotFolder);
                File.AppendAllText(Path.Combine(ScreenshotFolder, "FEHLER.txt"), ex.Exception + Environment.NewLine + Environment.NewLine);
                ex.Handled = true;
                Shutdown(1);
                return;
            }
            ex.Handled = true;
            Dialog.Info(ex.Exception.Message, DialogKind.Warning);
        };

        Controls.Palette.ColorBlind = _settings.ColorBlindMap;
        ApplyTheme();

        if (helpOnly)
        {
            string text = cmd.Error != null ? cmd.Error + Environment.NewLine + Environment.NewLine + CommandLine.Help : CommandLine.Help;
            if (!ConsoleOut.Write(text)) Dialog.Info(text, cmd.Error != null ? DialogKind.Warning : DialogKind.Info);
            Shutdown(cmd.Error != null ? 2 : 0);
            return;
        }

        MainViewModel.ApplyProcessPriority(_settings);

        _vm = new MainViewModel(_settings, demo);
        RunHistory.KeepDays = FragHistory.KeepDays = () => _settings.HistoryKeepDays;
        _ = Task.Run(() => { RunHistory.Prune(); FragHistory.Prune(); });
        // Screenshots: die Analyse beim Start ist angelaufen; die Einstellungsseite soll den echten Standard (aus) zeigen
        if (ScreenshotFolder != null) _settings.AnalyzeOnStart = false;
        _win = new MainWindow(_vm)
        {
            CanHideToTray = () => _tray?.Available == true,
            ExitRequested = ExitApp,
        };
        MainWindow = _win;
        // „Wie Windows“: Wechsel zwischen hell und dunkel sofort übernehmen, auch im Infobereich
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (_settings.Theme == ThemeChoice.System && Design.IsLight != SystemIsLight()) ApplyTheme();
        });
        // Legende nach jedem Designwechsel neu einhängen, auch wenn Windows selbst hell/dunkel umstellt
        ThemeBrushes.Changed += () => _vm?.ThemeChanged();
        _vm.ApplyTheme = ApplyTheme;
        _vm.ApplyStartOptions = ApplyStartOptions;
        _vm.CheckUpdate = CheckUpdateAsync;
        _vm.InstallUpdate = InstallUpdateAsync;
        _vm.RestartApp = () => Restart([]);
        _vm.Notify += ShowNotice;
        _vm.BatchFinished += OnBatchFinished;
        _vm.AfterRunChosen += OnAfterRunChosen;
        _vm.HeldAfter = () => _afterWaits.Current ?? PowerAfterAuto ?? (CloseAfterAuto ? AfterRunAction.CloseApp : null);
        _vm.ShowWindowRequested += ShowMainWindow;

        if (ScreenshotFolder != null)
        {
            StartScreenshots();
            return;
        }

        _notifier = new Notifier(OnNoticeActivated);
        _notifier.Register();
        _tray = new TrayIcon(new AppTrayHost(this, _vm), _notifier) { Visible = _settings.TrayIcon };
        _tray.AvailableChanged += OnTrayAvailableChanged;
        WarnBrokenSettings();
        // eingesteckte oder entfernte Laufwerke gleich zeigen, auch während eines Laufs
        if (!_vm.Demo) _drives = new DriveWatcher(() => { if (!_exiting) _vm.SyncDrives(); });
        // beim Beenden oder Neustart die Wünsche merken und danach erfüllen (sonst ginge der Start verloren)
        _single?.OnRequests(() => Dispatcher.BeginInvoke(() =>
            {
                if (_exiting) _lateShow = true;
                else ShowMainWindow();
            }), () => Dispatcher.BeginInvoke(() =>
            {
                if (_exiting) _lateAuto = true;
                // wie ein Start mit --auto: Analyse und laufende Arbeit abwarten; wartet schon eine, holt sie alles Fällige nach
                else if (_autoTask.IsCompleted) _autoTask = AutoAfterAnalysisAsync();
            }),
            a => Dispatcher.BeginInvoke(() =>
            {
                // das Deinstallieren bittet ums Beenden: Läufe sicher anhalten (bleiben nicht zum Fortsetzen stehen)
                if (a.Contains(QuitArg))
                {
                    _stopConfirmed = true;
                    _uninstalling = true;
                    ClearLateRequests();
                    ExitApp();
                    return;
                }
                // nur gültige Aufträge; weitergegeben wird der daraus neu gebildete, nie die rohen Schalter
                var cmd = CommandLine.Parse(a);
                if (cmd.Error != null || cmd.Action is CliAction.None or CliAction.Help) return;
                if (_exiting) _lateCommands.Add(CommandLine.ForwardArgs(cmd));
                else _ = RunCommandAsync(cmd, startedByIt: false);
            }));
        // nach einem Neustart sind --auto und Aufträge nur weitergereicht: Gimbo lief schon und beendet sich danach nicht
        _startedAuto = auto && !restart;
        _taskStart = _startedAuto || resume;
        bool cli = cmd.Action != CliAction.None;
        // beim Neustart entscheidet nur --tray: ein weitergereichtes --auto oder --exit soll das offene Fenster nicht verstecken
        bool hidden = ((auto || (cli && cmd.Exit)) && !restart) || tray || resume;
        if (!hidden) ShowMainWindow();
        // ohne Infobereich (Explorer noch nicht bereit oder abgestürzt) in die Taskleiste, ohne als geöffnet zu zählen: sonst endete
        // ein Zeitplan-Start nach der Pflege nicht mehr. Erst nach der Schonfrist: kommt das Symbol bei der Anmeldung etwas später,
        // bliebe sonst ein Taskleistenknopf daneben stehen
        else if (!_tray.Available) OnTrayAvailableChanged(false);
        // vor der Pflege: endet die sofort (nichts zu tun), sähe QuitTransient sonst kein laufendes Fortsetzen und beendete Gimbo
        _resumeStart = ResumeAfterStartAsync(resume);
        if (auto && _autoTask.IsCompleted) _autoTask = AutoAfterAnalysisAsync();
        if (cli) _ = RunCommandAsync(cmd, startedByIt: !restart);

        AppUpdate.CleanupOld(ExePath);
        if (!demo) ApplyStartOptions();
        if (!demo) CheckAbortedShutdown();
        // eingetragene Zeitplan-Aufgabe mit den Einstellungen abgleichen (veraltete Häufigkeit, Uhrzeit oder Programmpfad)
        if (!demo) _ = _vm.VerifyScheduleAsync();
        if (_restored && !demo)
        {
            // Explorer-Menü an die Sicherung angleichen (einschalten erledigt der Block darunter, Zeitplan und Autostart gleichen sich oben ab)
            if (!_settings.ExplorerMenu)
            {
                var exe = ExePath;
                _ = Task.Run(() => { try { ExplorerMenu.Set(false, exe); } catch { } });
            }
            if (_restoreFailed.Count == 0)
                ShowNotice(new Notice(NoticeKind.Done, L.T("Einstellungen wiederhergestellt", "Settings restored"),
                    L.T("Einstellungen, Zeitplan, Laufwerksregeln und Verlauf stammen jetzt aus der Sicherung.", "Settings, schedule, drive rules and history now come from the backup.")));
        }
        if (_restoreFailed.Count > 0 && !demo)
            ShowNotice(new Notice(NoticeKind.Warning, L.T("Wiederherstellung unvollständig", "Restore incomplete"),
                L.T($"Nicht eingespielt (Datei gesperrt oder eine Verknüpfung): {string.Join(", ", _restoreFailed)}. Bitte die Sicherung erneut wiederherstellen.",
                    $"Not restored (file locked or a link): {string.Join(", ", _restoreFailed)}. Please restore the backup again.")));
        if (!demo)
        {
            // ältere Setups trugen Startmenü, Desktop, Win+R und den Deinstaller auf die EXE ein, ein Update aus dem Programm ändert das nicht
            var exe = ExePath;
            _ = Task.Run(() =>
            {
                try
                {
                    var launch = LaunchPath(exe);
                    StarterLinks.PointToStarter(exe, launch);
                    StarterLinks.UninstallViaStarter(exe, launch);
                    // der Deinstaller älterer Setups löscht diesen Ordner samt Inhalt: nur Admins dürfen dort etwas anlegen, sonst ließe sich das Löschen umlenken
                    if (launch != exe) AdminFolder.Ensure("GimboDefragger");
                    StarterLinks.PointPinsToStarter(exe, launch); // zuletzt: die Dateien gestaltet der Benutzer, ein Fehler dort soll nichts aufhalten
                }
                catch (Exception ex) { Debug.WriteLine(ex); }
            });
        }
        if (!demo && _settings.ExplorerMenu)
        {
            // Pfad auffrischen, falls die EXE verschoben wurde (im Hintergrund); klappt das nicht, den Schalter an den echten Zustand angleichen.
            var exe = ExePath;
            _ = Task.Run(() =>
            {
                try { return ExplorerMenu.Set(true, exe, LaunchPath(exe)) == null && ExplorerMenu.IsInstalled(); }
                catch { return false; }
            }).ContinueWith(t =>
            {
                if (t.Result) return;
                Dispatcher.BeginInvoke(() =>
                {
                    if (_exiting || !_settings.ExplorerMenu) return;
                    _settings.ExplorerMenu = false;
                    _settings.Save();
                }, DispatcherPriority.Background);
            }, TaskScheduler.Default);
        }
        // installierte Fassung: nach einem Update aus dem Programm die Version unter „Apps“ nachziehen
        if (!_vm.Demo) _ = Task.Run(() => InstallInfo.RefreshVersion(ExePath, MainViewModel.AppVersion));
        // neues Icon nach einem Update: Startmenü und angeheftete Symbole sollen es gleich zeigen
        if (!_vm.Demo) IconCache.RefreshOnce(_settings, MainViewModel.AppVersion);
        _ = UpdateLoopAsync();
    }

    private static bool Has(string[] args, string a) => args.Any(x => x.Equals(a, StringComparison.OrdinalIgnoreCase));

    /// <summary>Einstellungen lesen (Screenshots: feste Werte) und die Sprache setzen; --lang hat Vorrang.</summary>
    private void LoadSettings(string? lang)
    {
        _settings = ScreenshotFolder != null
            ? new AppSettings { CheckHealthFirst = false, Notifications = false, AnalyzeOnStart = !_noAnalysis }
            : AppSettings.Load();
        L.Set(lang switch { "de" => UiLanguage.German, "en" => UiLanguage.English, _ => _settings.Language });
        CultureInfo.DefaultThreadCurrentCulture = L.Culture;
        CultureInfo.DefaultThreadCurrentUICulture = L.Culture;
        Thread.CurrentThread.CurrentCulture = L.Culture;
        Thread.CurrentThread.CurrentUICulture = L.Culture;
    }

    private string? _dataLink;

    private void WarnBrokenSettings()
    {
        if (_dataLink != null)
            ShowNotice(new Notice(NoticeKind.Warning, L.T("Datenordner ist eine Verknüpfung", "Data folder is a link"),
                L.T("Gimbo liest und speichert aus Sicherheitsgründen nichts durch eine Verknüpfung (Einstellungen, Verlauf, Berichte); Autostart und Zeitplan bleiben, wie sie sind. Bitte wieder als normalen Ordner anlegen: ",
                    "For safety Gimbo reads and saves nothing through a link (settings, history, reports); autostart and schedule stay as they are. Please make it a normal folder again: ") + _dataLink));
        string? text = null;
        if (_settings.RestoredFromBackup)
            text = L.T("Die Einstellungen waren unlesbar und wurden aus der Sicherung geholt.", "The settings were unreadable and were restored from the backup.");
        else if (_settings.LoadFailed && _dataLink == null || _settings.BrokenCopy != null)
            text = L.T("Die Einstellungen waren unlesbar und wurden zurückgesetzt.", "The settings were unreadable and have been reset.")
                   + (_settings.BrokenCopy is { } copy
                       ? L.T(" Die alte Datei liegt als Kopie daneben: ", " The old file was kept as a copy: ") + copy
                       : "");
        if (text != null) ShowNotice(new Notice(NoticeKind.Warning, L.T("Einstellungen", "Settings"), text));
    }

    public void ShowMainWindow()
    {
        // beim Beenden nicht kurz aufblitzen lassen (Wünsche einer zweiten Instanz merkt OnRequests)
        if (_win == null || _exiting) return;
        _windowShown = true;
        if (!_win.IsVisible) _win.Show();
        // ein maximiertes Fenster kommt maximiert zurück (sonst speicherte Gimbo es beim Schließen auch so)
        if (_win.WindowState == WindowState.Minimized) _win.WindowState = _win.RestoreState;
        _win.Activate();
    }

    private DispatcherTimer? _trayLost;

    /// <summary>Symbol im Infobereich bleibt weg (Explorer abgestürzt): nach einer Schonfrist das versteckte Fenster minimiert in die Taskleiste holen, sonst wäre das Programm nicht erreichbar.</summary>
    private void OnTrayAvailableChanged(bool available)
    {
        if (available || _exiting || _win is not { IsVisible: false }) return;
        if (_trayLost == null)
        {
            _trayLost = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            _trayLost.Tick += (_, _) =>
            {
                _trayLost!.Stop();
                if (_tray?.Available != true) ShowMinimizedQuietly();
            };
        }
        _trayLost.Stop();
        _trayLost.Start();
    }

    /// <summary>Verstecktes Fenster minimiert in die Taskleiste, ohne es zu aktivieren; bewusst ohne _windowShown: automatische Läufe enden danach weiter leise.</summary>
    private void ShowMinimizedQuietly()
    {
        if (_win is not { IsVisible: false } || _exiting) return;
        _win.ShowActivated = false;
        _win.WindowState = WindowState.Minimized;
        _win.Show();
        _win.ShowActivated = true;
        // holt der Nutzer es aus der Taskleiste, benutzt er es: dann schließt ein Zeitplan-Lauf es nicht mehr
        _win.Activated -= OnWindowUsed;
        _win.Activated += OnWindowUsed;
    }

    private void OnWindowUsed(object? sender, EventArgs e)
    {
        _windowShown = true;
        if (_win != null) _win.Activated -= OnWindowUsed;
    }

    public async void ExitApp()
    {
        if (_exiting) return;
        // auch eine Analyse oder Vorbereitung zählt: sonst könnten während des Beendens noch Läufe starten
        if (_vm != null && _vm.AnyRunning && ScreenshotFolder == null && !_stopConfirmed)
        {
            if (!Dialog.Ask(L.T("Sicher anhalten und beenden?\n\nEs laufen noch Optimierungen. Jede Datei bleibt gültig, der Rest wird beim nächsten Mal erledigt.",
                                "Stop safely and exit?\n\nOptimizations are still running. Every file stays valid; the rest will be done next time."),
                            L.T("Anhalten und beenden", "Stop and exit"), L.T("Weiterlaufen lassen", "Keep running")))
                return;
            if (_exiting) return; // während der Frage beendet schon ein anderer Weg
        }
        // Symbol gleich entfernen: während des Wartens soll es nicht mehr zum Öffnen einladen
        if (_tray != null) _tray.Visible = false;
        await StopForExitAsync();
        _tray?.Dispose();
        _notifier?.Dispose();
        _drives?.Dispose();
        if (_win != null) _win.ReallyClose = true;
        _win?.Close();
        await StopListeningAsync();
        _single?.Dispose();
        // beim Deinstallieren nie neu starten: die EXE wäre für den Deinstallierer belegt
        if (HasLateRequest && !_uninstalling && ExePath.Length > 0)
        {
            try
            {
                // wollte auch jemand das Fenster sehen: nicht versteckt starten und nach Zeitplan oder --exit nicht selbst beenden
                string late = LateArgs();
                if (_lateShow && late.Length > 0) late = "--restart " + late;
                StartGimbo(ExePath, late);
                SendLateRest();
            }
            catch { }
        }
        Shutdown(_exitCode);
    }

    /// <summary>Für Skripte: 1, wenn der Auftrag, mit dem Gimbo gestartet wurde, nicht oder nicht ganz ging.</summary>
    private int _exitCode;

    /// <summary>Neue Aufträge warten ab jetzt auf den neuen Prozess; einen gerade gelesenen noch annehmen und die übergebenen (BeginInvoke) abarbeiten, bevor die Liste für ihn entsteht.</summary>
    private async Task StopListeningAsync()
    {
        if (_single != null) await _single.StopListening();
        await Dispatcher.Yield(DispatcherPriority.Background);
    }

    private async Task StopForExitAsync()
    {
        _exiting = true;
        if (_vm != null) _vm.ShuttingDown = true; // angehaltene Läufe bleiben zum Fortsetzen stehen
        _trayLost?.Stop();
        // Fenster gleich ausblenden: das Warten auf das Anhalten (bis zu 10 s) soll nicht wie ein Hänger wirken;
        // Lage und Größe sichern, bevor ein neuer Prozess die Einstellungen liest
        _win?.SavePlacement();
        _win?.Hide();
        await StopRunsAsync();
        // ein Bericht wartet noch aufs Netzlaufwerk (höchstens zwei Minuten): Beenden nähme ihn mit
        // Deinstallieren und ein neuer Start warten nicht darauf
        for (int i = 0; i < 600 && !_uninstalling && !HasLateRequest && _vm is { LateReports.IsCompleted: false }; i++) await Task.Delay(250);
        _vm?.ForgetUnstartedAutoRun();
        if (_uninstalling) _settings.Pending.Clear(); // deinstalliert: nichts nach einer Neuinstallation ungefragt fortsetzen
        _settings.Save();
        await WaitForWindowsTasksAsync();
    }

    /// <summary>Alle Läufe anhalten und höchstens einige Sekunden warten, bis sie sauber beendet und im Verlauf stehen.</summary>
    private async Task StopRunsAsync()
    {
        if (_vm == null) return;
        _vm.StopAll();
        for (int i = 0; i < 100 && _vm.Drives.Any(d => d.IsWorking); i++)
            await Task.Delay(100);
    }

    /// <summary>Höchstens 20 s auf die Aufgabenplanung warten: ein mittendrin abgebrochenes schtasks ließe die Aufgabe halb angelegt stehen.</summary>
    private async Task WaitForWindowsTasksAsync()
    {
        var pending = _vm == null ? _autostartChain : Task.WhenAll(_vm.ResumeTaskPending, _autostartChain);
        try { await Task.WhenAny(pending, Task.Delay(TimeSpan.FromSeconds(20))); }
        catch { }
    }

    private async void Restart(string[] extra) => await RestartAsync(extra);

    /// <summary>Neu starten. false: kein Neustart (abgelehnt, schon beim Beenden oder gescheitert), dieses Programm läuft weiter.</summary>
    private async Task<bool> RestartAsync(string[] extra, bool unattended = false)
    {
        bool wasVisible = false;
        try
        {
            var exe = ExePath;
            if (_exiting) return false;
            if (exe.Length == 0
                || (_vm != null && _vm.AnyRunning && !_stopConfirmed
                    && !Dialog.Ask(L.T("Sicher anhalten und neu starten?\n\nEs laufen noch Optimierungen. Jede Datei bleibt gültig, der Rest wird beim nächsten Mal erledigt.",
                                       "Stop safely and restart?\n\nOptimizations are still running. Every file stays valid; the rest will be done next time."),
                                   L.T("Anhalten und neu starten", "Stop and restart"), L.T("Weiterlaufen lassen", "Keep running")))
                || _exiting) // während der Frage kam Beenden oder Deinstallieren
            {
                SettingsArchive.DiscardPending(); // eine bereitgelegte Wiederherstellung käme sonst irgendwann später überraschend
                return false;
            }
            wasVisible = _win?.IsVisible == true;
            await StopForExitAsync();
            // erst jetzt, nach allem Warten: wollte inzwischen jemand das Fenster sehen, nicht versteckt neu starten,
            // und was kam (Zeitplan, Auftrag aus dem Explorer), an den neuen Prozess weitergeben
            await StopListeningAsync();
            if (_lateShow) extra = extra.Where(a => a is not ("--tray" or "--resume")).ToArray(); // --resume beendete den neuen Prozess gleich
            if (_autoPending) _lateAuto = true; // wartende Zeitplan-Pflege an den neuen Prozess
            var args = string.Join(" ", extra.Where(a => a.Length > 0).Append("--restart").Concat(_vm?.Demo == true ? ["--demo"] : []).Append(LateArgs()).Where(a => a.Length > 0));
            // während des Wartens kam das Deinstallieren: nur beenden, sonst wäre die EXE für den Deinstallierer belegt
            if (!_uninstalling)
                StartGimbo(exe, args);
        }
        catch (Exception ex)
        {
            _exiting = false;
            _stopConfirmed = false;
            if (_vm != null)
            {
                _vm.ShuttingDown = false;
                // angehaltene Läufe gehen in dieser Sitzung weiter, mit der vor einem Update gewählten Danach-Aktion
                _vm.RequeueInterrupted(_settings.ResumeAfter);
            }
            if (wasVisible) _win?.Show();
            SettingsArchive.DiscardPending();
            // niemand davor: ein Dialog hielte den versteckten Prozess auf, bis jemand klickt
            if (unattended) ShowNotice(new Notice(NoticeKind.Error, L.T("Neustart nicht möglich", "Restart not possible"), ex.Message));
            else Dialog.Info(ex.Message, DialogKind.Warning);
            ReplayLateRequests();
            return false;
        }
        // Der neue Prozess läuft: dieses Programm in jedem Fall beenden
        try
        {
            _notifier?.Dispose(); // „Neue Version verfügbar“ böte sonst die eben installierte an
            _tray?.Dispose();
            if (_win != null) _win.ReallyClose = true;
            _win?.Close();
            _single?.Dispose();
        }
        catch
        {
            // nichts darf das Beenden aufhalten
        }
        // erst ohne Sperre: sonst hielte sich der neue Prozess (wartet 15 s auf sie) für eine zweite Instanz
        if (!_uninstalling) SendLateRest();
        Shutdown();
        return true;
    }

    /// <summary>Abmelden oder Herunterfahren: Läufe anhalten und Einstellungen sichern, ohne Rückfrage.</summary>
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        _exiting = true;
        if (_vm != null) _vm.ShuttingDown = true; // angehaltene Läufe bleiben zum Fortsetzen stehen
        try
        {
            _vm?.StopAll();
            // eine noch nicht gestartete Automatik zählt nicht als erledigt (die Fortsetzung danach kommt nicht mehr dazu)
            _vm?.ForgetUnstartedAutoRun();
            _win?.SavePlacement();
            // selbst gestartetes Herunterfahren: hält es ein anderes Programm auf, holt der nächste Start Hinweis und Berichte nach
            if (_shutdownAt is { } at && DateTime.UtcNow - at < TimeSpan.FromMinutes(10))
            {
                _settings.ShutdownAt = at;
                _settings.ShutdownReports = _vm?.HeldReportCount ?? 0;
            }
            _settings.Save();
            if (_win != null) _win.ReallyClose = true;
            _tray?.Dispose();
            _notifier?.Dispose();
        }
        catch
        {
            // Windows wartet nicht lange; nichts darf das Abmelden aufhalten
        }
    }

    private void ApplyTheme() => Design.Apply(_settings.Theme switch
    {
        ThemeChoice.Light => Look.Light,
        ThemeChoice.Warm => Look.Warm,
        ThemeChoice.Dark => Look.Dark,
        _ => SystemIsLight() ? Look.Light : Look.Dark,
    });

    /// <summary>App-Modus von Windows; bei Kontrastdesigns zählt deren Fensterfarbe („Kontrast Weiß“ ist hell).</summary>
    private static bool SystemIsLight()
    {
        if (SystemParameters.HighContrast) return Contrast.Luminance(SystemColors.WindowColor) > 0.5;
        try { return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is not 0; }
        catch { return true; }
    }

    /// <summary>Aufgabenplanung der Reihe nach im Hintergrund: schtasks kann Sekunden dauern, die feste Reihenfolge verhindert, dass schnelles Umschalten Anlegen und Löschen vertauscht.</summary>
    private Task _autostartChain = Task.CompletedTask;

    private void ApplyStartOptions()
    {
        if (_tray != null) _tray.Visible = _settings.TrayIcon;
        if (_vm?.Demo == true) return;
        if (_settings.LoadFailed) return; // Einstellungen unlesbar: Autostart nicht versehentlich entfernen
        // Werte hier auf der Oberfläche lesen, schtasks läuft danach im Hintergrund
        bool on = _settings.StartWithWindows;
        bool minimized = _settings.StartMinimized && _settings.TrayIcon;
        string exe = ExePath;
        _autostartChain = _autostartChain.ContinueWith(_ =>
        {
            string? err;
            try { err = WindowsTasks.SetAutostart(on, minimized, exe); }
            catch (Exception ex) { err = ex.Message; }
            if (err == null) return;
            // außerhalb von „Programme“: einmal mit Grund ausschalten statt bei jedem Start zu warnen
            bool turnOff = on && WindowsTasks.RefusedAsUnsafe(err, exe);
            Dispatcher.BeginInvoke(() =>
            {
                if (turnOff && _settings.StartWithWindows)
                {
                    _settings.StartWithWindows = false;
                    _settings.Save();
                    _vm?.RefreshSettings();
                }
                ShowNotice(new Notice(NoticeKind.Warning, turnOff ? L.T("Autostart ausgeschaltet", "Autostart turned off") : L.T("Autostart", "Autostart"), err));
            });
        }, TaskScheduler.Default);
    }

    private void ShowNotice(Notice n)
    {
        if (!_settings.Notifications && n.Kind is NoticeKind.Done or NoticeKind.Info) return;
        _notifier?.Show(n);
    }

    private void OnNoticeActivated(string action)
    {
        switch (action)
        {
            case Notifier.ActionUpdate:
                ShowMainWindow();
                _win?.ShowPage("settings");
                break;
            case Notifier.ActionReports:
                ShowMainWindow();
                _win?.ShowPage("reports");
                break;
            case not null when action.StartsWith(Notifier.ActionSmart, StringComparison.Ordinal):
                ShowMainWindow();
                _win?.ShowPage("drives");
                _vm?.ShowSmartOf(action[Notifier.ActionSmart.Length..]);
                break;
            case Notifier.ActionInstall:
                _ = InstallUpdateAsync();
                break;
            default:
                ShowMainWindow();
                break;
        }
    }

    /// <summary>Auftrag von der Befehlszeile oder aus dem Explorer. startedByIt: dieser Start hat das Programm geöffnet (dann gilt --exit).</summary>
    private async Task RunCommandAsync(CliCommand cmd, bool startedByIt)
    {
        if (_vm == null || cmd.Action is CliAction.None or CliAction.Help) return;
        if (cmd.Error != null)
        {
            ShowNotice(new Notice(NoticeKind.Warning, L.T("Befehl nicht verstanden", "Command not understood"), cmd.Error));
            return;
        }
        // öffnet der Nutzer das Fenster, während der Befehl läuft, arbeitet er darin: dann nicht mit --exit unter ihm schließen
        bool shownAtStart = _windowShown;
        // erst die automatische Analyse beim Start abwarten, sonst wäre das Laufwerk „beschäftigt“
        while (_vm.Drives.Any(d => d.State == DriveState.Analyzing)) await Task.Delay(250); // ohne Grenze, wie die Automatik
        if (!cmd.Exit || !startedByIt) ShowMainWindow();
        if (cmd.Job != Core.Engine.JobKind.Files) ConsoleOut.Write(L.T("Gimbo Defragger arbeitet …", "Gimbo Defragger is working …"));
        string result = await _vm.ExecuteAsync(cmd);
        if (startedByIt && cmd.Exit && _vm.CommandFailed) _exitCode = 1;
        ConsoleOut.Write(result);
        // eine wartende Zeitplan-Pflege erst erledigen lassen (dann beendet OnBatchFinished)
        await _autoTask;
        await PowerSettledAsync();
        if (startedByIt && cmd.Exit && MayQuit(shownAtStart)) QuitTransient();
    }

    private bool MayQuit(bool? shownWhenAsked) =>
        _vm != null && AfterRunLogic.MayQuit(shownWhenAsked, _windowShown, _settings.StartWithWindows, _vm.AnyRunning, _vm.PowerWaits > 0);

    /// <summary>Wartet „Danach“ auf Ruhe (<see cref="WaitForQuietAsync"/>), erst das abwarten: wer vorher endet, lässt die Aktion fallen.</summary>
    private async Task PowerSettledAsync()
    {
        while (!_exiting && _vm is { PowerWaits: > 0 }) await Task.Delay(1000);
    }

    private Task _resumeStart = Task.CompletedTask;
    private bool _quitAfterResume;
    /// <summary>Ein kurzlebiger Start wollte schon enden (Fenster damals offen oder nicht): nach dem Fortsetzen trotzdem beenden.</summary>
    private bool? _exitShown;

    /// <summary>
    /// Kurzlebiger Start (Zeitplan, --exit) am Ende. Hält er nach einem Neustart beim Anmelden die Sperre, beendet sich der Start
    /// zum Fortsetzen sofort wieder: wartende Läufe darum erst selbst fortsetzen (wie dieser), dann beenden.
    /// </summary>
    private void QuitTransient()
    {
        // AutomaticRun: die Pflege meldet ihr Ende noch vor dem Einplanen zu warmer Laufwerke
        if (_vm is { Demo: false } && (_vm.HasLeftovers || _settings.Pending.Count > 0 || _vm.HeatWaiting || _vm.AutomaticRun))
        {
            _exitShown ??= _windowShown;
            _quitAfterResume = true;
            // läuft das Fortsetzen noch, beendet es danach selbst
            if (_resumeStart.IsCompleted) _resumeStart = ResumeThenQuitAsync();
            return;
        }
        _exitShown ??= _windowShown;
        _ = QuitWhenQuietAsync();
    }

    private async Task QuitWhenQuietAsync()
    {
        if (!await UpdateThenExitAsync()) return;
        _quitAfterResume = true;
        if (_resumeStart.IsCompleted) _resumeStart = ResumeThenQuitAsync();
    }

    /// <summary>
    /// Update versuchen, dann beenden. Suche und Download dauern: danach neu prüfen. true: inzwischen läuft etwas, danach erneut;
    /// ein inzwischen geöffnetes Fenster bleibt offen.
    /// </summary>
    private async Task<bool> UpdateThenExitAsync()
    {
        if (await UpdateBeforeQuitAsync() || _exiting || _vm == null) return false;
        // ein Update der stündlichen Prüfung (Skript-Start, kein Update vor dem Beenden) nicht mitten im Download abbrechen
        while (_installingUpdate && !_exiting) await Task.Delay(500);
        if (_exiting) return false;
        if (_vm.AnyRunning || _vm.AutomaticRun || _autoPending || _vm.PowerWaits > 0 || CloseAfterAuto || PowerAfterAuto != null || !_heldForHeat.IsCompleted || _shutdownUpdate is { IsCompleted: false }) return true;
        if (MayQuit(_exitShown)) ExitApp();
        return false;
    }

    /// <summary>Neustart nach einem Update aus einem kurzlebigen Start: der neue Prozess beendet sich ebenfalls gleich (--resume).</summary>
    private bool _quietRestart;
    /// <summary>Update nur tauschen, nicht neu starten: gilt ab dem nächsten Start (vor dem Herunterfahren). Bleibt, bis das Herunterfahren entschieden ist.</summary>
    private bool _swapOnly;
    /// <summary>Update vor dem Beenden, von allen Beenden-Wegen geteilt (sonst stritten sie um _quietRestart und _swapOnly).</summary>
    private Task<bool> _quitUpdate = Task.FromResult(false);

    /// <summary>
    /// Start der Aufgabenplanung (Zeitplan, Fortsetzen) vor dem Beenden: ein Update jetzt installieren, sonst käme es bei reinen
    /// Zeitplan-Nutzern nie an (während der Pflege wird nicht installiert, danach endet der Prozess). Nicht bei Skripten (--exit):
    /// die warteten sonst auf den Download. swapOnly: nur tauschen, ohne Neustart (vor dem Herunterfahren). true: der Neustart läuft.
    /// </summary>
    private Task<bool> UpdateBeforeQuitAsync(bool swapOnly = false)
    {
        if (swapOnly) _swapOnly = true;
        if (_quitUpdate.IsCompleted) _quitUpdate = UpdateBeforeQuitCoreAsync();
        return _quitUpdate;
    }

    private async Task<bool> UpdateBeforeQuitCoreAsync()
    {
        if (_vm == null || _vm.Demo || _exiting || !_taskStart || !_settings.AutoUpdate || !_settings.UpdateCheck) return false;
        _quietRestart = true;
        try
        {
            // installiert gerade die stündliche Prüfung: abwarten, sie startet dann ebenfalls leise neu
            while (_installingUpdate) await Task.Delay(500); // endet nur bei gescheitertem Neustart, sonst endet der Prozess
            if (_exiting) return true;
            // fand die Suche etwas und darf installieren, installiert sie selbst
            // ein Fund einer früheren Suche lebte nur in deren Prozess: hier einmal selbst suchen, auch vor Ablauf der 20 h
            if (_release == null && !_updateSearched) await CheckUpdateAsync(false);
            else if (_release != null && _vm.UpdateAvailable && !ReferenceEquals(_release, _autoFailed) && !_installingUpdate && MayAutoInstall())
                await InstallUpdateAsync(auto: true);
        }
        finally { _quietRestart = false; }
        return _exiting;
    }

    /// <summary>Beim Start: unterbrochene Läufe fortsetzen. Mit --resume (Aufgabe „Fortsetzen“) danach leise beenden.</summary>
    private async Task ResumeAfterStartAsync(bool resumeStart)
    {
        if (_vm == null) return;
        if (_vm.Demo) return;
        _quitAfterResume |= resumeStart;
        // vor einem Update gewählt (z. B. „Herunterfahren“): gilt nur für gleich weitergehende Läufe; sofort lesen und löschen, sonst griffe es Tage später bei einem anderen Start
        var after = _settings.ResumeAfter;
        if (after != null)
        {
            _settings.ResumeAfter = null;
            _settings.Save();
        }
        // Windows erst zur Ruhe kommen lassen; beim normalen Start nicht sofort loslegen
        await Task.Delay(TimeSpan.FromSeconds(resumeStart ? 5 : 20));
        // Analyse beim Start und wartende geplante Pflege abwarten: sonst gälte das Laufwerk als beschäftigt, --resume beendete sich zu früh oder das Fortsetzen schnappte der Pflege das Laufwerk weg
        while (!_exiting && (_autoPending || _vm.Drives.Any(d => d.State == DriveState.Analyzing))) await Task.Delay(500); // ohne Grenze, wie die Automatik
        if (_exiting) return;
        await _vm.ResumePendingAsync(after);
        await ResumeThenQuitAsync();
    }

    /// <summary>„Danach“ wartet auf Ruhe (der Neustart ließe Herunterfahren ausfallen) oder ein Dialog ist offen (Eingabe ginge verloren).</summary>
    private static bool AutoUpdateWouldInterrupt(MainViewModel vm) => vm.PowerWaits > 0 || System.Windows.Interop.ComponentDispatcher.IsThreadModal;

    /// <summary>
    /// Lief schon etwas (z. B. die geplante Pflege), warten die Läufe: danach gleich fortsetzen (nicht erst beim 30-s-Takt,
    /// sonst beendete sich Gimbo in der Lücke), erst dann leise beenden.
    /// </summary>
    private async Task ResumeThenQuitAsync()
    {
        if (_vm == null) return;
        do
        {
            while (_quitAfterResume && !_exiting)
            {
                // wartet „Danach“ auf Ruhe, startet ResumeLeftovers nichts: erst abwarten, sonst blieben die Läufe bis zur nächsten Anmeldung liegen
                while (!_exiting && (_vm.AnyRunning || _vm.PowerWaits > 0 || _vm.AutomaticRun)) await Task.Delay(2000);
                // eine inzwischen gemeldete Zeitplan-Pflege erst erledigen lassen (wie beim Befehl mit --exit), sonst fiele sie still aus
                if (!_autoTask.IsCompleted) { await _autoTask; continue; }
                if (!_heldForHeat.IsCompleted) { await _heldForHeat; continue; }
                if (_shutdownUpdate is { IsCompleted: false } su) { await su; continue; }
                if (_exiting || !(_vm.HasLeftovers || _vm.HeatWaiting)) break;
                _vm.ResumeLeftovers();
                await Task.Delay(2000);
                if (!_vm.AnyRunning)
                {
                    // zu warm: der Takt versucht es nach der Wartezeit erneut (höchstens 6 h)
                    if (_vm.HeatWaiting) { await Task.Delay(30_000); continue; }
                    break; // nichts startbar (Laufwerk fehlt, Pflege aus): nicht endlos warten
                }
            }
            await PowerSettledAsync();
            // nur für das Fortsetzen gestartet und nie geöffnet, oder ein kurzlebiger Start, dessen Fenster seither niemand geöffnet hat
            if (!_quitAfterResume || _exiting || !MayQuit(_exitShown)) return;
        }
        while (await UpdateThenExitAsync());
    }


    /// <summary>Das Anhalten laufender Optimierungen ist schon bestätigt (Update): Beenden/Neustart fragen nicht noch einmal.</summary>
    private bool _stopConfirmed;
    private bool _uninstalling;

    private async Task AutoAfterAnalysisAsync()
    {
        if (_vm == null) return;
        // laufende Analyse (beim Start eingestellt) abwarten; die Pflege liest fehlende Laufwerke selbst ein
        _autoPending = _vm.SchedulePending = true;
        try
        {
            // ohne Obergrenze: eine große Platte, deren Analyse länger dauert, fiele sonst aus der Pflege; läuft schon etwas
            // (fortgesetzte Läufe nach dem Anmelden, ein Lauf von Hand), danach: sonst bräche die Pflege still ab; wartet „Danach“
            // auf Ruhe, ebenfalls (ein Start jetzt bräche das gewählte Herunterfahren ab, wie bei Leerlauf und Fortsetzen)
            while (!_exiting && (_vm.AnyRunning || _vm.PowerWaits > 0 || _vm.Drives.Any(d => d.State == DriveState.Analyzing)))
                await Task.Delay(500);
        }
        finally
        {
            // beim Beenden bleibt sie als wartend stehen: ein Neustart gibt sie weiter (oder holt sie nach, wenn er scheitert)
            if (!_exiting) _autoPending = _vm.SchedulePending = false;
        }
        if (_exiting) return;
        var started = DateTime.Now;
        await _vm.RunAutomaticAsync("schedule");
        // „Danach: Programm beenden / Energiesparen / Ruhezustand / Herunterfahren“ kam, während diese Pflege wartete: jetzt einlösen, sobald auch sonst nichts mehr läuft
        // (an dieser Pflege hängen, nicht an irgendeinem späteren Durchgang, sonst schlösse Tage später die Leerlauf-Pflege)
        if (!CloseAfterAuto && PowerAfterAuto == null) return;
        await RunHeldAfterAsync(started, heat: false);
    }

    /// <summary>Zurückgehaltene Danach-Aktion, während eine Nachholung wegen Hitze wartet.</summary>
    private Task _heldForHeat = Task.CompletedTask;

    /// <summary>Zurückgehaltene Danach-Aktion einlösen, sobald nichts mehr läuft (heat: auch keine Nachholung wegen Hitze mehr wartet).</summary>
    private async Task RunHeldAfterAsync(DateTime started, bool heat)
    {
        if (_vm == null) return;
        // auch die eigene Danach-Wahl der Pflege abwarten (wartet sie auf Ruhe, um herunterzufahren, schlösse Gimbo sonst vorher)
        while (!_exiting && (CloseAfterAuto || PowerAfterAuto != null)
               && (_vm.AnyRunning || _vm.PowerWaits > 0 || _vm.HeatWaiting || (heat && (_vm.AutomaticRun || _autoPending))))
            await Task.Delay(heat ? 2000 : 500);
        bool close = CloseAfterAuto && !_exiting;
        var power = _exiting ? null : PowerAfterAuto;
        CloseAfterAuto = false;
        PowerAfterAuto = null;
        // wie nach dem Lauf selbst: auf Ruhe warten, bei Benutzung auslassen und die zurückgehaltenen Berichte dann zeigen
        if (power is { } p) OnBatchFinished(new BatchOutcome(false, 1, Started: started, AfterThisRun: p));
        // Stunden später (Hitze): wer gerade im Fenster arbeitet, dem nicht unter den Händen schließen
        else if (close && heat && UserAtWindow)
            ShowNotice(new Notice(NoticeKind.Info, L.T("Gimbo bleibt offen", "Gimbo stays open"),
                L.T("Das Fenster wird gerade benutzt; „Danach: Programm beenden“ wurde ausgelassen.", "The window is in use; “Afterwards: Exit program” was skipped.")));
        else if (close) CloseAfterRun();
    }

    /// <summary>„Danach: Programm beenden“; ein offener Dialog (Regeln, Rückfrage) schlösse mit, die Eingabe ginge verloren.</summary>
    private void CloseAfterRun()
    {
        if (System.Windows.Interop.ComponentDispatcher.IsThreadModal)
            ShowNotice(new Notice(NoticeKind.Info, L.T("Gimbo bleibt offen", "Gimbo stays open"),
                L.T("Ein Dialog ist noch offen; „Danach: Programm beenden“ wurde ausgelassen.", "A dialog is still open; “Afterwards: Exit program” was skipped.")));
        // nie geöffneter Start der Aufgabenplanung: wie nach getaner Arbeit (Update, wartende Läufe), sonst käme kein Update an
        else if (_taskStart && MayQuit(null)) QuitTransient();
        else ExitApp();
    }

    /// <summary>Update vor dem Herunterfahren, null: noch keins versucht.</summary>
    private Task? _shutdownUpdate;

    private async Task UpdateThenShutdownAsync(BatchOutcome outcome)
    {
        if (_vm == null) return;
        // die Pflege meldet ihr Ende, bevor sie abgeschlossen ist; solange installiert das Update nicht
        while (!_exiting && (_vm.AutomaticRun || _autoPending)) await Task.Delay(500);
        // wie beim Warten auf Ruhe: Leerlauf und Fortsetzen starten nicht dazwischen, sonst fiele das Herunterfahren weg
        var wait = BeginAfterWait(outcome);
        try { await UpdateBeforeQuitAsync(swapOnly: true); }
        finally { outcome = EndAfterWait(wait, outcome); }
        if (_exiting) return;
        // inzwischen läuft wieder etwas (Wunsch): nicht mitten hinein herunterfahren; ein späteres Update startet wieder neu
        if (_vm.AnyRunning)
        {
            _swapOnly = false;
            _vm.ReleaseHeldReports(show: !outcome.Automatic);
            return;
        }
        FinishAfterRun(outcome);
        // nicht heruntergefahren (ausgelassen oder abgelehnt): spätere Updates starten wieder neu
        if (_shutdownAt == null) _swapOnly = false;
    }

    private void OnBatchFinished(BatchOutcome outcome)
    {
        if (_vm == null || _exiting) return;
        // ein Nachtbericht wartet noch aufs Netzlaufwerk: erst speichern lassen, Beenden oder Ausschalten nähme ihn mit
        if (!_vm.LateReports.IsCompleted) { _ = AfterLateReportsAsync(outcome); return; }
        FinishAfterRun(outcome);
    }

    private async Task AfterLateReportsAsync(BatchOutcome outcome)
    {
        if (_vm == null) return;
        var wait = BeginAfterWait(outcome); // solange startet nichts Neues und nichts beendet Gimbo
        try { await Task.WhenAny(_vm.LateReports, Task.Delay(TimeSpan.FromSeconds(150))); }
        finally { outcome = EndAfterWait(wait, outcome); }
        if (_exiting) return;
        // inzwischen läuft wieder etwas (Zeitplan, Leerlauf, Wunsch): kein Herunterfahren oder Schließen mitten hinein
        if (_vm.AnyRunning)
        {
            _vm.ReleaseHeldReports(show: !outcome.Automatic);
            return;
        }
        FinishAfterRun(outcome);
    }

    /// <summary>„Danach“ neu gewählt, während eine zurückgehaltene Aktion wartet: die letzte Wahl gilt, „Nichts“ hebt sie auf.</summary>
    private void OnAfterRunChosen(AfterRunAction action)
    {
        if (_vm == null) return;
        if (_afterWaits.Current != null)
        {
            _afterWaits.Pick(action, DateTime.Now);
            _vm.HeldAfterChanged();
            CloseAfterAuto = false;
            PowerAfterAuto = null;
            // „Programm beenden“ schlösse die Berichte gleich wieder
            if (action is AfterRunAction.Nothing or AfterRunAction.CloseApp) _vm.ReleaseHeldReports(show: action == AfterRunAction.Nothing);
            return;
        }
        if (!CloseAfterAuto && PowerAfterAuto == null) return;
        CloseAfterAuto = action == AfterRunAction.CloseApp;
        PowerAfterAuto = action is AfterRunAction.Sleep or AfterRunAction.Hibernate or AfterRunAction.Shutdown ? action : null;
        if (PowerAfterAuto == null) _vm.ReleaseHeldReports(show: true);
    }

    private AfterRunAction Planned(BatchOutcome outcome) => _vm is not { Demo: false } ? AfterRunAction.Nothing
        : AfterRunLogic.Decide(outcome.AfterThisRun, _settings.After,
            AfterRunLogic.Blocked(outcome.AfterThisRun, outcome.Stopped, filesOnly: false, outcome.IdleOnly || outcome.LightOnly), outcome.Completed);

    /// <summary>Die Danach-Aktion wartet: Leerlauf und Fortsetzen starten nicht dazwischen, sie steht in der Leiste und lässt sich ändern.</summary>
    private AfterWaits.Wait BeginAfterWait(BatchOutcome outcome)
    {
        _vm!.PowerWaits++;
        var wait = _afterWaits.Begin(Planned(outcome));
        _vm.HeldAfterChanged();
        return wait;
    }

    /// <summary>Ende des Wartens: wurde inzwischen neu gewählt, gilt das, und Ruhe zählt erst ab der Wahl.</summary>
    private BatchOutcome EndAfterWait(AfterWaits.Wait wait, BatchOutcome outcome)
    {
        _vm!.PowerWaits--;
        _afterWaits.End(wait);
        _vm.HeldAfterChanged();
        return wait.Picked is { } chosen ? outcome with { AfterThisRun = chosen, Started = wait.PickedAt } : outcome;
    }

    private void HoldForHeat(bool heatHold, DateTime started, bool automatic)
    {
        if (!heatHold)
        {
            if (!automatic)
                ShowNotice(new Notice(NoticeKind.Info, L.T("Danach-Aktion wartet", "Afterwards action is waiting"),
                    L.T("Die geplante Pflege kommt noch, danach folgt die gewählte Aktion. „Danach: Nichts“ (Laufwerke oder Infobereich) hebt sie auf.",
                        "Scheduled maintenance comes first; the chosen action follows afterwards. “Afterwards: Nothing” (Drives or tray menu) cancels it.")));
            return;
        }
        // Lauf von Hand (auch ein zweiter, solange schon gewartet wird): wer davor sitzt, sieht seine Berichte gleich und erfährt,
        // worauf die Danach-Aktion wartet
        if (!automatic && _vm != null)
        {
            _vm.ReleaseHeldReports(show: true);
            ShowNotice(new Notice(NoticeKind.Info, L.T("Danach-Aktion wartet", "Afterwards action is waiting"),
                L.T("Eine wegen Hitze verschobene Pflege wird noch nachgeholt (höchstens 6 Stunden), danach folgt die gewählte Aktion. „Danach: Nichts“ oben unter „Laufwerke“ hebt sie auf.",
                    "Maintenance postponed for heat is still being made up (at most 6 hours); the chosen action follows afterwards. “Afterwards: Nothing” at the top of “Drives” cancels it.")));
        }
        if (!_heldForHeat.IsCompleted) return;
        _heldForHeat = RunHeldAfterAsync(started == default ? DateTime.Now : started, heat: true);
        _ = QuitAfterHeldAsync();
    }

    private async Task QuitAfterHeldAsync()
    {
        await _heldForHeat;
        // die eingelöste Aktion wartet noch auf Ruhe oder ein Update: erst danach steht fest, ob der PC ausgeht
        while (!_exiting && (_vm is { PowerWaits: > 0 } || _shutdownUpdate is { IsCompleted: false })) await Task.Delay(1000);
        // wartet ResumeThenQuitAsync schon, beendet das
        if (_resumeStart.IsCompleted && !_exiting && _startedAuto && !_autoPending && MayQuit(null)) QuitTransient();
    }

    private void FinishAfterRun(BatchOutcome outcome)
    {
        if (_vm == null || _exiting) return;
        bool automatic = outcome.Automatic;
        // gestoppt oder für diesen Durchgang ausdrücklich gewählt: das gilt auch für einen früheren, dessen Aktion noch auf Ruhe, Bericht oder
        // Update wartet (sonst führe der PC trotz „Nichts“ herunter)
        if (outcome.Stopped || outcome.AfterThisRun != null)
        {
            _afterWaits.Pick(AfterRunAction.Nothing, DateTime.Now);
            _vm.HeldAfterChanged();
        }
        // eine wegen Hitze verschobene Pflege wartet noch: die Danach-Aktion erst nach ihr, auch nach einem Lauf von Hand (sonst fiele sie still aus)
        bool heatHold = !_autoPending && _vm.HeatWaiting;
        bool hold = _autoPending || heatHold;
        // „nach der wartenden Pflege schließen“ löst AutoAfterAnalysisAsync ein; wer stoppt, will weiterarbeiten
        if (outcome.Stopped)
        {
            // die zurückgehaltenen Berichte eines Laufs davor gehören dazu (hier zählte sonst nur, dass die Pflege automatisch war)
            if (CloseAfterAuto || PowerAfterAuto != null) _vm.ReleaseHeldReports(show: true);
            CloseAfterAuto = false;
            PowerAfterAuto = null;
        }
        // für diesen Durchgang ausdrücklich gewählt: ersetzt, was von einem früheren noch aussteht
        if (outcome.AfterThisRun is AfterRunAction.Nothing or AfterRunAction.CloseApp)
        {
            if (outcome.AfterThisRun == AfterRunAction.Nothing && (CloseAfterAuto || PowerAfterAuto != null)) _vm.ReleaseHeldReports(show: true);
            CloseAfterAuto = false;
            PowerAfterAuto = null;
        }
        // Stopp, nur einzelne Dateien und Fortsetzen hat FinishBatch schon in Completed = 0 gefasst
        // ein wartendes Herunterfahren geht dem gespeicherten „Programm beenden“ vor, sonst endete Gimbo, bevor es dazu kommt
        var action = AfterRunLogic.KeepHeld(Planned(outcome), outcome.AfterThisRun, PowerAfterAuto ?? _afterWaits.Power);
        bool power = action is AfterRunAction.Sleep or AfterRunAction.Hibernate or AfterRunAction.Shutdown;
        if (power && outcome.Started == default) outcome = outcome with { Started = DateTime.Now };
        if (power && QuietCheck(outcome.Started) == AfterRunLogic.PowerCheck.Wait && UserPresence.FullscreenApp() == null)
        {
            _ = WaitForQuietAsync(outcome);
            return;
        }
        if (power && PcInUse(outcome.Started) is { } why)
        {
            ShowNotice(new Notice(NoticeKind.Warning, action switch
            {
                AfterRunAction.Sleep => L.T("Energiesparen ausgelassen", "Sleep skipped"),
                AfterRunAction.Hibernate => L.T("Ruhezustand ausgelassen", "Hibernate skipped"),
                _ => L.T("Herunterfahren ausgelassen", "Shutdown skipped"),
            }, why));
            action = AfterRunAction.Nothing;
        }
        // für Ruhezustand oder Herunterfahren zurückgehaltene Berichte: zeigen, wenn es doch nicht dazu kommt (auch wenn
        // Windows es ablehnt), sonst vergessen
        power = action is AfterRunAction.Sleep or AfterRunAction.Hibernate or AfterRunAction.Shutdown;
        // nach einem automatischen Durchgang (nachts) nie: dann sitzt niemand davor
        // ein nachgeholtes Herunterfahren entscheidet noch über die Berichte des Laufs von Hand
        if (!power) { if (PowerAfterAuto == null && _afterWaits.Power == null) _vm.ReleaseHeldReports(show: !automatic); }
        else
        {
            PowerAfterAuto = null; // eine eigene Energie-Aktion ersetzt das nachgeholte Herunterfahren (sonst ginge der PC nach dem Aufwachen aus)
            if (outcome.AfterThisRun != null) CloseAfterAuto = false; // ausdrücklich gewählt: ersetzt auch ein wartendes „Programm beenden“
        }
        switch (action)
        {
            case AfterRunAction.CloseApp:
                // eine wartende Zeitplan-Pflege erst noch erledigen und danach schließen (sonst fiele sie still aus)
                if (hold) { CloseAfterAuto = true; HoldForHeat(heatHold, outcome.Started, automatic); }
                else CloseAfterRun();
                return;
            case AfterRunAction.Sleep:
                // wie beim Herunterfahren: eine wartende Zeitplan-Pflege erst erledigen
                if (hold) { PowerAfterAuto = action; HoldForHeat(heatHold, outcome.Started, automatic); return; }
                if (!Power.Sleep()) { _vm.ReleaseHeldReports(show: true); WarnPower(L.T("Energiesparen nicht möglich", "Sleep not possible"), hibernate: false); }
                break;
            case AfterRunAction.Hibernate:
                if (hold) { PowerAfterAuto = action; HoldForHeat(heatHold, outcome.Started, automatic); return; }
                if (!Power.Hibernate()) { _vm.ReleaseHeldReports(show: true); WarnPower(L.T("Ruhezustand nicht möglich", "Hibernate not possible"), hibernate: true); }
                break;
            case AfterRunAction.Shutdown:
                // wie beim Schließen: eine wartende Zeitplan-Pflege erst erledigen, sonst fiele sie bis zum nächsten Termin aus
                if (hold) { PowerAfterAuto = action; HoldForHeat(heatHold, outcome.Started, automatic); return; }
                // ohne Erzwingen kann ein Programm mit ungespeicherten Daten es aufhalten; Gimbo ist dann schon beendet (Windows
                // fragt jedes Programm zuerst): OnSessionEnding merkt es sich samt den zurückgehaltenen Berichten für den nächsten Start.
                // Start der Aufgabenplanung: ein Update vorher laden und tauschen (danach käme es nie an; neu gestartet wird nicht)
                if (_taskStart && _shutdownUpdate == null && _settings.AutoUpdate && _settings.UpdateCheck && !_vm.Demo)
                {
                    _shutdownUpdate = UpdateThenShutdownAsync(outcome);
                    return;
                }
                // Vorher setzen: während Power.Shutdown auf shutdown.exe wartet, kann die Frage schon kommen
                _shutdownAt = DateTime.UtcNow;
                if (!Power.Shutdown())
                {
                    _shutdownAt = null;
                    _vm.ReleaseHeldReports(show: true);
                    WarnPower(L.T("Herunterfahren nicht möglich", "Shutdown not possible"), hibernate: false);
                }
                else power = false;
                break;
        }
        if (power) _vm.ReleaseHeldReports(show: false);
        // Vom Zeitplan gestartet und nie geöffnet: nach getaner Arbeit leise beenden (außer Symbol im Infobereich soll bleiben)
        if (automatic && !_autoPending && _startedAuto && MayQuit(null))
        {
            // Gimbo endet meist, bevor Windows fragt: schon hier merken, falls ein anderes Programm das Herunterfahren aufhält
            if (_shutdownAt != null)
            {
                _settings.ShutdownAt = _shutdownAt;
                _settings.ShutdownReports = _vm.HeldReportCount;
            }
            QuitTransient();
        }
    }

    /// <summary>Das zuletzt von Gimbo gestartete Herunterfahren kam nicht zustande (seither kein Neustart): sagen und die zurückgehaltenen Berichte zeigen.</summary>
    private void CheckAbortedShutdown()
    {
        if (_settings.ShutdownAt is not { } at || _vm == null) return;
        int reports = _settings.ShutdownReports;
        _settings.ShutdownAt = null;
        _settings.ShutdownReports = 0;
        _settings.Save();
        // UTC: sonst hielte die Nacht der Zeitumstellung ein gelungenes Herunterfahren für abgebrochen
        if (!AfterRunLogic.ShutdownAborted(at.ToUniversalTime(), DateTime.UtcNow, TimeSpan.FromMilliseconds(Environment.TickCount64))) return;
        ShowNotice(new Notice(NoticeKind.Warning, L.T("Herunterfahren abgebrochen", "Shutdown cancelled"),
            L.T("Ein Programm mit ungespeicherten Daten hat es aufgehalten, oder es wurde abgebrochen.", "A program with unsaved data held it up, or it was cancelled.")));
        if (reports > 0) _vm.ShowReportsPage();
    }

    private static AfterRunLogic.PowerCheck QuietCheck(DateTime started) => AfterRunLogic.Power(DateTime.Now - started, UserPresence.QuietTime());

    /// <summary>Grund, den PC nicht auszuschalten, oder null (Regel in <see cref="AfterRunLogic.Power"/>).</summary>
    private static string? PcInUse(DateTime started)
    {
        if (UserPresence.FullscreenApp() != null)
            return L.T("Ein Programm läuft im Vollbild.", "A program is running full screen.");
        if (OtherSessions.InUse())
            return L.T("Ein anderes Windows-Konto ist geöffnet und nicht gesperrt.", "Another Windows account is open and not locked.");
        if (QuietCheck(started) != AfterRunLogic.PowerCheck.Go)
            return L.T("Der PC wurde während des Laufs benutzt oder ist gerade erst aufgewacht.", "The PC was in use during the run or has only just woken up.");
        return null;
    }

    /// <summary>Kurzer Lauf ohne Eingabe seither: bis 2 Minuten Ruhe warten, dann wie sonst entscheiden; startet inzwischen ein Lauf, gilt dessen Ende.</summary>
    private async Task WaitForQuietAsync(BatchOutcome outcome)
    {
        if (_vm == null) return;
        // die Leerlauf-Pflege nicht dazwischen: sie selbst schaltet nie aus, die gewählte Aktion fiele weg
        var wait = BeginAfterWait(outcome);
        try
        {
            while (!_exiting && !_vm.AnyRunning && wait.IsPower
                   && QuietCheck(wait.Picked != null ? wait.PickedAt : outcome.Started) == AfterRunLogic.PowerCheck.Wait)
                await Task.Delay(TimeSpan.FromSeconds(5));
        }
        finally { outcome = EndAfterWait(wait, outcome); }
        if (_exiting) return;
        if (_vm.AnyRunning)
        {
            _vm.ReleaseHeldReports(show: !outcome.Automatic);
            return;
        }
        OnBatchFinished(outcome);
    }

    /// <summary>Windows hat Energiesparen, Ruhezustand oder Herunterfahren abgelehnt: sagen, warum der PC noch an ist (powercfg-Hinweis nur beim Ruhezustand).</summary>
    private void WarnPower(string title, bool hibernate) =>
        ShowNotice(new Notice(NoticeKind.Warning, title, hibernate
            ? L.T("Windows hat den Wunsch abgelehnt, z. B. weil der Ruhezustand abgeschaltet ist (powercfg /h on).",
                  "Windows refused the request, e.g. because hibernation is disabled (powercfg /h on).")
            : L.T("Windows hat den Wunsch abgelehnt.", "Windows refused the request.")));

    private async Task UpdateLoopAsync()
    {
        await Task.Delay(TimeSpan.FromSeconds(20));
        // fehlen die DLLs der Installation, die Reparatur gleich anbieten statt erst nach 20 h
        bool repairDue = InstallInfo.IsInstalled(ExePath) && !AppUpdate.HasNativeFiles(ExePath);
        while (!_exiting)
        {
            if (_settings.UpdateCheck && (repairDue || AppUpdate.SearchDue(_settings.LastUpdateCheck, DateTime.Now)))
            {
                repairDue = false;
                await CheckUpdateAsync(false);
            }
            // schon gefunden, aber beim Suchen passte es nicht (Fenster benutzt, Lauf aktiv): nicht erst nach 20 h wieder versuchen
            else if (_release != null && _vm?.UpdateAvailable == true && !ReferenceEquals(_release, _autoFailed) && !_installingUpdate && MayAutoInstall())
                await InstallUpdateAsync(auto: true);
            await Task.Delay(TimeSpan.FromHours(1));
        }
    }

    /// <summary>Dieser Prozess hat schon erfolgreich gesucht.</summary>
    private bool _updateSearched;

    /// <summary>Während ein Update installiert wird, ändert eine Suche nichts (sonst erschiene der Knopf wieder oder _release fiele weg).</summary>
    private Task CheckUpdateAsync(bool manual) => _installingUpdate ? Task.CompletedTask : CheckUpdateCoreAsync(manual);

    private async Task CheckUpdateCoreAsync(bool manual)
    {
        if (_vm == null) return;
        if (manual) _vm.UpdateStatus = L.T("Suche nach Updates …", "Checking for updates …");
        try
        {
            using var http = AppUpdate.CreateClient();
            // Vorabversionen (Alpha/Beta) nur anbieten, solange selbst eine Vorabversion läuft
            int stage = AppUpdate.ParseStage(MainViewModel.AppVersion);
            // installierte Fassung (auch eine ältere ohne DLLs): Update-Paket mit den DLLs, damit nichts nach %TEMP% entpackt wird
            var found = await AppUpdate.CheckGitHubAsync(http, includePrerelease: stage < AppUpdate.Final,
                package: AppUpdate.HasNativeFiles(ExePath) || InstallInfo.IsInstalled(ExePath));
            // inzwischen läuft eine Installation (Suche begann kurz vor dem Klick): nichts überschreiben, keine zweite Meldung
            if (_installingUpdate && _release != null) return;
            _updateSearched = true;
            _settings.LastUpdateCheck = DateTime.Now;
            _settings.Save();
            var current = AppUpdate.Norm(typeof(App).Assembly.GetName().Version ?? new Version(0, 0, 0));
            // installiert, aber ohne DLLs daneben (Update mit einem Updater bis 3.0.4): auch dieselbe Version als Paket nachinstallieren
            bool repair = InstallInfo.IsInstalled(ExePath) && !AppUpdate.HasNativeFiles(ExePath);
            _release = AppUpdate.NewerThan(current, repair ? -1 : stage, found);
            if (_release == null)
            {
                _vm.UpdateAvailable = false;
                _vm.UpdateStatus = L.T("Du hast die neueste Version.", "You have the latest version.");
                return;
            }
            _vm.SetUpdateNotes(_release);
            _vm.UpdateAvailable = true;
            _vm.UpdateStatus = OfferText(_release);
            bool canWrite = AppUpdate.CanWrite(ExePath);
            if (!manual && MayAutoInstall())
            {
                await InstallUpdateAsync(auto: true);
                return;
            }
            bool same = IsRepair(_release);
            ShowNotice(new Notice(NoticeKind.Update,
                same ? L.T("Programmteile nachinstallieren", "Install missing program parts") : L.T("Neue Version verfügbar", "New version available"),
                same ? L.T($"Gimbo Defragger {_release.VersionText} holt seine Programmteile nach „Programme“, statt sie in den Temp-Ordner zu entpacken.",
                           $"Gimbo Defragger {_release.VersionText} installs its program parts in “Program Files” instead of unpacking them to the temp folder.")
                     : L.T($"Gimbo Defragger {_release.VersionText} ist da.", $"Gimbo Defragger {_release.VersionText} is available."))
            {
                CanInstallUpdate = canWrite,
                ReplaceKey = Notice.ReplaceUpdate,
            });
        }
        catch (Exception ex)
        {
            if (manual) _vm.UpdateStatus = L.T("Update-Suche fehlgeschlagen: ", "Update check failed: ") + AppUpdate.Describe(ex);
        }
    }

    /// <summary>Automatisch installieren dürfen: niemand arbeitet, nichts läuft oder wartet.</summary>
    private bool MayAutoInstall() =>
        _vm != null && _settings.AutoUpdate && AppUpdate.CanWrite(ExePath) && (_swapOnly && !_vm.AnyRunning || MayRestartForUpdate(_vm));

    /// <summary>Ein Neustart verlöre nichts: kein Lauf, keine wartende Pflege oder Nachholung, niemand am Fenster.</summary>
    private bool MayRestartForUpdate(MainViewModel vm) => !vm.AnyRunning && !vm.AutomaticRun
        && !_autoPending && !vm.Drives.Any(d => d.IsWorking) && !UserAtWindow && !AutoUpdateWouldInterrupt(vm)
        && !vm.HeatWaiting && _heldForHeat.IsCompleted; // die Nachholung lebt nur im Speicher, ein Neustart verlöre sie

    /// <summary>Automatisch versucht und fehlgeschlagen: die Schleife versucht es erst nach der nächsten Suche wieder (sonst stündlich ein Fehler).</summary>
    private AppRelease? _autoFailed;

    /// <summary>Ein Update wird gerade installiert (Toast, Einstellungen und Auto-Update dürfen es nicht doppelt starten).</summary>
    private bool _installingUpdate;

    private Task InstallUpdateAsync() => InstallUpdateAsync(auto: false);

    /// <summary>Automatisches Update nicht, während jemand im offenen Fenster arbeitet: der Neustart schlösse Dialoge samt Eingaben.</summary>
    private bool UserAtWindow => _win?.IsVisible == true && UserPresence.IdleTime() < TimeSpan.FromMinutes(10);

    /// <summary>auto: Auto-Update ohne Nutzer, fragt nicht nach (startet inzwischen ein Lauf, wird das Update nur wieder angeboten).</summary>
    private async Task InstallUpdateAsync(bool auto)
    {
        if (_vm == null || _installingUpdate || _exiting) return;
        _installingUpdate = true;
        try
        {
            await InstallUpdateCoreAsync(_vm, auto);
        }
        finally
        {
            _installingUpdate = false;
        }
    }

    private async Task InstallUpdateCoreAsync(MainViewModel vm, bool auto)
    {
        if (_release == null) await CheckUpdateCoreAsync(true);
        // fest halten: eine parallele Suche darf _release nicht mitten im Download ändern
        var release = _release;
        if (release == null) return;
        if (!ConfirmStopForUpdate(release)) return;
        var exe = ExePath;
        try
        {
            vm.UpdateAvailable = false; // Knopf in den Einstellungen ausblenden, solange geladen wird
            vm.UpdateStatus = L.T($"Lade Version {release.VersionText} …", $"Downloading version {release.VersionText} …");
            using var http = AppUpdate.CreateClient();
            var progress = new Progress<double>(p => vm.UpdateStatus = L.T($"Lade Version {release.VersionText} … {p:P0}", $"Downloading version {release.VersionText} … {p:P0}"));
            var newExe = await AppUpdate.PrepareAsync(http, release, exe, progress);
            // Während des Downloads kann ein Lauf gestartet sein: vor dem Tausch noch einmal fragen. Auto-Update fragt nie, sondern bietet nur wieder an, sonst ginge der Lauf mit dem Neustart verloren.
            if (_exiting || (auto && !MayAutoInstall() && !_stopConfirmed) || !ConfirmStopForUpdate(release))
            {
                try { AppUpdate.Discard(exe); } catch { }
                OfferUpdateAgain(vm, release);
                return;
            }
            AppUpdate.Swap(exe, newExe);
            if (_swapOnly)
            {
                vm.UpdateStatus = L.T($"Version {release.VersionText} gilt ab dem nächsten Start", $"Version {release.VersionText} applies from the next start");
                return;
            }
            // laufende Optimierungen gehen nach dem Update weiter: die Danach-Aktion dorthin mitnehmen (fortgesetzte Läufe hätten sonst keine)
            // nur ein echter Durchgang: während der Analyse davor zeigt die Leiste nur die Einstellung
            if (!vm.Demo && vm.BatchTotal > 0 && (AfterRunAction)vm.AfterThisRunIndex is var keep and not AfterRunAction.Nothing)
            {
                _settings.ResumeAfter = keep;
                _settings.Save();
            }
            if (!await RestartAsync(_quietRestart ? ["--resume", "--tray"] : [_win?.IsVisible == true ? "" : "--tray"], unattended: auto))
            {
                if (_settings.ResumeAfter != null)
                {
                    _settings.ResumeAfter = null;
                    _settings.Save();
                }
                // Kein Neustart (abgelehnt oder gescheitert): die laufende Version zurücklegen, sonst hinge jedes weitere Update an der .old.
                // Automatisch: erst nach der nächsten Suche wieder versuchen, sonst jede Stunde Download, Tausch und Dialog
                if (auto) _autoFailed = release;
                AppUpdate.Unswap(exe);
                OfferUpdateAgain(vm, release);
            }
        }
        catch (Exception ex)
        {
            if (auto) _autoFailed = release;
            _stopConfirmed = false;
            vm.UpdateAvailable = true; // erneuter Versuch bleibt möglich
            vm.UpdateStatus = L.T("Update fehlgeschlagen: ", "Update failed: ") + AppUpdate.Describe(ex);
            ShowNotice(new Notice(NoticeKind.Error, L.T("Update fehlgeschlagen", "Update failed"), AppUpdate.Describe(ex)));
        }
    }

    /// <summary>Laufende Läufe sicher anhalten, aktualisieren und nach dem Neustart fortsetzen; false: nicht aktualisieren (Fortsetzen aus oder Nutzer will nicht).</summary>
    private bool ConfirmStopForUpdate(AppRelease release)
    {
        if (_vm == null || !_vm.AnyRunning || _stopConfirmed) return true;
        if (!_settings.ResumeAfterRestart)
        {
            Dialog.Info(L.T("Bitte erst warten, bis die laufenden Optimierungen fertig sind.\n\nOder in den Einstellungen „Nach einem Neustart weitermachen“ einschalten, dann geht es nach dem Update von selbst weiter.",
                            "Please wait until the running optimizations are finished.\n\nOr turn on “Continue after a restart” in the settings, then they carry on by themselves after the update."));
            return false;
        }
        if (!Dialog.Ask(L.T($"Jetzt auf Version {release.VersionText} aktualisieren?\n\nDie laufenden Optimierungen werden sicher angehalten und gehen nach dem Update von selbst weiter. Schon Erledigtes bleibt erledigt.",
                            $"Update to version {release.VersionText} now?\n\nThe running optimizations are stopped safely and carry on by themselves after the update. What is done stays done."),
                        L.T("Jetzt aktualisieren", "Update now"), L.T("Später", "Later")))
            return false;
        _stopConfirmed = true;
        return true;
    }

    /// <summary>Update nicht eingespielt: wieder anbieten wie nach der Suche.</summary>
    private void OfferUpdateAgain(MainViewModel vm, AppRelease release)
    {
        _stopConfirmed = false;
        vm.UpdateAvailable = true;
        vm.UpdateStatus = OfferText(release);
    }

    /// <summary>Dieselbe Version noch einmal: eine ältere Installation ohne DLLs neben der EXE bekommt sie nachinstalliert.</summary>
    private static bool IsRepair(AppRelease release) =>
        AppUpdate.Norm(release.Version) == AppUpdate.Norm(typeof(App).Assembly.GetName().Version ?? new Version(0, 0, 0)) && release.Stage == AppUpdate.Final
        && AppUpdate.ParseStage(MainViewModel.AppVersion) == AppUpdate.Final; // von einer Beta aus ist es das fertige Update

    private static string OfferText(AppRelease release) => IsRepair(release)
        ? L.T($"Programmteile von {release.VersionText} nachinstallieren.", $"Install missing program parts of {release.VersionText}.")
        : L.T($"Neue Version {release.VersionText} verfügbar.", $"New version {release.VersionText} available.");

    private void StartScreenshots()
    {
        var win = _win!;
        win.WindowStartupLocation = WindowStartupLocation.Manual;
        win.Left = -32000;
        win.Top = -32000;
        win.Width = 1440;
        win.Height = 900;
        win.WindowState = WindowState.Normal;
        win.ShowActivated = false;
        win.ShowInTaskbar = false;
        win.Show();
        _ = ShootAsync(win, _vm!, ScreenshotFolder!);
    }

    private async Task ShootAsync(MainWindow win, MainViewModel vm, string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            async Task Settle(int ms = 600)
            {
                await Task.Delay(ms);
                for (int i = 0; i < 300 && vm.Drives.Any(d => d.State == DriveState.Analyzing); i++) await Task.Delay(100);
                await Task.Delay(500);
            }

            if (_checkShots)
            {
                vm.Selected = vm.Drives.First(d => d.Letter == "D:");
                await Settle(1500);
                await CheckShotsAsync(win, vm, folder);
                return;
            }

            if (_mapStyles)
            {
                vm.Selected = vm.Drives.First(d => d.Letter == "D:");
                await Settle(1500);
                foreach (var theme in new[] { ThemeChoice.Dark, ThemeChoice.Light })
                {
                    _settings.Theme = theme;
                    ApplyTheme();
                    foreach (var st in Enum.GetValues<MapStyle>())
                    {
                        vm.MapStyleValue = st;
                        await Task.Delay(700);
                        Save(win, Path.Combine(folder, $"stil-{(theme == ThemeChoice.Dark ? "dunkel" : "hell")}-{(int)st}-{st}.png"));
                    }
                }
                return;
            }

            if (_noAnalysis)
            {
                // Zustand direkt nach dem Start: nichts eingelesen, letzter bekannter Stand aus früheren Läufen
                vm.Settings.Known["D:"] = new KnownDrive(0.241, DateTime.Now.AddDays(-3), vm.Drives.First(d => d.Letter == "D:").Info.TotalBytes);
                vm.Settings.Known["E:"] = new KnownDrive(0.136, DateTime.Now.AddDays(-9), vm.Drives.First(d => d.Letter == "E:").Info.TotalBytes);
                vm.ApplyKnown();
                vm.Selected = vm.Drives.First(d => d.Letter == "D:");
                await Task.Delay(1500);
                Save(win, Path.Combine(folder, "ohne-analyse.png"));
                vm.Selected = vm.Drives.First(d => d.Letter == "F:");
                await Task.Delay(1200);
                Save(win, Path.Combine(folder, "ohne-analyse-2.png"));
                return;
            }

            if (!vm.Demo)
            {
                // Echte Laufwerke: nur analysieren und abfotografieren, nichts verschieben
                await Settle(2000);
                for (int i = 0; i < 1200 && vm.Drives.Any(d => d.Supported && !d.Blocked && d.Model == null && d.State != DriveState.Failed); i++) await Task.Delay(500);
                foreach (var d in vm.Drives.ToList())
                {
                    vm.Selected = d;
                    await Settle(1500);
                    Save(win, Path.Combine(folder, $"echt-{d.Letter.TrimEnd(':')}.png"));
                }
                _settings.Theme = ThemeChoice.Light;
                ApplyTheme();
                await Task.Delay(900);
                Save(win, Path.Combine(folder, "echt-hell.png"));
                return;
            }

            vm.Selected = vm.Drives.First(d => d.Letter == "D:");
            await Settle(1500);
            Save(win, Path.Combine(folder, "start.png"));

            // D: und F: liegen auf verschiedenen Platten
            foreach (var d in vm.Drives) d.IsChecked = d.Letter is "D:" or "F:" or "C:";
            _ = vm.MaintainCheckedCommand.ExecuteAsync(null);
            await Task.Delay(3500);
            Save(win, Path.Combine(folder, "optimieren.png"));
            SaveElement(TrayCard.Build(AppTrayHost.Snapshot(vm), DateTime.Now), Path.Combine(folder, "tray-karte.png"));
            vm.StopAll();
            for (int i = 0; i < 100 && vm.AnyRunning; i++) await Task.Delay(100);
            foreach (var d in vm.Drives) d.IsChecked = false;

            vm.Selected = vm.Drives.First(d => d.IsSsd);
            await Settle();
            Save(win, Path.Combine(folder, "ssd.png"));

            vm.Selected = vm.Drives.First(d => d.Letter == "E:");
            await Settle();
            await vm.OptimizeCommand.ExecuteAsync(null);
            await Task.Delay(800);
            Save(win, Path.Combine(folder, "ergebnis.png"));
            SaveElement(NoticeCard.Build(new Notice(NoticeKind.Done, L.T("Pflege fertig", "Maintenance done"),
                L.T($"E: Archiv: 1 816 Dateien verschoben in {Fmt.Duration(TimeSpan.FromSeconds(86))}", $"E: Archive: 1,816 files moved in {Fmt.Duration(TimeSpan.FromSeconds(86))}"))
                { Counts = new RunCounts(2, 1, 0, 0, "E: 14 % → 0 %") }, _ => { }, () => { }), Path.Combine(folder, "hinweis-fertig.png"));

            vm.Selected = vm.Drives.First(d => d.Letter == "D:");
            vm.DriveListMode = 2;
            await Task.Delay(700);
            Save(win, Path.Combine(folder, "liste-ausfuehrlich.png"));
            vm.DriveListMode = 0;
            await Task.Delay(700);
            Save(win, Path.Combine(folder, "liste-kompakt.png"));
            vm.DriveListMode = 1;

            foreach (var (letter, name) in new[] { ("E:", "smart-hdd.png"), ("C:", "smart-ssd.png") })
            {
                var sw = new Views.SmartWindow(vm.Drives.First(d => d.Letter == letter))
                {
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = -32000,
                    Top = -32000,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                };
                sw.Show();
                await Task.Delay(700);
                Save(sw, Path.Combine(folder, name));
                sw.Close();
            }

            vm.Selected = vm.Drives.First(d => d.Letter == "D:");
            await Settle();
            win.DrivesPage.ScrollSide(end: true);
            await Task.Delay(500);
            Save(win, Path.Combine(folder, "verlauf-diagramm.png"));
            win.DrivesPage.ScrollSide(end: false);

            _settings.DriveRules["D:"] = new DriveRule { Consolidate = false, Exclusions = [@"D:\VMs", "*.iso"] };
            var rw = new Views.DriveRulesWindow(_settings, vm.Drives.First(d => d.Letter == "D:"))
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -32000,
                Top = -32000,
                ShowActivated = false,
                ShowInTaskbar = false,
            };
            rw.Show();
            await Task.Delay(700);
            Save(rw, Path.Combine(folder, "regeln.png"));
            rw.Close();

            win.ShowPage("schedule");
            vm.ScheduleEnabled = true;
            await Task.Delay(500);
            Save(win, Path.Combine(folder, "zeitplan.png"));
            win.ShowPage("history");
            await Task.Delay(500);
            Save(win, Path.Combine(folder, "verlauf.png"));

            // drei Berichtsarten im Screenshot-Ordner erzeugen
            string reports = Path.Combine(folder, "berichte-demo");
            if (Directory.Exists(reports)) Directory.Delete(reports, true);
            ReportWriter.FolderOverride = reports;
            vm.ReportAutoSave = true;
            vm.ReportRunsCommand.Execute(null);
            vm.ReportDrive = vm.Drives.First(d => d.Letter == "E:");
            vm.ReportForDriveCommand.Execute(null);
            vm.ReportOverallCommand.Execute(null);
            win.ShowPage("reports");
            await Task.Delay(700);
            Save(win, Path.Combine(folder, "berichte.png"));
            // Bericht im eigenen Fenster; höchstens 40 s: zeichnet WebView2 nicht, fehlt nur dieses Bild
            if (vm.Reports.FirstOrDefault(r => r.File.Kind == ReportKind.Drive) is { } sample)
            {
                try
                {
                    var rep = Views.ReportWindow.ForScreenshot(sample.File.Path);
                    rep.WindowStartupLocation = WindowStartupLocation.Manual;
                    rep.Left = rep.Top = -32000;
                    rep.ShowActivated = false;
                    rep.ShowInTaskbar = false;
                    rep.Show();
                    async Task Take()
                    {
                        await rep.SearchForScreenshotAsync("SMART");
                        await rep.SaveScreenshotAsync(Path.Combine(folder, "bericht-fenster.png"));
                        // Prüfbild: halber 1920er-Bildschirm bei 125 %
                        rep.Width = 768;
                        await rep.SaveScreenshotAsync(Path.Combine(folder, "bericht-fenster-schmal.png"));
                    }
                    await Task.WhenAny(Take(), Task.Delay(40000));
                    rep.Close();
                }
                catch (Exception ex) { Debug.WriteLine(ex); }
            }
            win.Width = win.MinWidth;
            win.Height = win.MinHeight;
            await Task.Delay(700);
            Save(win, Path.Combine(folder, "berichte-schmal.png"));
            win.Width = 1440;
            win.Height = 900;
            await Task.Delay(400);

            win.ShowPage("settings");
            win.SettingsPage.ShowTab(0);
            await Task.Delay(500);
            Save(win, Path.Combine(folder, "einstellungen.png"));
            // die übrigen Reiter (Kontrollbilder, nicht in der README außer einstellungen-erweitert.png)
            string[] tabShots = ["einstellungen-unten.png", "einstellungen-sicherheit.png", "einstellungen-erweitert.png", "einstellungen-ueber.png"];
            for (int i = 0; i < tabShots.Length; i++)
            {
                win.SettingsPage.ShowTab(i + 1);
                await Task.Delay(450);
                Save(win, Path.Combine(folder, tabShots[i]));
            }
            // Changelog in der App (README): aktuelle Version und frühere Versionen aufgeklappt
            win.SettingsPage.CurrentChangelogCard.IsExpanded = win.SettingsPage.EarlierChangelogCard.IsExpanded = true;
            await Task.Delay(400);
            win.SettingsPage.CurrentChangelogCard.BringIntoView();
            await Task.Delay(500);
            Save(win, Path.Combine(folder, "ueber-changelog.png"));
            // Kontrollbild (nicht für die README): verfügbares Update mit Neuerungen (Version nur zum Zeigen)
            var points = string.Join("\n", (vm.CurrentChangelog?.Points ?? []).Select(p => "* " + p));
            vm.SetUpdateNotes(new AppRelease(new Version(9, 9, 9), Notes: $"### Deutsch\n{points}\n### English\n{points}"));
            vm.UpdateAvailable = true;
            win.SettingsPage.ShowTab(0);
            win.SettingsPage.ShowTab(4);
            await Task.Delay(600);
            Save(win, Path.Combine(folder, "ueber-update.png"));
            vm.UpdateAvailable = false;
            win.SettingsPage.CurrentChangelogCard.IsExpanded = win.SettingsPage.EarlierChangelogCard.IsExpanded = false;
            win.Width = win.MinWidth;
            win.Height = win.MinHeight;
            win.SettingsPage.ShowTab(1);
            await Task.Delay(700);
            Save(win, Path.Combine(folder, "einstellungen-schmal.png"));
            win.SettingsPage.ScrollToEnd();
            await Task.Delay(400);
            Save(win, Path.Combine(folder, "einstellungen-schmal-unten.png"));
            // Breitbild: Seiten stehen ab ihrer Höchstbreite mittig (nur zur Kontrolle, nicht für die README)
            win.SettingsPage.ShowTab(0);
            win.Width = 2400;
            win.Height = 1000;
            await Task.Delay(700);
            Save(win, Path.Combine(folder, "breit-einstellungen.png"));
            foreach (var (page, shot) in new[] { ("schedule", "breit-zeitplan.png"), ("history", "breit-verlauf.png"), ("drives", "breit-laufwerke.png") })
            {
                win.ShowPage(page);
                await Task.Delay(600);
                Save(win, Path.Combine(folder, shot));
            }
            win.ShowPage("settings");
            win.Width = 1440;
            win.Height = 900;
            await Task.Delay(500);

            win.ShowPage("drives");
            vm.Selected = vm.Drives.First(d => d.Letter == "D:");
            _settings.Theme = ThemeChoice.Light;
            ApplyTheme();
            await Task.Delay(900);
            Save(win, Path.Combine(folder, "start-hell.png"));
            _settings.Theme = ThemeChoice.Warm;
            ApplyTheme();
            await Task.Delay(600);
            Save(win, Path.Combine(folder, "start-warm.png"));
            _settings.Theme = ThemeChoice.Light;
            ApplyTheme();
            // helle Kontrollbilder (nicht für die README): Einstellungen und Regeln-Dialog
            win.ShowPage("settings");
            win.SettingsPage.ShowTab(0);
            await Task.Delay(600);
            Save(win, Path.Combine(folder, "einstellungen-hell.png"));
            vm.UpdateAvailable = true; // Kontrollbild: Neuerungen und Changelog im hellen Design
            win.SettingsPage.CurrentChangelogCard.IsExpanded = win.SettingsPage.EarlierChangelogCard.IsExpanded = true;
            win.SettingsPage.ShowTab(4);
            await Task.Delay(600);
            Save(win, Path.Combine(folder, "ueber-hell.png"));
            vm.UpdateAvailable = false;
            win.SettingsPage.CurrentChangelogCard.IsExpanded = win.SettingsPage.EarlierChangelogCard.IsExpanded = false;
            win.SettingsPage.ShowTab(0);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(folder, "FEHLER.txt"), ex.ToString());
        }
        finally
        {
            try { File.Delete(AppSettings.OverridePath!); } catch { }
            try { File.Delete(RunHistory.OverridePath!); } catch { }
            Shutdown();
        }
    }

    /// <summary>Kontrollbilder (nicht für die README): jede Seite, jedes Nebenfenster, Karten und Meldungen in allen Designs, auch klein und mit schmaler Leiste.</summary>
    private async Task CheckShotsAsync(MainWindow win, MainViewModel vm, string folder)
    {
        async Task Aside(Window w, string name)
        {
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            w.Left = w.Top = -32000;
            w.ShowActivated = w.ShowInTaskbar = false;
            w.Show();
            await Task.Delay(500);
            Save(w, Path.Combine(folder, name));
            w.Close();
        }
        var drive = vm.Drives.First(d => d.Letter == "D:");
        // ein Bericht bleibt offen und wechselt mit; höchstens 40 s: zeichnet WebView2 nicht, fehlen nur diese Bilder
        ReportWriter.FolderOverride = Path.Combine(folder, "berichte-demo");
        vm.ReportAutoSave = true;
        vm.ReportDrive = drive;
        vm.ReportForDriveCommand.Execute(null);
        await Task.Delay(1500);
        var report = Directory.GetFiles(ReportWriter.FolderOverride, "*.html", SearchOption.AllDirectories)[0];
        Views.ReportWindow OpenReport()
        {
            var w = Views.ReportWindow.ForScreenshot(report);
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            w.Left = w.Top = -32000;
            w.ShowActivated = w.ShowInTaskbar = false;
            w.Show();
            return w;
        }
        var open = OpenReport();
        foreach (var (index, end) in new[] { (1, "hell"), (2, "warm"), (3, "dunkel") })
        {
            vm.ThemeIndex = index; // wie ein Klick in den Einstellungen
            foreach (var small in new[] { false, true })
            {
                win.Width = small ? win.MinWidth : 1440;
                win.Height = small ? win.MinHeight : 900;
                vm.SidebarLabels = !small;
                foreach (var page in new[] { "drives", "schedule", "history", "reports" })
                {
                    win.ShowPage(page);
                    await Task.Delay(page == "drives" ? 1200 : 450);
                    Save(win, Path.Combine(folder, $"pruef-{page}-{(small ? "klein-" : "")}{end}.png"));
                }
                win.ShowPage("settings");
                for (int i = 0; i < 5; i++)
                {
                    win.SettingsPage.ShowTab(i);
                    await Task.Delay(350);
                    Save(win, Path.Combine(folder, $"pruef-settings{i}-{(small ? "klein-" : "")}{end}.png"));
                }
            }
            await Task.WhenAny(open.SaveScreenshotAsync(Path.Combine(folder, $"pruef-bericht-{end}.png")), Task.Delay(40000));
            if (Design.Current == Look.Warm)
            {
                var fresh = OpenReport();
                await Task.WhenAny(fresh.SaveScreenshotAsync(Path.Combine(folder, "pruef-bericht-neu-warm.png")), Task.Delay(40000));
                fresh.Close();
            }
            await Aside(new Views.DriveRulesWindow(_settings, drive), $"pruef-regeln-{end}.png");
            await Aside(new Views.SmartWindow(vm.Drives.First(d => d.Letter == "E:")), $"pruef-smart-{end}.png");
            await Aside(new Views.LicensesWindow(), $"pruef-lizenzen-{end}.png");
            await Aside(new DialogWindow(L.T("Alle Laufwerke stoppen?\n\nBereits verschobene Dateien bleiben an ihrem neuen Platz.", "Stop all drives?\n\nFiles already moved stay in their new place."), DialogKind.Question, L.T("Alle stoppen", "Stop all"), L.T("Weiterlaufen lassen", "Keep running"), true, false), $"pruef-frage-{end}.png");
            await Aside(new DialogWindow(L.T("Verlauf löschen?\n\nDie Einträge lassen sich nicht wiederherstellen.", "Delete the history?\n\nThe entries cannot be restored."), DialogKind.Warning, L.T("Verlauf löschen", "Delete history"), L.T("Behalten", "Keep"), true, true), $"pruef-loeschen-{end}.png");
            SaveElement(TrayCard.Build(AppTrayHost.Snapshot(vm), DateTime.Now), Path.Combine(folder, $"pruef-tray-bereit-{end}.png"));
            foreach (var kind in Enum.GetValues<NoticeKind>())
                SaveElement(NoticeCard.Build(new Notice(kind, L.T("Pflege fertig", "Maintenance done"), L.T("D: Daten: 1 816 Dateien verschoben\nE: Archiv: nichts zu tun", "D: Data: 1,816 files moved\nE: Archive: nothing to do"))
                {
                    CanInstallUpdate = true,
                    Extra = kind == NoticeKind.Warning ? (L.T("SMART-Werte", "SMART values"), "") : null,
                    Counts = kind == NoticeKind.Done ? new RunCounts(2, 1, 1, 1, "D: 24 % → 0 %") : null,
                }, _ => { }, () => { }), Path.Combine(folder, $"pruef-hinweis-{kind}-{end}.png"));
        }
    }

    public static void Save(Window win, string file)
    {
        var root = (FrameworkElement)win.Content;
        root.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth * 2), (int)Math.Ceiling(root.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        // Grund des Fensters (das Fenster selbst wird nicht mitgerendert)
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var back = Design.Brush("Bg0");
            dc.DrawRectangle(back, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
        }
        rtb.Render(dv);
        rtb.Render(root);
        Write(rtb, file);
    }

    private static void SaveElement(FrameworkElement e, string file)
    {
        var host = new System.Windows.Controls.Border
        {
            Padding = new Thickness(24),
            Background = Design.Brush("Bg0"),
            Child = e,
        };
        host.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        host.Arrange(new Rect(host.DesiredSize));
        host.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(host.ActualWidth * 2), (int)Math.Ceiling(host.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        rtb.Render(host);
        Write(rtb, file);
    }

    private static void Write(BitmapSource bmp, string file)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(file);
        enc.Save(fs);
    }
}
