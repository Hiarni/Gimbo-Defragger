using System.Text.Json;
using System.Text.Json.Serialization;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Settings;

public enum AfterRunAction
{
    Nothing,
    CloseApp,
    Sleep,
    Hibernate,
    Shutdown,
}

public enum ThemeChoice
{
    System,
    Light,
    Dark,
    Warm,
}

/// <summary>Gezählt ab dem letzten automatischen Lauf.</summary>
public enum IdleFrequency
{
    Daily,
    Weekly,
    Monthly,
}

public enum ScheduleFrequency
{
    Daily,
    Weekly,
    Monthly,
}

/// <summary><see cref="TotalBytes"/> erkennt, ob unter dem Buchstaben noch dasselbe Laufwerk steckt.</summary>
/// <param name="Actionable">Wie <see cref="Model.VolumeStats.ActionableFragmentation"/>; null bei älteren Einträgen.</param>
public sealed record KnownDrive(double Fragmentation, DateTime Time, long TotalBytes, double? Actionable = null)
{
    public double ForLimit => Actionable ?? Fragmentation;
}

/// <summary>null heißt „wie in den allgemeinen Einstellungen“.</summary>
public sealed class DriveRule
{
    public bool? BootFilesFront { get; set; }
    public bool? LargeToEnd { get; set; }
    public bool? Consolidate { get; set; }
    /// <summary>Zusätzlich zu den allgemeinen Ausschlüssen.</summary>
    public List<string> Exclusions { get; set; } = new();

    [JsonIgnore]
    public bool IsEmpty => BootFilesFront == null && LargeToEnd == null && Consolidate == null && Exclusions.Count == 0;
}

/// <summary>Lauf, der beim Beenden des Programms noch nicht fertig war.</summary>
public sealed record PendingRun
{
    public string Drive { get; init; } = "";
    public Engine.JobKind Job { get; init; }
    public bool Automatic { get; init; }
    public DateTime Started { get; init; }
    /// <summary>Nur für <see cref="Engine.JobKind.Files"/>.</summary>
    public List<string>? Paths { get; init; }

    /// <summary>0 = unbekannt (ältere Einträge); erkennt ein anderes Laufwerk mit demselben Buchstaben.</summary>
    public long TotalBytes { get; init; }

    /// <summary>Leer = unbekannt (ältere Einträge).</summary>
    public string VolumeId { get; init; } = "";

    /// <summary>Größe und, wo bekannt, Kennung müssen passen (baugleiche Platten unter demselben Buchstaben); sonst zählt nur der Buchstabe.</summary>
    public bool SameDisk(Model.VolumeInfo info) =>
        (TotalBytes == 0 || TotalBytes == info.TotalBytes)
        && (VolumeId.Length == 0 || info.VolumeId.Length == 0 || VolumeId.Equals(info.VolumeId, StringComparison.OrdinalIgnoreCase));

    /// <summary>Älter als drei Tage oder Uhr zurückgestellt; in Weltzeit, sonst sähe ein Lauf vor der Winterzeit-Umstellung wie aus der Zukunft aus.</summary>
    public bool Expired(DateTime now)
    {
        DateTime s = Started.ToUniversalTime(), n = now.ToUniversalTime();
        return n - s >= TimeSpan.FromDays(3) || s > n.AddMinutes(5);
    }
}

public sealed class AppSettings
{
    public UiLanguage Language { get; set; } = UiLanguage.Auto;

    public ThemeChoice Theme { get; set; } = ThemeChoice.System;

    /// <summary>Über die Aufgabenplanung, damit keine UAC-Abfrage kommt.</summary>
    public bool StartWithWindows { get; set; }

    /// <summary>Beim Start mit Windows nur im Infobereich.</summary>
    public bool StartMinimized { get; set; } = true;

    public bool CloseToTray { get; set; } = true;

    public bool TrayIcon { get; set; } = true;

    public bool Notifications { get; set; } = true;

    public bool ScheduleEnabled { get; set; }

    public ScheduleFrequency ScheduleFrequency { get; set; } = ScheduleFrequency.Weekly;

    /// <summary>0 = Sonntag … 6 = Samstag.</summary>
    public List<int> ScheduleDays { get; set; } = new() { 0 };

    public int ScheduleMonthDay { get; set; } = 1;

