using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>Entscheidet, was "Pflegen" bzw. die Automatik mit einem Laufwerk tut.</summary>
public static class AutoPlan
{
    public static readonly TimeSpan HeatRetryDelay = TimeSpan.FromMinutes(45), HeatRetryLimit = TimeSpan.FromHours(6);

    /// <summary>Wegen Hitze verschobene Pflege: nächster Versuch und Frist (ab der ersten Verschiebung); null = aufgeben, bis zum nächsten Termin.</summary>
    public static (DateTime At, DateTime Until)? HeatRetry(DateTime now, DateTime? until)
    {
        var end = until ?? now + HeatRetryLimit;
        if (now >= end) return null;
        var at = now + HeatRetryDelay;
        return (at < end ? at : end, end);
    }

    /// <summary>
    /// SSD: TRIM, HDD: Optimieren ab eingestellter Fragmentierung oder bei stark zersplittertem freiem Platz; null = nichts nötig.
    /// effective (<see cref="AppSettings.ForDrive"/>): schließt der Lauf keine Lücken, zählt freier Platz nicht, sonst startet die Automatik endlos Läufe ohne Wirkung.
    /// </summary>
    public static JobKind? Choose(VolumeInfo info, VolumeStats? stats, AppSettings s, AppSettings? effective = null)
    {
        if (!info.Supported) return null;
        if (info.Media == MediaKind.Ssd) return s.AutoTrimSsd && info.Trim ? JobKind.Retrim : null;
        if (stats == null) return JobKind.Optimize;
        // nur, was ein Lauf auch verbessern kann (Ausgeschlossenes, Gesperrtes und Komprimiertes bleibt sonst ewig „fragmentiert“)
        bool fragmented = stats.ActionableFragmentation * 100 >= s.AutoMinFragmentation;
        bool scatteredFree = (effective ?? s).HddConsolidate && stats.FreeSpaceFragmentation > 0.5 && stats.FreeGaps > 200;
        return fragmented || scatteredFree ? JobKind.Optimize : null;
    }

    /// <summary>Grund für <see cref="JobKind.Optimize"/> einer HDD, wenn nicht die Fragmentierung, sondern zersplitterter freier Platz es auslöst; sonst null.</summary>
    public static string? Reason(VolumeInfo info, VolumeStats? stats, AppSettings s, AppSettings? effective = null)
    {
        if (!info.Supported || info.Media == MediaKind.Ssd || stats == null) return null;
        if (stats.ActionableFragmentation * 100 >= s.AutoMinFragmentation) return null;
        if (Choose(info, stats, s, effective) != JobKind.Optimize) return null;
        return Util.L.T($"freier Platz zersplittert ({stats.FreeGaps:N0} Lücken)", $"free space scattered ({stats.FreeGaps:N0} gaps)");
    }

    /// <summary>
    /// Zu speichernde Liste aus den Haken der Seite Zeitplan; leer = „alle“ (Wechseldatenträger gehören dort nicht dazu), null = keins
    /// gewählt (nicht speichern, leer hieße „alle“).
    /// </summary>
    public static List<string>? Chosen(IReadOnlyList<(string Letter, bool On, bool Removable)> choices, IEnumerable<string> before)
    {
        var on = choices.Where(c => c.On).Select(c => c.Letter).ToList();
        // gerade nicht angeschlossene, ausdrücklich gewählte Laufwerke (z. B. USB-Platte) behalten, sonst fielen sie still heraus
        var missing = before.Where(l => !choices.Any(c => c.Letter.TrimEnd('\\').Equals(l.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))).ToList();
        if (on.Count + missing.Count == 0) return null;
        // ein angehakter Wechseldatenträger braucht die ausdrückliche Liste, sonst fiele er still heraus
        bool all = missing.Count == 0 && choices.All(c => c.On != c.Removable);
        return all ? [] : [.. on, .. missing];
    }

    /// <summary>Leere Liste = alle Laufwerke.</summary>
    public static bool Includes(AppSettings s, string letter) =>
        s.AutoDrives.Count == 0 || s.AutoDrives.Any(d => d.TrimEnd('\\').Equals(letter.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
}
