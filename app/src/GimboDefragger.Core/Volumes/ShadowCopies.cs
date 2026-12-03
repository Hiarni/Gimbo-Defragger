using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Volumes;

/// <summary>Schattenkopien (Wiederherstellungspunkte, Dateiversionen) eines Laufwerks.</summary>
public sealed record ShadowInfo(int Count, long UsedBytes, long MaxBytes, DateTime? Newest)
{
    public bool Any => Count > 0;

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
                        used += Convert.ToInt64(o["UsedSpace"] ?? 0UL);
                        max += Convert.ToInt64(o["MaxSpace"] ?? 0UL);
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
}
