using GimboDefragger.App.Controls;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App.Services;

public enum TrayPhase
{
    Ready,
    Running,
    Paused,
}

/// <summary>Laufwerk in der Karte „Bereit“: Fragmentierung (null = unbekannt) und Ton des Urteils.</summary>
public sealed record TrayDrive(string Name, double? Fragmentation, UiTone Tone);

public sealed record TraySlot(string Drive, string Job, double Percent, bool Indeterminate, string Fps, double EtaSeconds)
{
    public string PercentText => Indeterminate ? "" : Math.Floor(Math.Clamp(Percent, 0, 100)).ToString("0", L.Culture) + "\u00A0%";

    public string Detail
    {
        get
        {
            var parts = new List<string>();
            if (Fps.Length > 0) parts.Add(Fps);
            if (EtaSeconds > 0 && !double.IsNaN(EtaSeconds)) parts.Add(L.T("noch ", "") + Fmt.Time(EtaSeconds) + L.T("", " left"));
            return string.Join(" · ", parts);
        }
    }
}

public sealed record RunCounts(int Compressed, int Ok, int Skipped, int Errors, string Gain)
{
    public bool Any => Compressed + Ok + Skipped + Errors > 0;
    public bool HasGain => Gain.Length > 0;
}

/// <summary>Reine Daten, damit Karte, Menü und Screenshot-Modus ohne laufenden Lauf (und ohne echte Einstellungen) gezeigt werden können.</summary>
public sealed record TrayState
{
    public TrayPhase Phase { get; init; }
    public string Stage { get; init; } = "";
    public bool AutoPaused { get; init; }

    /// <summary>Wegen Akkubetrieb pausiert: geht am Netz von selbst weiter (hat Vorrang vor <see cref="AutoPaused"/>).</summary>
    public bool BatteryPaused { get; init; }
    public double ListPercent { get; init; }

    /// <summary>Ganze Prozent für Karte, Menü und Tooltip (auch bei ungültigem Wert).</summary>
    public string PercentText => Math.Floor(double.IsNaN(ListPercent) ? 0 : Math.Clamp(ListPercent, 0, 100)).ToString("0", L.Culture);
    public int Done { get; init; }
    public int Total { get; init; }
    public double? RemainingSeconds { get; init; }
    public IReadOnlyList<TraySlot> Slots { get; init; } = [];

    /// <summary>Alle Laufwerke, nur wenn nichts läuft.</summary>
    public IReadOnlyList<TrayDrive> Drives { get; init; } = [];

    public string Status { get; init; } = "";
    public string LastRun { get; init; } = "";
    public string Update { get; init; } = "";

    public bool CanStart { get; init; }
    public bool CanPause { get; init; }

    /// <summary>Der Menüpunkt setzt fort statt zu pausieren (wie „Alle fortsetzen“ im Fenster).</summary>
    public bool PauseIsResume { get; init; }
    public bool CanCancel { get; init; }

    /// <summary>Beim Öffnen des Menüs wartete eine Danach-Aktion: die Wahl gilt nur ihr, auch wenn sie inzwischen endete.</summary>
    public bool AfterWaiting { get; init; }
    public bool PauseOnUse { get; init; }
    public AfterRunAction AfterRun { get; init; }

    public bool Active => Phase is not TrayPhase.Ready;

    public string PhaseText => Phase switch
    {
        TrayPhase.Paused => BatteryPaused ? L.T("Pausiert · Akkubetrieb", "Paused · on battery")
            : AutoPaused ? L.T("Pausiert · PC in Benutzung", "Paused · PC in use") : L.T("Pausiert", "Paused"),
        TrayPhase.Running => Stage.Length > 0 ? Stage : L.T("Läuft", "Running"),
        _ => L.T("Bereit", "Ready"),
    };

    public string FilesText
    {
        get
        {
            var files = L.T($"{N(Done)} von {N(Total)} {(Total == 1 ? "Laufwerk" : "Laufwerken")}", $"{N(Done)} of {N(Total)} {(Total == 1 ? "drive" : "drives")}");
            if (Total <= 0) files = L.T($"{N(Done)} erledigt", $"{N(Done)} done");
            return files;
        }
    }

    /// <summary>Wartende (Partitionen derselben Platte laufen nacheinander) zählen nicht mit.</summary>
    public string BusyText => Slots.Count(s => !s.Indeterminate) is > 1 and var n ? L.T($"{n} gleichzeitig", $"{n} at once") : "";

    public string RemainingText(DateTime now)
    {
        if (RemainingSeconds is not { } left || left <= 0 || double.IsNaN(left) || Phase == TrayPhase.Paused) return "";
        // Riesige Werte (Schätzung ganz am Anfang) ließen AddSeconds werfen: auf 99 Tage begrenzen.
        left = Math.Min(left, 99 * 24 * 3600d);
        var end = now.AddSeconds(left);
        var at = Fmt.EndAt(now, end);
        return L.T($"noch ca. {Fmt.Time(left)} · fertig gegen {at}", $"about {Fmt.Time(left)} left · done around {at}");
    }

    public string MenuStatus => Phase switch
    {
        TrayPhase.Ready => L.T("Bereit", "Ready"),
        TrayPhase.Paused => L.T($"Pausiert · {N(Done)} / {N(Total)}", $"Paused · {N(Done)} / {N(Total)}"),
        _ => (Stage.Length > 0 ? Stage : L.T("Läuft", "Running")) + $" · {N(Done)} / {N(Total)}",
    };

    private static string N(int n) => n.ToString("N0", Fmt.De);
}

/// <summary>Was Karte und Menü am Infobereich brauchen: echte Daten vom Programm, Beispieldaten im Screenshot-Modus.</summary>
public interface ITrayHost
{
    TrayState State();
    void Open();
    void Start();
    void PauseResume();
    void Cancel();
    void SetPauseOnUse(bool on);
    /// <summary>forRun: das Menü wurde während eines Durchgangs geöffnet (ist er inzwischen vorbei, gilt die Wahl nicht).</summary>
    void SetAfterRun(AfterRunAction action, bool forRun);
    void OpenTargetFolder();
    void OpenLog();
    void Exit();
}

