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
}

/// <summary>Wie oft die Pflege im Leerlauf höchstens läuft (gezählt ab dem letzten automatischen Lauf).</summary>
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

/// <summary>Ergebnis der letzten Analyse eines Laufwerks. <see cref="TotalBytes"/> erkennt, ob unter dem Buchstaben noch dasselbe Laufwerk steckt.</summary>
/// <param name="Actionable">Behebbarer Anteil (wie <see cref="Model.VolumeStats.ActionableFragmentation"/>), null bei älteren Einträgen.</param>
public sealed record KnownDrive(double Fragmentation, DateTime Time, long TotalBytes, double? Actionable = null)
{
    /// <summary>Wert für den Vergleich mit der Grenze der Automatik.</summary>
    public double ForLimit => Actionable ?? Fragmentation;
}

/// <summary>Eigene Regeln eines Laufwerks; null heißt „wie in den allgemeinen Einstellungen“.</summary>
public sealed class DriveRule
{
    public bool? BootFilesFront { get; set; }
    public bool? LargeToEnd { get; set; }
    public bool? Consolidate { get; set; }
    /// <summary>Zusätzliche Ausschlüsse nur für dieses Laufwerk.</summary>
    public List<string> Exclusions { get; set; } = new();

    [JsonIgnore]
    public bool IsEmpty => BootFilesFront == null && LargeToEnd == null && Consolidate == null && Exclusions.Count == 0;
}

/// <summary>Ein Lauf, der beim Herunterfahren oder Abbrechen des Programms noch nicht fertig war.</summary>
public sealed record PendingRun
{
    public string Drive { get; init; } = "";
    public Engine.JobKind Job { get; init; }
    public bool Automatic { get; init; }
    public DateTime Started { get; init; }
    /// <summary>Für <see cref="Engine.JobKind.Files"/>: die gewählten Dateien und Ordner.</summary>
    public List<string>? Paths { get; init; }

    /// <summary>Größe des Laufwerks beim Start (0 = unbekannt, ältere Einträge): erkennt ein anderes Laufwerk mit demselben Buchstaben.</summary>
    public long TotalBytes { get; init; }

    /// <summary>Kennung des Laufwerks beim Start (leer = unbekannt, ältere Einträge).</summary>
    public string VolumeId { get; init; } = "";