    /// <summary>Uhrzeit "HH:mm".</summary>
    public string ScheduleTime { get; set; } = "03:00";

    /// <summary>"C:", "D:" …; leer = alle unterstützten.</summary>
    public List<string> AutoDrives { get; set; } = new();

    /// <summary>Prozent; HDDs automatisch erst ab diesem Wert optimieren.</summary>
    public double AutoMinFragmentation { get; set; } = 3;

    public bool AutoTrimSsd { get; set; } = true;

    public bool IdleAutomation { get; set; }

    public int IdleMinutes { get; set; } = 10;

    /// <summary>Unter 2 Minuten hielte sich die Leerlauf-Pflege sofort selbst an („PC wird benutzt“ gilt bis 2 Minuten Ruhe).</summary>
    public const int MinIdleMinutes = 2;

    /// <summary>Gilt für automatische Läufe.</summary>
    public bool PauseWhenUserActive { get; set; } = true;

    public bool PauseOnFullscreen { get; set; } = true;

    /// <summary>Automatische Läufe mit niedriger Ein-/Ausgabe-Priorität.</summary>
    public bool BackgroundPriority { get; set; } = true;

    public DateTime LastAutoRun { get; set; }

    /// <summary>"schedule", "idle", "manual" oder "tray"; leer: unbekannt.</summary>
    public string LastAutoTrigger { get; set; } = "";

    public IdleFrequency IdleFrequency { get; set; } = IdleFrequency.Daily;

    /// <summary>Schützt vor zu häufigen Starts einer veralteten Aufgabe.</summary>
    public DateTime LastScheduledRun { get; set; }

    /// <summary>0 niedrig, 1 unter normal, 2 normal, 3 höher als normal.</summary>
    public int ProcessPriority { get; set; } = 1;

    /// <summary>Auch manuelle Läufe im Windows-Hintergrundmodus für Ein-/Ausgabe.</summary>
    public bool BackgroundPriorityManual { get; set; }

    /// <summary>Vor der Boot-Optimierung Windows das Start-Layout neu erstellen lassen.</summary>
    public bool RefreshBootLayout { get; set; } = true;

    /// <summary>Vor dem Optimieren auf SMART-Warnungen prüfen und nachfragen.</summary>
    public bool CheckHealthFirst { get; set; } = true;

    /// <summary>Kritische Laufwerke bleiben immer ausgenommen; von Hand fragt Gimbo weiterhin nach.</summary>
    public bool AutoDespiteHealthWarning { get; set; }

    /// <summary>Nach jedem Lauf einen Laufwerksbericht speichern.</summary>
    public bool ReportAutoSave { get; set; }

    public bool ReportOpenAfter { get; set; } = true;

    public bool ReportInApp { get; set; } = true;

    /// <summary>Leer = %APPDATA%\GimboDefragger\reports.</summary>
    public string? ReportFolder { get; set; }

    /// <summary>Tage, 0 = alle.</summary>
    public int ReportRunDays { get; set; } = 30;

    /// <summary>Verlauf der Läufe und der Fragmentierung nach so vielen Tagen löschen (0 = nie).</summary>
    public int HistoryKeepDays { get; set; }

    public bool UpdateCheck { get; set; } = true;

    public bool AutoUpdate { get; set; }

    public DateTime LastUpdateCheck { get; set; }


    /// <summary>Version, für die Windows die Symbole schon neu laden sollte (nach einem Update mit neuem Icon).</summary>
    public string? IconsRefreshedFor { get; set; }

    /// <summary>Pixel.</summary>
    public int BlockSize { get; set; } = 10;

    /// <summary>0 klassisch, 1 flach, 2 weich, 3 Füllstand, 4 Punkte.</summary>
    public int MapStyle { get; set; } = 1;

    /// <summary>Blau/Orange statt Rot/Grün.</summary>
    public bool ColorBlindMap { get; set; }

    /// <summary>0 kompakt (nur Name), 1 normal, 2 ausführlich.</summary>
    public int DriveListMode { get; set; } = 1;

    /// <summary>Seitenleiste mit Namen unter den Symbolen (sonst schmal, nur Symbole).</summary>
    public bool SidebarLabels { get; set; } = true;

