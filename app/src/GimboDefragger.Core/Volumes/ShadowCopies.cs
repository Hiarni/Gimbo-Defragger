using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Volumes;

/// <summary>Schattenkopien (Wiederherstellungspunkte, Dateiversionen) eines Laufwerks.</summary>
public sealed record ShadowInfo(int Count, long UsedBytes, long MaxBytes, DateTime? Newest)
{
    public bool Any => Count > 0;

    /// <summary>Platz, den die Schattenkopien noch wachsen dürfen, bevor Windows alte Punkte löscht (null = ohne Grenze oder unbekannt).</summary>
    public long? Room => MaxBytes is > 0 and < long.MaxValue ? Math.Max(0, MaxBytes - UsedBytes) : null;

    /// <summary>„+3,2 GB für Wiederherstellungspunkte (jetzt 7,2 GB)“ und gelöschte Punkte, verglichen mit dem Stand davor.</summary>
    public string? GrowthSince(ShadowInfo? before)
    {
        if (before == null) return null;
        long grown = UsedBytes - before.UsedBytes;
        int lost = before.Count - Count;
        var parts = new List<string>();
        if (grown >= 64L << 20)
            parts.Add(L.T($"Wiederherstellungspunkte +{Fmt.Bytes(grown)} (jetzt {Fmt.Bytes(UsedBytes)})", $"restore points +{Fmt.Bytes(grown)} (now {Fmt.Bytes(UsedBytes)})"));
        // Hat Windows Punkte gelöscht, ist der Speicher netto kaum gewachsen, weil der Lauf alte Punkte verdrängt hat: nicht „kaum gewachsen“
        else if (lost > 0)
        {
            if (Room != null)
                parts.Add(L.T($"Wiederherstellungspunkte am Limit ({Fmt.Bytes(MaxBytes)})", $"restore points at their limit ({Fmt.Bytes(MaxBytes)})"));
        }
        else if (before.Any)
            parts.Add(L.T("Wiederherstellungspunkte kaum gewachsen", "restore points barely grew"));
        if (lost > 0)
            parts.Add(L.T($"Windows hat {lost} {(lost == 1 ? "älteren Punkt" : "ältere Punkte")} gelöscht", $"Windows deleted {lost} older {(lost == 1 ? "point" : "points")}"));
        return parts.Count > 0 ? string.Join(" · ", parts) : null;
    }

    /// <summary>"3 Wiederherstellungspunkte · 4,2 GB"</summary>
    public string Text => L.T($"{Count} {(Count == 1 ? "Wiederherstellungspunkt" : "Wiederherstellungspunkte")}",
                              $"{Count} {(Count == 1 ? "restore point" : "restore points")}")
                          + (UsedBytes > 0 ? " · " + Fmt.Bytes(UsedBytes) : "");

    /// <summary>Warum Gimbo dort schonend arbeitet.</summary>
    public static string Why => L.T(
        "Jedes Verschieben vergrößert die Schattenkopien von Windows. Wird ihr Speicher knapp, löscht Windows ältere Wiederherstellungspunkte.",
        "Every move makes the Windows shadow copies grow. When their storage runs short, Windows deletes older restore points.");
}

