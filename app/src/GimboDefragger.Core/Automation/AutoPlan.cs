using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>Entscheidet, was "Pflegen" bzw. die Automatik mit einem Laufwerk tut.</summary>
public static class AutoPlan
{
    /// <summary>SSD: TRIM (falls unterstützt und gewünscht). HDD: Optimieren ab der eingestellten Fragmentierung oder bei stark zersplittertem freiem Platz. null = nichts nötig.</summary>
    public static JobKind? Choose(VolumeInfo info, VolumeStats? stats, AppSettings s)
    {
        if (!info.Supported) return null;
        if (info.Media == MediaKind.Ssd) return s.AutoTrimSsd && info.Trim ? JobKind.Retrim : null;
        if (stats == null) return JobKind.Optimize;
        bool fragmented = stats.Fragmentation * 100 >= s.AutoMinFragmentation;
        bool scatteredFree = stats.FreeSpaceFragmentation > 0.5 && stats.FreeGaps > 200;
        return fragmented || scatteredFree ? JobKind.Optimize : null;
    }

    /// <summary>Gehört das Laufwerk zur Automatik (leere Liste = alle)?</summary>
    public static bool Includes(AppSettings s, string letter) =>
        s.AutoDrives.Count == 0 || s.AutoDrives.Any(d => d.TrimEnd('\\').Equals(letter.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
}
