using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>Entscheidet, was "Pflegen" bzw. die Automatik mit einem Laufwerk tut.</summary>
public static class AutoPlan
{
    /// <summary>
    /// SSD: TRIM (falls unterstützt und gewünscht). HDD: Optimieren ab der eingestellten Fragmentierung oder bei stark
    /// zersplittertem freiem Platz. null = nichts nötig.
    /// effective: die für diesen Lauf wirksamen Einstellungen (<see cref="AppSettings.ForDrive"/> mit Laufwerksregel und
    /// schonendem Modus). Schließt der Lauf dort keine Lücken, zählt zersplitterter freier Platz nicht: sonst würde jede
    /// Automatik erneut einen Lauf starten, der an den Lücken nichts ändert.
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

    /// <summary>Gehört das Laufwerk zur Automatik (leere Liste = alle)?</summary>
    public static bool Includes(AppSettings s, string letter) =>
        s.AutoDrives.Count == 0 || s.AutoDrives.Any(d => d.TrimEnd('\\').Equals(letter.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
}