    /// <summary>
    /// Gehört der Eintrag zu diesem Laufwerk? Größe und, wo beide bekannt, die Kennung müssen passen (zwei baugleiche Platten
    /// unter demselben Buchstaben); ohne bekannte Angaben (alter Eintrag) zählt nur der Buchstabe.
    /// </summary>
    public bool SameDisk(Model.VolumeInfo info) =>
        (TotalBytes == 0 || TotalBytes == info.TotalBytes)
        && (VolumeId.Length == 0 || info.VolumeId.Length == 0 || VolumeId.Equals(info.VolumeId, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Abgelaufen: älter als drei Tage seit dem ersten Start, oder die Uhr wurde seither zurückgestellt. In Weltzeit, sonst sähe
    /// ein Lauf aus der Stunde vor dem Zurückstellen auf Winterzeit wie aus der Zukunft aus.
    /// </summary>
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

    // ---------------- Start und Infobereich ----------------

    /// <summary>Mit Windows starten (Aufgabe in der Aufgabenplanung, damit keine UAC-Abfrage kommt).</summary>
    public bool StartWithWindows { get; set; }

    /// <summary>Beim Start mit Windows nur im Infobereich.</summary>
    public bool StartMinimized { get; set; } = true;

    /// <summary>Schließen-Knopf versteckt das Fenster im Infobereich statt das Programm zu beenden.</summary>
    public bool CloseToTray { get; set; } = true;

    /// <summary>Symbol im Infobereich zeigen.</summary>
    public bool TrayIcon { get; set; } = true;

    /// <summary>Hinweise als Windows-Benachrichtigung (Ergebnis, Warnungen, Updates).</summary>
    public bool Notifications { get; set; } = true;

    // ---------------- Automatik ----------------

    /// <summary>Zeitplan aktiv (Aufgabe in der Windows-Aufgabenplanung).</summary>
    public bool ScheduleEnabled { get; set; }

    public ScheduleFrequency ScheduleFrequency { get; set; } = ScheduleFrequency.Weekly;

    /// <summary>Wochentage für "wöchentlich" (0 = Sonntag … 6 = Samstag).</summary>
    public List<int> ScheduleDays { get; set; } = new() { 0 };

    /// <summary>Tag im Monat für "monatlich".</summary>
    public int ScheduleMonthDay { get; set; } = 1;

    /// <summary>Uhrzeit "HH:mm".</summary>
    public string ScheduleTime { get; set; } = "03:00";

    /// <summary>Laufwerke für Automatik ("C:", "D:" …); leer = alle unterstützten.</summary>
    public List<string> AutoDrives { get; set; } = new();

    /// <summary>HDDs automatisch erst ab dieser Fragmentierung (Prozent) optimieren.</summary>
    public double AutoMinFragmentation { get; set; } = 3;

    /// <summary>SSDs bei der Automatik per TRIM pflegen.</summary>
    public bool AutoTrimSsd { get; set; } = true;

    /// <summary>Automatisch arbeiten, wenn der PC eine Weile nicht benutzt wird (höchstens einmal am Tag).</summary>
    public bool IdleAutomation { get; set; }

    public int IdleMinutes { get; set; } = 10;

    /// <summary>Pausieren, solange jemand am PC arbeitet (gilt für automatische Läufe).</summary>
    public bool PauseWhenUserActive { get; set; } = true;

    /// <summary>Auch bei Spielen und Filmen im Vollbild pausieren.</summary>
    public bool PauseOnFullscreen { get; set; } = true;

    /// <summary>Automatische Läufe mit niedriger Ein-/Ausgabe-Priorität (bremst andere Programme nicht).</summary>
    public bool BackgroundPriority { get; set; } = true;

    public DateTime LastAutoRun { get; set; }

    /// <summary>Was den letzten automatischen Lauf ausgelöst hat: "schedule", "idle", "manual" oder "tray" (leer: unbekannt).</summary>
    public string LastAutoTrigger { get; set; } = "";

    /// <summary>Pflege im Leerlauf höchstens täglich, wöchentlich oder monatlich.</summary>
    public IdleFrequency IdleFrequency { get; set; } = IdleFrequency.Daily;

    /// <summary>Wann der letzte Lauf über den Zeitplan begann; schützt vor zu häufigen Starts einer veralteten Aufgabe.</summary>
    public DateTime LastScheduledRun { get; set; }

    /// <summary>Priorität des Programms: 0 niedrig, 1 unter normal, 2 normal, 3 höher als normal.</summary>
    public int ProcessPriority { get; set; } = 1;

    /// <summary>Auch manuelle Läufe schonend im Hintergrund (Windows-Hintergrundmodus für Ein-/Ausgabe).</summary>
    public bool BackgroundPriorityManual { get; set; }

    /// <summary>Vor der Boot-Optimierung Windows das Start-Layout neu erstellen lassen.</summary>
    public bool RefreshBootLayout { get; set; } = true;

    // ---------------- Sicherheit ----------------

    /// <summary>Vor dem Optimieren auf SMART-Warnungen prüfen und nachfragen.</summary>
    public bool CheckHealthFirst { get; set; } = true;

    /// <summary>
    /// Automatik (Zeitplan, Leerlauf) pflegt auch Laufwerke mit auffälligen Gesundheitswerten. Kritische Laufwerke bleiben
    /// immer ausgenommen; von Hand fragt Gimbo weiterhin nach.
    /// </summary>
    public bool AutoDespiteHealthWarning { get; set; }

    // ---------------- Berichte ----------------

    /// <summary>Nach jedem Lauf einen Laufwerksbericht speichern.</summary>
    public bool ReportAutoSave { get; set; }

    /// <summary>Erstellte Berichte gleich öffnen.</summary>
    public bool ReportOpenAfter { get; set; } = true;

    /// <summary>Berichte im eigenen Fenster zeigen statt im Browser.</summary>
    public bool ReportInApp { get; set; } = true;

    /// <summary>Ordner für Berichte; leer = %APPDATA%\GimboDefragger\reports.</summary>
    public string? ReportFolder { get; set; }

    /// <summary>Zeitraum des Laufberichts in Tagen (0 = alle).</summary>
    public int ReportRunDays { get; set; } = 30;

    /// <summary>Verlauf der Läufe und der Fragmentierung nach so vielen Tagen von selbst löschen (0 = nie).</summary>
    public int HistoryKeepDays { get; set; }

    // ---------------- Update ----------------

    public bool UpdateCheck { get; set; } = true;

    public bool AutoUpdate { get; set; }

    public DateTime LastUpdateCheck { get; set; }


    /// <summary>Version, für die Windows schon gebeten wurde, die Symbole neu zu laden (nach einem Update mit neuem Icon).</summary>
    public string? IconsRefreshedFor { get; set; }

    /// <summary>Kantenlänge eines Kästchens der Karte in Pixeln.</summary>
    public int BlockSize { get; set; } = 10;

    /// <summary>Aussehen der Kästchen (0 klassisch, 1 flach, 2 weich, 3 Füllstand, 4 Punkte).</summary>
    public int MapStyle { get; set; } = 1;

    /// <summary>Kartenfarben farbenblind-freundlich (Blau/Orange statt Rot/Grün).</summary>
    public bool ColorBlindMap { get; set; }

    /// <summary>Laufwerksliste: 0 kompakt (nur Name), 1 normal, 2 ausführlich.</summary>
    public int DriveListMode { get; set; } = 1;

    /// <summary>Ab dieser Größe gilt eine Datei als groß (wandert bei HDDs nach hinten).</summary>
    public int LargeFileMb { get; set; } = 256;

    /// <summary>Große Dateien, die so lange nicht geändert wurden, gelten als selten genutzt.</summary>
    public int ColdDays { get; set; } = 30;

    /// <summary>HDD: Startdateien von Windows und Ordner nach vorne (schnellste Zone).</summary>
    public bool HddBootFilesFront { get; set; } = true;

    /// <summary>HDD: große, selten genutzte Dateien ans Ende.</summary>
    public bool HddLargeToEnd { get; set; } = true;

    /// <summary>HDD: Lücken schließen, freien Platz am Stück.</summary>
    public bool HddConsolidate { get; set; } = true;

    /// <summary>Dateien bis zu dieser Größe dürfen beim Zusammenschieben kurz ausweichen, um Lücken zu schließen.</summary>
    public int ConsolidateMoveMaxMb { get; set; } = 512;

    /// <summary>SSD: nur Dateien mit mindestens so vielen Fragmenten defragmentieren (schont die SSD).</summary>
    public int SsdMinFragments { get; set; } = 20;

    /// <summary>Probelauf: planen und zeigen, aber nichts verschieben.</summary>
    public bool DryRun { get; set; }

    public bool PauseOnBattery { get; set; } = true;

    public AfterRunAction After { get; set; } = AfterRunAction.Nothing;

    /// <summary>Ausgeschlossene Pfade oder Muster (* und ?), z. B. "D:\VMs\*" oder "*.vhdx".</summary>
    public List<string> Exclusions { get; set; } = new();

    public string? LastDrive { get; set; }

    /// <summary>
    /// Beim Programmstart alle Laufwerke einlesen. Aus (Standard): erst auf Knopfdruck, das schont schlafende Festplatten
    /// und den Windows-Start. Zeitplan und Leerlauf analysieren ohnehin selbst vor dem Pflegen.
    /// </summary>
    public bool AnalyzeOnStart { get; set; }

    /// <summary>Letzter bekannter Stand je Laufwerk (Schlüssel: Buchstabe wie "D:"), damit die Liste ohne neue Analyse etwas zeigt.</summary>
    public Dictionary<string, KnownDrive> Known { get; set; } = new();

    // ---------------- Neu in 1.1 ----------------

    /// <summary>Ordner, die bei HDDs an den schnellen Anfang der Platte kommen (z. B. Spiele, Projekte).</summary>
    public List<string> FastFolders { get; set; } = new();

    /// <summary>Eigene Regeln je Laufwerk (Schlüssel "D:").</summary>
    public Dictionary<string, DriveRule> DriveRules { get; set; } = new();

    /// <summary>Gibt es Wiederherstellungspunkte (Schattenkopien), werden die großen Umschichtungen ausgelassen: jedes Verschieben
    /// vergrößert sonst die Schattenkopien, und Windows löscht dafür ältere Wiederherstellungspunkte.</summary>
    public bool ShadowCopyGentle { get; set; } = true;

    /// <summary>Vor der ersten Optimierung eines Laufwerks das Dateisystem prüfen (chkdsk /scan).</summary>
    public bool CheckBeforeFirstOptimize { get; set; }

    /// <summary>Wann ein Laufwerk zuletzt ohne Befund geprüft wurde.</summary>
    public Dictionary<string, DateTime> CheckedDrives { get; set; } = new();

    /// <summary>Starttyp fremder Defrag-Dienste vor dem Abschalten durch Gimbo ("auto", "delayed-auto", "demand"),
    /// damit sie beim Wiedereinschalten wieder so starten wie vorher, auch nach einem Neustart.</summary>
    public Dictionary<string, string> ForeignServiceStart { get; set; } = new();

    /// <summary>Warnen, wenn SMART-Zähler (Sektoren, Fehler, Hitze) seit dem letzten Mal gestiegen sind.</summary>
    public bool HealthTrendWarnings { get; set; } = true;

    /// <summary>Eintrag „Mit Gimbo defragmentieren“ im Kontextmenü des Explorers.</summary>
    public bool ExplorerMenu { get; set; }

    /// <summary>Unterbrochene Läufe (Herunterfahren, Neustart, Absturz) beim nächsten Start fortsetzen.</summary>
    public bool ResumeAfterRestart { get; set; } = true;

    /// <summary>Läufe, die gerade laufen; bleiben stehen, wenn das Programm mittendrin endet.</summary>
    public List<PendingRun> Pending { get; set; } = new();

    /// <summary>Danach-Aktion der Läufe, die ein Update unterbrochen hat: gilt einmal für den fortgesetzten Durchgang.</summary>
    public AfterRunAction? ResumeAfter { get; set; }

    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    /// <summary>Ursprüngliche Fenstergröße (erster Start, „Ursprüngliche Größe“ in den Einstellungen).</summary>
    public const double DefaultWindowWidth = 1320, DefaultWindowHeight = 860;

    public double WindowWidth { get; set; } = DefaultWindowWidth;
    public double WindowHeight { get; set; } = DefaultWindowHeight;
    public bool WindowMaximized { get; set; }

    /// <summary>
    /// Einstellungen für einen Lauf auf diesem Laufwerk: allgemeine Werte mit den Regeln des Laufwerks überlagert.
    /// gentle: Wiederherstellungspunkte vorhanden, große Umschichtungen auslassen.
    /// </summary>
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

    // ---------------- Laden und Speichern ----------------

    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        // Handbearbeitung: ein Komma am Ende oder ein Kommentar macht die Datei nicht unlesbar
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        // Unbekannte Enum-Namen (etwa aus einer neueren Version nach einem Downgrade) verwerfen nicht die ganze Datei
        Converters = { new TolerantEnumConverter() },
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    /// <summary>Speichern aus mehreren Threads nicht ineinander laufen lassen (gemeinsame .tmp-Datei).</summary>
    private static readonly object SaveLock = new();

    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GimboDefragger");

    /// <summary>
    /// Erste Verknüpfung (Junction, Symlink) auf dem Weg zu path, sonst null. In Gimbos Ordnern unter %APPDATA% und
    /// %LOCALAPPDATA% darf jedes Programm des Benutzers ändern, auch ohne Adminrechte: über eine Verknüpfung schriebe und löschte
    /// Gimbo mit Adminrechten woanders. Geprüft wird nur unterhalb dieser beiden Ordner: sie selbst (oft per Junction auf eine
    /// andere Platte gelegt) tauscht niemand aus, solange andere Programme darin Dateien offen haben; anderswo (ein selbst
    /// gewählter Berichtsordner) legt Gimbo nur neue Dateien an und überschreibt nichts.
    /// shortcut: prüft vor dem Zugriff, nicht im selben Handle; ein Austausch genau dazwischen bleibt möglich, dann Handles ohne Folgen von Verknüpfungen öffnen.
    /// </summary>
    public static string? LinkOnPath(string path)
    {
        string full = Path.GetFullPath(path).TrimEnd('\\');
        string? stop = new[] { Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData }
            .Select(f => Environment.GetFolderPath(f).TrimEnd('\\'))
            .FirstOrDefault(b => b.Length > 0 && full.StartsWith(b + "\\", StringComparison.OrdinalIgnoreCase));
        if (stop == null) return null;
        for (string? p = full; p != null && p.Length > stop.Length; p = Path.GetDirectoryName(p))
        {
            FileSystemInfo info = File.Exists(p) ? new FileInfo(p) : new DirectoryInfo(p);
            // erst das Kennzeichen (liefert jedes Dateisystem): die Frage nach dem Ziel kann auf FAT oder manchen NAS mit einem
            // Fehler statt „keine Verknüpfung“ antworten
            if (!info.Exists || !info.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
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
    /// Kopieren, ohne in eine vorhandene Zieldatei zu schreiben: erst daneben neu anlegen, dann umbenennen. Ein harter Link (kein
    /// Analysepunkt, LinkOnPath sieht ihn nicht) auf eine fremde Datei wird so ersetzt statt mit Adminrechten überschrieben.
    /// </summary>
    public static void CopyFresh(string src, string dest)
    {
        string tmp = dest + ".neu";
        File.Delete(tmp);
        File.Copy(src, tmp);
        // die Kopie erbt den Schreibschutz der Quelle: so bliebe sie nach einem gescheiterten Umbenennen unlöschbar liegen
        File.SetAttributes(tmp, FileAttributes.Normal);
        try { File.Move(tmp, dest, true); }
        catch { File.Delete(tmp); throw; }
    }

    /// <summary>Neue Zwischendatei: eine vorhandene (vielleicht ein harter Link auf eine fremde Datei) nur entfernen, nie hineinschreiben.</summary>
    public static FileStream CreateFresh(string path)
    {
        File.Delete(path);
        return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    /// <summary>Vor dem Schreiben oder Löschen: IOException, wenn eine Verknüpfung auf dem Weg liegt.</summary>
    public static void ThrowIfLinked(string path)
    {
        if (LinkOnPath(path) is { } link)
            throw new IOException(L.T("Gimbo schreibt aus Sicherheitsgründen nicht durch eine Verknüpfung: ", "For safety Gimbo does not write through a link: ") + link);
    }

    /// <summary>Ordner anlegen, aber nie durch eine Verknüpfung hindurch (sonst IOException).</summary>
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

    /// <summary>Die Datei war da, ließ sich aber nicht lesen (auch die Sicherung nicht): dann nichts an Windows-Aufgaben ändern.</summary>
    [JsonIgnore]
    public bool LoadFailed { get; private set; }

    /// <summary>Die Einstellungsdatei war unlesbar und wurde hierhin weggesichert (null: alles in Ordnung).
    /// Damit kann die Oberfläche einmal darauf hinweisen, dass Einstellungen zurückgesetzt oder aus der Sicherung geholt wurden.</summary>
    [JsonIgnore]
    public string? BrokenCopy { get; private set; }

    /// <summary>Die Einstellungen kamen aus der Sicherung (.bak), weil die eigentliche Datei unlesbar war.</summary>
    [JsonIgnore]
    public bool RestoredFromBackup { get; private set; }

    /// <summary>Die Zieldatei war beim Laden unlesbar: beim nächsten Speichern nicht über die (gute) Sicherung kopieren.</summary>
    private bool _targetUnreadable;

    /// <summary>Eine unlesbare Datei ließ sich nicht wegsichern: die Sicherung in dieser Sitzung gar nicht anfassen.</summary>
    private bool _keepBackup;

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
            LoadFailed = File.Exists(Target),
            _targetUnreadable = targetUnreadable,
            _keepBackup = copyFailed,
            BrokenCopy = broken,
        };
    }

    /// <summary>
    /// Liest die Datei; hält sie gerade ein anderes Programm (Virenscanner, Synchronisierung) fest, kurz warten und erneut
    /// versuchen, statt sie gleich als kaputt zu werten und die Einstellungen zurückzusetzen.
    /// </summary>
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

    /// <summary>Kopiert eine unlesbare Datei nach "&lt;Datei&gt;.defekt-&lt;Zeitstempel&gt;", außer es gibt schon eine Kopie mit gleichem Inhalt.</summary>
    private static string? SaveBrokenCopy(string file)
    {
        // eine Verknüpfung könnte auf eine nur für Admins lesbare Datei zeigen: deren Inhalt nie lesbar daneben legen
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
            // der Name ist vorhersagbar: ein dort angelegter harter Link auf eine fremde Datei wird ersetzt, nie beschrieben
            using (var fs = CreateFresh(copy)) fs.Write(bytes);
            return copy;
        }
        catch
        {
            // nicht lesbar oder nicht beschreibbar: die Sicherung wird beim Speichern trotzdem geschont
            return null;
        }
    }

    /// <summary>Unsinnige Werte (Handeingabe, alte Versionen) auf einen gültigen Bereich bringen.</summary>
    public void Normalize()
    {
        LargeFileMb = Math.Clamp(LargeFileMb, 1, 1024 * 1024);
        ColdDays = Math.Clamp(ColdDays, 1, 3650);
        SsdMinFragments = Math.Clamp(SsdMinFragments, 2, 100_000);
        ConsolidateMoveMaxMb = Math.Clamp(ConsolidateMoveMaxMb, 1, 1024 * 1024);
        IdleMinutes = Math.Clamp(IdleMinutes, 1, 24 * 60);
        // 0 = alle Läufe (wie bei HistoryKeepDays 0 = nie löschen)
        ReportRunDays = Math.Clamp(ReportRunDays, 0, 3650);
        HistoryKeepDays = Math.Clamp(HistoryKeepDays, 0, 3650);
        ScheduleMonthDay = Math.Clamp(ScheduleMonthDay, 1, 28);
        BlockSize = Math.Clamp(BlockSize, 4, 32);
        if (double.IsNaN(AutoMinFragmentation) || AutoMinFragmentation < 0) AutoMinFragmentation = 0;
        if (AutoMinFragmentation > 100) AutoMinFragmentation = 100;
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

    /// <summary>Speichern; false, wenn es nicht ging (Einstellungen sind nicht kritisch, nur wer darauf aufbaut, fragt nach).</summary>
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
                // Durchschreiben: nach einem Stromausfall kurz nach dem Speichern stünde sonst eine Datei voller Nullbytes da
                using (var fs = CreateFresh(tmp))
                {
                    JsonSerializer.Serialize(fs, this, Json);
                    fs.Flush(true);
                }
                if (File.Exists(Target) && !_targetUnreadable && !_keepBackup)
                {
                    try
                    {
                        // letzte gute Fassung als Sicherung behalten: umbenennen statt kopieren, die alte Datei ist längst auf der Platte
                        File.Replace(tmp, Target, bak, ignoreMetadataErrors: true);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        // z. B. gesperrte oder schreibgeschützte Sicherung: wie früher kopieren und ersetzen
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
                    // Zieldatei fehlt oder war unlesbar: die (gute) Sicherung nicht mit der kaputten Datei überschreiben.
                    // Danach ist die Zieldatei gut, und das Original liegt als .defekt-Kopie daneben.
                    // War sie beim Laden nur länger gesperrt, fehlt die Kopie noch: jetzt nachholen, sonst geht sie verloren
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
/// Liest Enums als Namen wie <see cref="JsonStringEnumConverter"/>, wirft bei unbekannten Namen aber nicht: dann kommt ein
/// nicht definierter Wert heraus, den <see cref="AppSettings.Normalize"/> auf den Standard setzt bzw. verwirft.
/// So macht ein einzelner neuer Wert (etwa nach einem Downgrade) nicht die ganze Datei unlesbar.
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
