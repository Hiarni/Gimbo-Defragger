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

public enum ScheduleFrequency
{
    Daily,
    Weekly,
    Monthly,
}

/// <summary>Ergebnis der letzten Analyse eines Laufwerks. <see cref="TotalBytes"/> erkennt, ob unter dem Buchstaben noch dasselbe Laufwerk steckt.</summary>
public sealed record KnownDrive(double Fragmentation, DateTime Time, long TotalBytes);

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

    /// <summary>Priorität des Programms: 0 niedrig, 1 unter normal, 2 normal, 3 höher als normal.</summary>
    public int ProcessPriority { get; set; } = 1;

    /// <summary>Auch manuelle Läufe schonend im Hintergrund (Windows-Hintergrundmodus für Ein-/Ausgabe).</summary>
    public bool BackgroundPriorityManual { get; set; }

    /// <summary>Vor der Boot-Optimierung Windows das Start-Layout neu erstellen lassen.</summary>
    public bool RefreshBootLayout { get; set; } = true;

    // ---------------- Sicherheit ----------------

    /// <summary>Vor dem Optimieren auf SMART-Warnungen prüfen und nachfragen.</summary>
    public bool CheckHealthFirst { get; set; } = true;

    // ---------------- Berichte ----------------

    /// <summary>Nach jedem Lauf einen Laufwerksbericht speichern.</summary>
    public bool ReportAutoSave { get; set; }

    /// <summary>Erstellte Berichte gleich im Browser öffnen.</summary>
    public bool ReportOpenAfter { get; set; } = true;

    /// <summary>Ordner für Berichte; leer = Dokumente\Gimbo Defragger\Berichte.</summary>
    public string? ReportFolder { get; set; }

    /// <summary>Zeitraum des Laufberichts in Tagen (0 = alle).</summary>
    public int ReportRunDays { get; set; } = 30;

    /// <summary>Verlauf der Läufe und der Fragmentierung nach so vielen Tagen von selbst löschen (0 = nie).</summary>
    public int HistoryKeepDays { get; set; }

    // ---------------- Update ----------------

    public bool UpdateCheck { get; set; } = true;

    public bool AutoUpdate { get; set; }

    public DateTime LastUpdateCheck { get; set; }

    public string? SkippedVersion { get; set; }

    /// <summary>Bei Installation über winget einmal den Startmenü-Eintrag angelegt (danach nicht erneut, falls er gelöscht wurde).</summary>
    public bool WingetShortcutCreated { get; set; }

    /// <summary>Kantenlänge eines Kästchens der Karte in Pixeln.</summary>
    public int BlockSize { get; set; } = 10;

    /// <summary>Aussehen der Kästchen (0 klassisch, 1 flach, 2 weich, 3 Füllstand, 4 Punkte).</summary>
    public int MapStyle { get; set; } = 1;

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

    /// <summary>Warnen, wenn SMART-Zähler (Sektoren, Fehler, Hitze) seit dem letzten Mal gestiegen sind.</summary>
    public bool HealthTrendWarnings { get; set; } = true;

    /// <summary>Eintrag „Mit Gimbo defragmentieren“ im Kontextmenü des Explorers.</summary>
    public bool ExplorerMenu { get; set; }

    /// <summary>Unterbrochene Läufe (Herunterfahren, Neustart, Absturz) beim nächsten Start fortsetzen.</summary>
    public bool ResumeAfterRestart { get; set; } = true;

    /// <summary>Läufe, die gerade laufen; bleiben stehen, wenn das Programm mittendrin endet.</summary>
    public List<PendingRun> Pending { get; set; } = new();

    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    public double WindowWidth { get; set; } = 1320;
    public double WindowHeight { get; set; } = 860;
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

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GimboDefragger");

    public static string FilePath => Path.Combine(Folder, "settings.json");

    /// <summary>Für Tests und Screenshots: anderer Speicherort.</summary>
    public static string? OverridePath { get; set; }

    private static string Target => OverridePath ?? FilePath;

    /// <summary>Die Datei war da, ließ sich aber nicht lesen (auch die Sicherung nicht): dann nichts an Windows-Aufgaben ändern.</summary>
    [JsonIgnore]
    public bool LoadFailed { get; private set; }

    public static AppSettings Load()
    {
        foreach (var file in new[] { Target, Target + ".bak" })
        {
            try
            {
                if (File.Exists(file) && JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file), Json) is { } s)
                {
                    s.Normalize();
                    return s;
                }
            }
            catch
            {
                // kaputte Datei: die Sicherung versuchen
            }
        }
        return new AppSettings { LoadFailed = File.Exists(Target) };
    }

    /// <summary>Unsinnige Werte (Handeingabe, alte Versionen) auf einen gültigen Bereich bringen.</summary>
    public void Normalize()
    {
        LargeFileMb = Math.Clamp(LargeFileMb, 1, 1024 * 1024);
        ColdDays = Math.Clamp(ColdDays, 1, 3650);
        SsdMinFragments = Math.Clamp(SsdMinFragments, 2, 100_000);
        ConsolidateMoveMaxMb = Math.Clamp(ConsolidateMoveMaxMb, 1, 1024 * 1024);
        IdleMinutes = Math.Clamp(IdleMinutes, 1, 24 * 60);
        ReportRunDays = Math.Clamp(ReportRunDays, 1, 3650);
        HistoryKeepDays = Math.Clamp(HistoryKeepDays, 0, 3650);
        ScheduleMonthDay = Math.Clamp(ScheduleMonthDay, 1, 28);
        BlockSize = Math.Clamp(BlockSize, 4, 32);
        if (double.IsNaN(AutoMinFragmentation) || AutoMinFragmentation < 0) AutoMinFragmentation = 0;
        if (AutoMinFragmentation > 100) AutoMinFragmentation = 100;
    }

    public void Save()
    {
        Normalize();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Target)!);
            string tmp = Target + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
            // letzte gute Fassung als Sicherung behalten
            if (File.Exists(Target)) File.Copy(Target, Target + ".bak", true);
            File.Move(tmp, Target, true);
            LoadFailed = false;
        }
        catch
        {
            // Einstellungen sind nicht kritisch
        }
    }
}