    /// <summary>Ab dieser Größe wandert eine Datei bei HDDs nach hinten.</summary>
    public int LargeFileMb { get; set; } = 256;

    /// <summary>Große Dateien, die so lange nicht geändert wurden, gelten als selten genutzt.</summary>
    public int ColdDays { get; set; } = 30;

    /// <summary>Startdateien von Windows und Ordner in die schnellste Zone.</summary>
    public bool HddBootFilesFront { get; set; } = true;

    /// <summary>Nur große, selten genutzte Dateien.</summary>
    public bool HddLargeToEnd { get; set; } = true;

    /// <summary>Lücken schließen, freien Platz am Stück.</summary>
    public bool HddConsolidate { get; set; } = true;

    /// <summary>Dateien bis zu dieser Größe dürfen kurz ausweichen, um Lücken zu schließen.</summary>
    public int ConsolidateMoveMaxMb { get; set; } = 512;

    /// <summary>Schont die SSD: nur Dateien mit mindestens so vielen Fragmenten.</summary>
    public int SsdMinFragments { get; set; } = 20;

    /// <summary>Planen und zeigen, aber nichts verschieben.</summary>
    public bool DryRun { get; set; }

    public bool PauseOnBattery { get; set; } = true;

    public AfterRunAction After { get; set; } = AfterRunAction.Nothing;

    /// <summary>Pfade oder Muster (* und ?), z. B. "D:\VMs\*" oder "*.vhdx".</summary>
    public List<string> Exclusions { get; set; } = new();

    public string? LastDrive { get; set; }

    /// <summary>Aus schont schlafende Festplatten und den Windows-Start; Zeitplan und Leerlauf analysieren ohnehin selbst.</summary>
    public bool AnalyzeOnStart { get; set; }

    /// <summary>Schlüssel "D:"; damit die Liste ohne neue Analyse etwas zeigt.</summary>
    public Dictionary<string, KnownDrive> Known { get; set; } = new();

    /// <summary>Kommen bei HDDs an den schnellen Anfang der Platte.</summary>
    public List<string> FastFolders { get; set; } = new();

    /// <summary>Schlüssel "D:".</summary>
    public Dictionary<string, DriveRule> DriveRules { get; set; } = new();

    /// <summary>Bei Wiederherstellungspunkten große Umschichtungen auslassen: sie vergrößern die Schattenkopien, Windows löscht dafür ältere Punkte.</summary>
    public bool ShadowCopyGentle { get; set; } = true;

    /// <summary>chkdsk /scan vor der ersten Optimierung eines Laufwerks.</summary>
    public bool CheckBeforeFirstOptimize { get; set; }

    /// <summary>Letzte Prüfung ohne Befund je Laufwerk (Buchstabe und Größe; ältere Versionen: nur der Buchstabe).</summary>
    public Dictionary<string, DateTime> CheckedDrives { get; set; } = new();

    /// <summary>Wurde dieses Laufwerk schon ohne Befund geprüft? Eine andere Platte mit demselben Buchstaben zählt nicht.</summary>
    public bool WasChecked(string letter, long totalBytes) =>
        CheckedDrives.ContainsKey(Automation.FragHistory.KeyOf(letter, totalBytes))
        // Eintrag einer älteren Version: gilt, wenn der gemerkte Stand dieselbe Größe hat
        || CheckedDrives.ContainsKey(letter.ToUpperInvariant()) && Known.GetValueOrDefault(letter.ToUpperInvariant())?.TotalBytes == totalBytes;

    public void MarkChecked(string letter, long totalBytes)
    {
        CheckedDrives.Remove(letter.ToUpperInvariant());
        CheckedDrives[Automation.FragHistory.KeyOf(letter, totalBytes)] = DateTime.Now;
    }

    /// <summary>Starttyp fremder Defrag-Dienste vor dem Abschalten, damit sie beim Wiedereinschalten auch nach einem Neustart wie vorher starten.</summary>
    public Dictionary<string, string> ForeignServiceStart { get; set; } = new();

    /// <summary>Warnen, wenn SMART-Zähler seit dem letzten Mal gestiegen sind.</summary>
    public bool HealthTrendWarnings { get; set; } = true;

    public bool ExplorerMenu { get; set; }