public static class ShadowCopies
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetVolumeNameForVolumeMountPointW(string mountPoint, StringBuilder name, int size);

    /// <summary>Volume-GUID-Pfad wie "\\?\Volume{…}\" oder null.</summary>
    public static string? VolumeGuid(string root)
    {
        var sb = new StringBuilder(64);
        string r = root.EndsWith('\\') ? root : root + "\\";
        return GetVolumeNameForVolumeMountPointW(r, sb, sb.Capacity) ? sb.ToString() : null;
    }

    /// <summary>Schattenkopien des Laufwerks (null, wenn nicht feststellbar, z. B. ohne Administratorrechte).</summary>
    public static ShadowInfo? Query(string root)
    {
        var guid = VolumeGuid(root);
        if (guid == null) return null;
        try
        {
            int count = 0;
            DateTime? newest = null;
            using (var s = new ManagementObjectSearcher(@"root\cimv2", "SELECT VolumeName, InstallDate FROM Win32_ShadowCopy"))
            {
                s.Options.Timeout = TimeSpan.FromSeconds(15);
                foreach (ManagementObject o in s.Get())
                {
                    using (o)
                    {
                        if (!string.Equals(o["VolumeName"] as string, guid, StringComparison.OrdinalIgnoreCase)) continue;
                        count++;
                        if (o["InstallDate"] is string d)
                        {
                            try
                            {
                                var t = ManagementDateTimeConverter.ToDateTime(d);
                                if (newest == null || t > newest) newest = t;
                            }
                            catch (FormatException) { }
                        }
                    }
                }
            }
            long used = 0, max = 0;
            using (var s = new ManagementObjectSearcher(@"root\cimv2", "SELECT Volume, UsedSpace, MaxSpace FROM Win32_ShadowStorage"))
            {
                s.Options.Timeout = TimeSpan.FromSeconds(15);
                int a = guid.IndexOf('{'), b = guid.IndexOf('}');
                string id = a >= 0 && b > a ? guid[a..(b + 1)] : guid;
                foreach (ManagementObject o in s.Get())
                {
                    using (o)
                    {
                        // Volume ist ein Verweis wie Win32_Volume.DeviceID="\\\\?\\Volume{…}\\"
                        string v = o["Volume"]?.ToString() ?? "";
                        if (!v.Contains(id, StringComparison.OrdinalIgnoreCase)) continue;
                        used = Add(used, o["UsedSpace"]);
                        max = Add(max, o["MaxSpace"]); // „UNBOUNDED“ ist ulong.MaxValue
                    }
                }
            }
            return new ShadowInfo(count, used, max, newest);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>WMI liefert ulong; „ohne Grenze“ ist ulong.MaxValue und darf nicht überlaufen.</summary>
    private static long Add(long sum, object? value)
    {
        ulong v = value switch { ulong u => u, null => 0, _ => Convert.ToUInt64(value) };
        if (v >= long.MaxValue || sum == long.MaxValue) return long.MaxValue;
        return sum > long.MaxValue - (long)v ? long.MaxValue : sum + (long)v;
    }

    /// <summary>
    /// Wie viel ein Lauf neu schreibt, also wie stark die Wiederherstellungspunkte etwa wachsen. Der Grundwert richtet sich nach
    /// dem Auftrag: Defragmentieren und Optimieren zählen, was zersplittert ist und verschoben werden darf (auf SSDs nur stark
    /// zersplitterte Dateien wie die Engine; beim Optimieren auf HDDs kommt
    /// Umsortieren noch dazu: mindestens). Lücken schließen zählt die unfragmentierten Dateien hinter der ersten Lücke,
    /// Startdateien nach vorn die Startdateien; beides ist eine obere Grenze (höchstens).
    /// </summary>
    public static (long Bytes, GrowthBound Bound) Estimate(VolumeModel m, AppSettings eff, JobKind job)
    {
        long clusters;
        GrowthBound bound;
        lock (m.Sync)
        {
            switch (job)
            {
                case JobKind.Consolidate:
                    {
                        // wie DefragEngine.Consolidate: nur unfragmentierte, verschiebbare Dateien, und nur was hinter einer Lücke liegt
                        long firstGap = m.Free.GapAtOrAfter(0)?.Lcn ?? long.MaxValue;
                        clusters = m.Files.Where(f => f.Movable && f.Fragments == 1 && f.FirstLcn > firstGap).Sum(f => f.Clusters);
                        bound = GrowthBound.AtMost;
                        break;
                    }
                case JobKind.BootOptimize:
                    clusters = m.Files.Where(f => f.Movable && (f.Flags & FileFlags.Boot) != 0).Sum(f => f.Clusters);
                    bound = GrowthBound.AtMost;
                    break;
                default:
                    {
                        bool ssd = m.Info.Media == MediaKind.Ssd;
                        // wie DefragEngine: auf SSDs fügen Defragmentieren und Optimieren nur stark zersplitterte Dateien
                        // zusammen, Optimieren sortiert dort nichts um (also kein „mindestens“)
                        int min = ssd && job is JobKind.Defragment or JobKind.Optimize ? Math.Max(2, eff.SsdMinFragments) : 2;
                        clusters = m.Files.Where(f => f.Fragments >= min && f.Movable).Sum(f => f.Clusters);
                        bool more = job == JobKind.Optimize && !ssd
                            && (eff.HddLargeToEnd || eff.HddConsolidate || eff.HddBootFilesFront || eff.FastFolders.Count > 0);
                        bound = more ? GrowthBound.AtLeast : GrowthBound.About;
                        break;
                    }
            }
        }
        return (clusters * m.Info.ClusterSize, bound);
    }

    /// <summary>Wie <see cref="Estimate"/>; AtLeast = mehr ist möglich („mindestens“), sonst „etwa“ bzw. obere Grenze.</summary>
    public static (long Bytes, bool AtLeast) EstimateGrowth(VolumeModel m, AppSettings eff, JobKind job)
    {
        var (bytes, bound) = Estimate(m, eff, job);
        return (bytes, bound == GrowthBound.AtLeast);
    }
}

/// <summary>Wie eine Schätzung des Wachstums zu lesen ist.</summary>
public enum GrowthBound
{
    /// <summary>etwa</summary>
    About,
    /// <summary>mindestens (Umsortieren kommt dazu)</summary>
    AtLeast,
    /// <summary>höchstens bzw. bis zu (obere Grenze)</summary>
    AtMost,
}