    /// <summary>Nach Herunterfahren, Neustart oder Absturz beim nächsten Start fortsetzen.</summary>
    public bool ResumeAfterRestart { get; set; } = true;

    /// <summary>Bleiben stehen, wenn das Programm mittendrin endet.</summary>
    public List<PendingRun> Pending { get; set; } = new();

    /// <summary>Danach-Aktion der von einem Update unterbrochenen Läufe: gilt einmal für den fortgesetzten Durchgang.</summary>
    public AfterRunAction? ResumeAfter { get; set; }

    /// <summary>Von Gimbo gestartetes Herunterfahren (UTC), das beim Abmelden noch ausstand: der nächste Start prüft, ob es zustande kam.</summary>
    public DateTime? ShutdownAt { get; set; }

    /// <summary>Dafür zurückgehaltene Berichte (nur die Anzahl; die Seite Berichte listet sie).</summary>
    public int ShutdownReports { get; set; }

    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    /// <summary>Erster Start und „Ursprüngliche Größe“.</summary>
    public const double DefaultWindowWidth = 1320, DefaultWindowHeight = 860;

    public double WindowWidth { get; set; } = DefaultWindowWidth;
    public double WindowHeight { get; set; } = DefaultWindowHeight;
    public bool WindowMaximized { get; set; }

    /// <summary>Allgemeine Werte mit den Regeln des Laufwerks überlagert; gentle: Wiederherstellungspunkte vorhanden.</summary>
    public AppSettings ForDrive(string letter, bool gentle = false)
    {
        var s = (AppSettings)MemberwiseClone();
        s.Exclusions = Exclusions.ToList();
        if (DriveRules.TryGetValue(letter, out var r))
        {
            if (r.BootFilesFront is { } b) s.HddBootFilesFront = b;
            if (r.LargeToEnd is { } l) s.HddLargeToEnd = l;
            if (r.Consolidate is { } c) s.HddConsolidate = c;
            s.Exclusions.AddRange(r.Exclusions.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
        if (gentle)
        {
            // schonend wegen Wiederherstellungspunkten: nur zersplitterte Dateien zusammenfügen, nichts umsortieren
            s.HddLargeToEnd = false;
            s.HddConsolidate = false;
            s.HddBootFilesFront = false;
            s.FastFolders = new List<string>();
        }
        return s;
    }

    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        // Handbearbeitung: ein Komma am Ende oder ein Kommentar macht die Datei nicht unlesbar
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        // unbekannte Enum-Namen (etwa nach einem Downgrade) verwerfen nicht die ganze Datei
        Converters = { new TolerantEnumConverter() },
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    /// <summary>Mehrere Threads teilen sich die .tmp-Datei.</summary>
    private static readonly object SaveLock = new();

    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GimboDefragger");

    /// <summary>
    /// Erste Verknüpfung (Junction, Symlink) auf dem Weg zu path, sonst null. In Gimbos Ordnern unter %APPDATA% und
    /// %LOCALAPPDATA% darf jedes Programm des Benutzers ändern, auch ohne Adminrechte: über eine Verknüpfung schriebe und löschte
    /// Gimbo mit Adminrechten woanders. Geprüft wird nur unterhalb dieser beiden Ordner: sie selbst (oft per Junction auf eine
    /// andere Platte gelegt) tauscht niemand aus, solange andere Programme darin Dateien offen haben; anderswo (ein selbst
    /// gewählter Berichtsordner) legt Gimbo nur neue Dateien an und überschreibt nichts.
    /// shortcut: prüft vor dem Zugriff, nicht im selben Handle; ein Austausch genau dazwischen bleibt möglich, dann Handles ohne Folgen von Verknüpfungen öffnen.
    /// Ohne RedirectionGuard (Windows 10) zusätzlich bis zur Laufwerkswurzel: die beiden Ordner leitet Windows aus USERPROFILE ab, das
    /// jedes Programm des Benutzers setzen kann; dort gelten nur Verknüpfungen, die Administratoren oder SYSTEM gehören.
    /// </summary>
    public static string? LinkOnPath(string path) =>
        LinkOnPath(path, [Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)],
            ProcessGuard.GuardMissing);

    internal static string? LinkOnPath(string path, string[] bases, bool toRoot)
    {
        string full = Path.GetFullPath(path).TrimEnd('\\');
        string? stop = bases.Select(b => b.TrimEnd('\\'))
            .FirstOrDefault(b => b.Length > 0 && full.StartsWith(b + "\\", StringComparison.OrdinalIgnoreCase));
        if (stop == null) return null;
        int end = toRoot ? (Path.GetPathRoot(full)?.TrimEnd('\\').Length ?? stop.Length) : stop.Length;
        for (string? p = full; p != null && p.Length > end; p = Path.GetDirectoryName(p))
        {
            FileSystemInfo info = File.Exists(p) ? new FileInfo(p) : new DirectoryInfo(p);
            // erst das Kennzeichen: die Frage nach dem Ziel kann auf FAT oder manchen NAS mit Fehler statt „keine Verknüpfung“ antworten
            if (!info.Exists || !info.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
            // oberhalb der beiden Ordner (nur ohne RedirectionGuard): vom System angelegte Verknüpfungen sind kein Angriff
            if (p.Length <= stop.Length && OnlyAdminsCanChange(info)) continue;
            try
            {
                if (info.LinkTarget != null) return p; // nur echte Verknüpfungen, keine OneDrive-Platzhalter
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return p; // Analysepunkt unbekannter Art: lieber nicht hindurch schreiben
            }
        }
        return null;
    }

    /// <summary>
    /// Besitzer Administratoren, SYSTEM oder ein Dienst, und niemand sonst darf sie ändern: ohne Adminrechte weder anzulegen
    /// noch umzubiegen (eine einmal mit Adminrechten angelegte Verknüpfung kann vom Profil Schreibrechte erben).
    /// </summary>
    private static bool OnlyAdminsCanChange(FileSystemInfo info)
    {
        try
        {
            return !Automation.WindowsTasks.WritableByOthers(info is DirectoryInfo d
                ? d.GetAccessControl() : ((FileInfo)info).GetAccessControl());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { return false; }
    }

    /// <summary>
    /// Erst daneben neu anlegen, dann umbenennen: ein harter Link auf eine fremde Datei (für LinkOnPath unsichtbar) wird so ersetzt
    /// statt mit Adminrechten überschrieben.
    /// </summary>
    public static void CopyFresh(string src, string dest)
    {
        string tmp = dest + ".neu";
        File.Delete(tmp);
        File.Copy(src, tmp);
        // erbt den Schreibschutz der Quelle: bliebe sonst nach gescheitertem Umbenennen unlöschbar liegen
        File.SetAttributes(tmp, FileAttributes.Normal);
        try { File.Move(tmp, dest, true); }
        catch { File.Delete(tmp); throw; }
    }

    /// <summary>Eine vorhandene (vielleicht harter Link auf eine fremde Datei) nur entfernen, nie hineinschreiben.</summary>
    public static FileStream CreateFresh(string path)
    {
        File.Delete(path);
        return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    /// <summary>Vor dem Schreiben oder Löschen.</summary>
    public static void ThrowIfLinked(string path)
    {
        if (LinkOnPath(path) is { } link)
            throw new IOException(L.T("Gimbo schreibt aus Sicherheitsgründen nicht durch eine Verknüpfung: ", "For safety Gimbo does not write through a link: ") + link);
    }

    /// <summary>Nie durch eine Verknüpfung hindurch (sonst IOException).</summary>
    public static string RealDir(string dir)
    {
        ThrowIfLinked(dir);
        Directory.CreateDirectory(dir);
        ThrowIfLinked(dir);
        return dir;
    }

    public static string FilePath => Path.Combine(Folder, "settings.json");

    /// <summary>Für Tests und Screenshots: anderer Speicherort.</summary>
    public static string? OverridePath { get; set; }

    private static string Target => OverridePath ?? FilePath;

    /// <summary>Datei da, aber samt Sicherung unlesbar: dann nichts an Windows-Aufgaben ändern.</summary>
    [JsonIgnore]
    public bool LoadFailed { get; private set; }

    /// <summary>Wohin die unlesbare Datei weggesichert wurde (null: alles in Ordnung), für einen einmaligen Hinweis.</summary>
    [JsonIgnore]
    public string? BrokenCopy { get; private set; }

    /// <summary>Aus der .bak, weil die eigentliche Datei unlesbar war.</summary>
    [JsonIgnore]
    public bool RestoredFromBackup { get; private set; }

    /// <summary>Beim Laden unlesbar: beim Speichern nicht über die (gute) Sicherung kopieren.</summary>
    private bool _targetUnreadable;

    /// <summary>Unlesbare Datei nicht weggesichert: die Sicherung in dieser Sitzung nicht anfassen.</summary>
    private bool _keepBackup;

    private static bool LinkedFolder()
    {
        try { return Path.GetDirectoryName(Path.GetFullPath(Target)) is { } dir && LinkOnPath(dir) != null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return true; }
    }

    public static AppSettings Load()
    {
        string? broken = null;
        bool targetUnreadable = false, copyFailed = false;
        foreach (var file in new[] { Target, Target + ".bak" })
        {
            if (!File.Exists(file)) continue;
            try
            {
                if (JsonSerializer.Deserialize<AppSettings>(ReadShared(file), Json) is { } s)
                {
                    s.Normalize();
                    s._targetUnreadable = targetUnreadable;
                    s._keepBackup = copyFailed;
                    s.RestoredFromBackup = targetUnreadable;
                    s.BrokenCopy = broken;
                    return s;
                }
            }
            catch
            {
                // kaputte Datei: unten wegsichern und die Sicherung versuchen
            }
            // unlesbar (Ausnahme oder "null"): einmal wegsichern, damit sie beim Speichern nicht verloren geht
            var copy = SaveBrokenCopy(file);
            copyFailed |= copy is null;
            if (file == Target)
            {
                targetUnreadable = true;
                broken = copy;
            }
            else
            {
                broken ??= copy;
            }
        }
        return new AppSettings
        {
            // durch eine Verknüpfung liest der Prozess mit Adminrechten nicht (ProcessGuard): nicht als „keine Einstellungen“ werten,
            // sonst entfernte der Abgleich Autostart und Zeitplan
            LoadFailed = File.Exists(Target) || LinkedFolder(),
            _targetUnreadable = targetUnreadable,
            _keepBackup = copyFailed,
            BrokenCopy = broken,
        };
    }

    /// <summary>Hält ein anderes Programm (Virenscanner, Synchronisierung) die Datei fest, kurz warten statt sie als kaputt zu werten.</summary>
    internal static string ReadShared(string file)
    {
        for (int i = 1; ; i++)
        {
            try
            {
                using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var r = new StreamReader(fs);
                return r.ReadToEnd();
            }
            catch (IOException) when (i < 4 && File.Exists(file))
            {
                Thread.Sleep(200);
            }
        }
    }

    /// <summary>Nach "&lt;Datei&gt;.defekt-&lt;Zeitstempel&gt;", außer es gibt schon eine Kopie mit gleichem Inhalt.</summary>
    private static string? SaveBrokenCopy(string file)
    {
        // eine Verknüpfung könnte auf eine nur für Admins lesbare Datei zeigen: deren Inhalt nie daneben legen
        if (LinkOnPath(file) != null) return null;
        try
        {
            var bytes = File.ReadAllBytes(file);
            var dir = Path.GetDirectoryName(Path.GetFullPath(file))!;
            var name = Path.GetFileName(file);
            foreach (var old in Directory.EnumerateFiles(dir, name + ".defekt-*"))
            {
                try
                {
                    if (File.ReadAllBytes(old).AsSpan().SequenceEqual(bytes)) return old;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
            var copy = Path.Combine(dir, $"{name}.defekt-{DateTime.Now:yyyyMMdd-HHmmss}");
            ThrowIfLinked(copy);
            // vorhersagbarer Name: ein dort angelegter harter Link auf eine fremde Datei wird ersetzt, nie beschrieben
            using (var fs = CreateFresh(copy)) fs.Write(bytes);
            return copy;
        }
        catch
        {
            // nicht lesbar oder nicht beschreibbar: die Sicherung wird beim Speichern trotzdem geschont
            return null;
        }
    }

    /// <summary>Unsinnige Werte (Handeingabe, alte Versionen) in den gültigen Bereich bringen.</summary>
    public void Normalize()
    {
        LargeFileMb = Math.Clamp(LargeFileMb, 1, 1024 * 1024);
        ColdDays = Math.Clamp(ColdDays, 1, 3650);
        SsdMinFragments = Math.Clamp(SsdMinFragments, 2, 100_000);
        ConsolidateMoveMaxMb = Math.Clamp(ConsolidateMoveMaxMb, 1, 1024 * 1024);
        IdleMinutes = Math.Clamp(IdleMinutes, MinIdleMinutes, 24 * 60);
        // 0 = alle Läufe (wie bei HistoryKeepDays 0 = nie löschen)
        ReportRunDays = Math.Clamp(ReportRunDays, 0, 3650);
        HistoryKeepDays = Math.Clamp(HistoryKeepDays, 0, 3650);
        ScheduleMonthDay = Math.Clamp(ScheduleMonthDay, 1, 28);
        BlockSize = Math.Clamp(BlockSize, 4, 32);
        if (double.IsNaN(AutoMinFragmentation) || AutoMinFragmentation < 0) AutoMinFragmentation = 0;
        if (AutoMinFragmentation > 50) AutoMinFragmentation = 50; // wie das Feld unter Zeitplan
        // "Infinity" ist in der Datei erlaubt (benannte Zahlen), WPF wirft dann beim Öffnen des Fensters
        if (!double.IsFinite(WindowWidth) || !double.IsFinite(WindowHeight)) (WindowWidth, WindowHeight) = (DefaultWindowWidth, DefaultWindowHeight);
        if (!double.IsFinite(WindowLeft) || !double.IsFinite(WindowTop)) (WindowLeft, WindowTop) = (double.NaN, double.NaN);

        // Unbekannte Enum-Werte (neuere Version, Handeingabe) auf den Standard
        if (!Enum.IsDefined(Language)) Language = UiLanguage.Auto;
        if (!Enum.IsDefined(Theme)) Theme = ThemeChoice.System;
        if (!Enum.IsDefined(ScheduleFrequency)) ScheduleFrequency = ScheduleFrequency.Weekly;
        if (!Enum.IsDefined(IdleFrequency)) IdleFrequency = IdleFrequency.Daily;
        LastAutoTrigger ??= "";
        if (!Enum.IsDefined(After)) After = AfterRunAction.Nothing;
        if (ResumeAfter is { } ra && !Enum.IsDefined(ra)) ResumeAfter = null;
        if (ShutdownReports < 0) ShutdownReports = 0;

        // "null" in der Datei (Handbearbeitung) setzt Sammlungen auf null: wieder leer anlegen
        ScheduleTime ??= "03:00";
        ScheduleDays ??= new() { 0 };
        AutoDrives ??= new();
        Exclusions ??= new();
        Known ??= new();
        FastFolders ??= new();
        DriveRules ??= new();
        CheckedDrives ??= new();
        ForeignServiceStart ??= new();
        Pending ??= new();
        // nur ändern, wenn wirklich etwas zu entfernen ist (Save läuft auch während eines Laufs)
        RemoveNulls(AutoDrives);
        RemoveNulls(Exclusions);
        RemoveNulls(FastFolders);
        RemoveNullValues(Known);
        RemoveNullValues(DriveRules);
        RemoveNullValues(ForeignServiceStart);
        Known = UpperKeys(Known);
        DriveRules = UpperKeys(DriveRules);
        CheckedDrives = UpperKeys(CheckedDrives);
        foreach (var r in DriveRules.Values)
        {
            r.Exclusions ??= new();
            RemoveNulls(r.Exclusions);
        }
        // Wochentage nur 0 (Sonntag) bis 6, jeder einmal; ohne gültigen Tag Sonntag
        if (ScheduleDays.Any(d => d is < 0 or > 6) || ScheduleDays.Distinct().Count() != ScheduleDays.Count || ScheduleDays.Count == 0)
        {
            var days = ScheduleDays.Where(d => d is >= 0 and <= 6).Distinct().ToList();
            ScheduleDays = days.Count > 0 ? days : new() { 0 };
        }
        // Läufe mit unbekanntem Auftrag (neuere Version) nicht fortsetzen, statt sie als anderen Auftrag zu deuten
        if (Pending.Any(BadPending)) Pending.RemoveAll(BadPending);
    }

    private static bool BadPending(PendingRun? p) => p is null || !Enum.IsDefined(p.Job) || string.IsNullOrEmpty(p.Drive);

    private static void RemoveNulls(List<string> list)
    {
        if (list.Any(x => x is null)) list.RemoveAll(x => x is null);
    }

    /// <summary>Laufwerksschlüssel groß ("d:" von Hand wird "D:", sonst übersähe ForDrive die Regel); bei Doppelten gilt der richtig geschriebene.</summary>
    internal static Dictionary<string, T> UpperKeys<T>(Dictionary<string, T> dict)
    {
        if (dict.Keys.All(k => k == k.ToUpperInvariant())) return dict; // Save läuft auch während eines Laufs: nur bei Bedarf ersetzen
        var res = new Dictionary<string, T>();
        foreach (var (k, v) in dict.OrderBy(kv => kv.Key != kv.Key.ToUpperInvariant())) res.TryAdd(k.ToUpperInvariant(), v);
        return res;
    }

    private static void RemoveNullValues<T>(Dictionary<string, T> dict) where T : class
    {
        foreach (var k in dict.Where(kv => kv.Value is null).Select(kv => kv.Key).ToList()) dict.Remove(k);
    }

    /// <summary>false, wenn es nicht ging (nicht kritisch, nur wer darauf aufbaut, fragt nach).</summary>
    public bool Save()
    {
        lock (SaveLock)
        {
            Normalize();
            try
            {
                RealDir(Path.GetDirectoryName(Path.GetFullPath(Target))!);
                string tmp = Target + ".tmp";
                ThrowIfLinked(tmp);
                ThrowIfLinked(Target);
                string bak = Target + ".bak";
                ThrowIfLinked(bak);
                // Durchschreiben: nach einem Stromausfall stünde sonst eine Datei voller Nullbytes da
                using (var fs = CreateFresh(tmp))
                {
                    JsonSerializer.Serialize(fs, this, Json);
                    fs.Flush(true);
                }
                if (File.Exists(Target) && !_targetUnreadable && !_keepBackup)
                {
                    try
                    {
                        // letzte gute Fassung als Sicherung: umbenennen statt kopieren, sie ist längst auf der Platte
                        File.Replace(tmp, Target, bak, ignoreMetadataErrors: true);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        // z. B. gesperrte oder schreibgeschützte Sicherung: kopieren und ersetzen
                        if (File.Exists(Target))
                        {
                            try { CopyFresh(Target, bak); }
                            catch (Exception cx) when (cx is IOException or UnauthorizedAccessException) { }
                        }
                        File.Move(tmp, Target, true);
                    }
                }
                else
                {
                    // fehlt oder war unlesbar: die (gute) Sicherung nicht überschreiben; das Original liegt als .defekt-Kopie daneben,
                    // war es beim Laden nur gesperrt, fehlt die Kopie noch: jetzt nachholen
                    if (_targetUnreadable && BrokenCopy == null && File.Exists(Target)) BrokenCopy = SaveBrokenCopy(Target);
                    File.Move(tmp, Target, true);
                }
                LoadFailed = false;
                _targetUnreadable = false;
                return true;
            }
            catch
            {
                // Einstellungen sind nicht kritisch
                return false;
            }
        }
    }
}

/// <summary>
/// Wie <see cref="JsonStringEnumConverter"/>, aber unbekannte Namen ergeben einen undefinierten Wert, den <see cref="AppSettings.Normalize"/>
/// korrigiert: ein neuer Wert (etwa nach einem Downgrade) macht nicht die ganze Datei unlesbar.
/// </summary>
internal sealed class TolerantEnumConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(typeToConvert))!;

    private sealed class Converter<T> : JsonConverter<T> where T : struct, Enum
    {
        /// <summary>Kein Enum der Einstellungen nutzt diesen Wert: steht für „unbekannt“.</summary>
        private static readonly T Unknown = (T)Enum.ToObject(typeof(T), int.MinValue);

        public override bool HandleNull => true;

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.String:
                    return Enum.TryParse<T>(reader.GetString(), ignoreCase: true, out var v) ? v : Unknown;
                case JsonTokenType.Number:
                    return reader.TryGetInt32(out var n) ? (T)Enum.ToObject(typeof(T), n) : Unknown;
                default:
                    reader.Skip();
                    return Unknown;
            }
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            if (Enum.IsDefined(value)) writer.WriteStringValue(value.ToString());
            else writer.WriteNumberValue(Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
