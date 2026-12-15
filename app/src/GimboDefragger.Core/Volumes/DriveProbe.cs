using System.Runtime.InteropServices;
using GimboDefragger.Core.Model;
using Microsoft.Win32.SafeHandles;

namespace GimboDefragger.Core.Volumes;

/// <summary>Findet die Laufwerke und erkennt HDD/SSD, Anschluss, Modell und TRIM (geht auch ohne Administratorrechte).</summary>
public static unsafe class DriveProbe
{
    public static List<VolumeInfo> ListDrives()
    {
        var list = new List<VolumeInfo>();
        // dasselbe Volume unter mehreren Buchstaben nur einmal (sonst liefen zwei Läufe gleichzeitig darauf)
        var volumes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (d.DriveType is not (DriveType.Fixed or DriveType.Removable) || !d.IsReady) continue;
                string root = d.RootDirectory.FullName;
                // SUBST-Laufwerk: nur ein Ordner eines anderen Laufwerks, kein eigenes Volume
                if (IsSubst(root)) continue;
                if (ShadowCopies.VolumeGuid(root) is { } guid && !volumes.Add(guid)) continue;
                list.Add(Probe(root, d.DriveType == DriveType.Removable));
            }
            catch
            {
                // Laufwerk nicht lesbar (z. B. gesperrt durch BitLocker): weglassen
            }
        }
        return list;
    }

    /// <summary>Mit „subst“ angelegt? Dann zeigt der Buchstabe auf einen Ordner (Ziel beginnt mit \??\), nicht auf ein Volume.</summary>
    private static bool IsSubst(string root)
    {
        char* buf = stackalloc char[1024];
        int n = Native.QueryDosDeviceW(root[..2], buf, 1024);
        return n > 4 && IsSubstTarget(new string(buf, 0, n));
    }

    internal static bool IsSubstTarget(string target) => target.StartsWith(@"\??\", StringComparison.Ordinal);

    public static VolumeInfo Probe(string root, bool removable = false)
    {
        root = root.EndsWith('\\') ? root : root + "\\";
        string label = "", fs = "";
        uint flags = 0;
        char* name = stackalloc char[261];
        char* fsName = stackalloc char[261];
        if (Native.GetVolumeInformationW(root, name, 261, out _, out _, out flags, fsName, 261))
        {
            label = new string(name);
            fs = new string(fsName);
        }
        long clusterSize = 4096, totalClusters = 0;
        if (Native.GetDiskFreeSpaceW(root, out uint spc, out uint bps, out _, out uint tc))
        {
            clusterSize = (long)spc * bps;
            totalClusters = tc;
        }
        long totalBytes = 0, freeBytes = 0;
        if (Native.GetDiskFreeSpaceExW(root, out _, out ulong total, out ulong free))
        {
            totalBytes = (long)total;
            freeBytes = (long)free;
            if (clusterSize > 0) totalClusters = totalBytes / clusterSize;
        }

        var media = MediaKind.Unknown;
        string bus = "", model = "";
        bool trim = false;
        int diskNo = -1;
        try
        {
            using var vol = Native.CreateFileW(@"\\.\" + root[..2], 0, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
            if (!vol.IsInvalid)
            {
                int disk = DiskNumber(vol);
                diskNo = disk;
                if (disk >= 0)
                {
                    using var dev = Native.CreateFileW(@"\\.\PhysicalDrive" + disk, 0, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                    if (!dev.IsInvalid)
                    {
                        (bus, model) = Describe(dev);
                        var seek = SeekPenalty(dev);
                        trim = Trim(dev);
                        media = seek switch
                        {
                            true => MediaKind.Hdd,
                            false => MediaKind.Ssd,
                            _ => bus == "NVMe" ? MediaKind.Ssd : MediaKind.Unknown,
                        };
                    }
                }
            }
        }
        catch
        {
            // ohne Angaben weiter
        }

        string sys = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        return new VolumeInfo
        {
            Root = root,
            Label = label,
            FileSystem = fs,
            ClusterSize = clusterSize,
            TotalClusters = totalClusters,
            TotalBytes = totalBytes,
            FreeBytes = freeBytes,
            Media = media,
            Bus = bus,
            Model = model,
            Trim = trim,
            Removable = removable || bus == "USB",
            ReadOnly = (flags & 0x80000) != 0, // FILE_READ_ONLY_VOLUME
            VolumeId = ShadowCopies.VolumeGuid(root) ?? "",
            IsSystem = sys.StartsWith(root, StringComparison.OrdinalIgnoreCase),
            DiskNumber = diskNo,
        };
    }

    private static int DiskNumber(SafeFileHandle vol)
    {
        byte* buf = stackalloc byte[256];
        // über mehrere Platten verteilte Volumes: die erste Platte zählt (MORE_DATA liefert sie trotzdem)
        if (!Native.DeviceIoControl(vol, Native.IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS, null, 0, buf, 256, out _, IntPtr.Zero)
            && Marshal.GetLastWin32Error() != Native.ERROR_MORE_DATA) return -1;
        int count = *(int*)buf;
        return count >= 1 ? *(int*)(buf + 8) : -1;
    }

    private static bool? SeekPenalty(SafeFileHandle dev)
    {
        int* q = stackalloc int[3];
        q[0] = 7; // StorageDeviceSeekPenaltyProperty
        q[1] = 0; // PropertyStandardQuery
        q[2] = 0;
        byte* outBuf = stackalloc byte[16];
        if (!Native.DeviceIoControl(dev, Native.IOCTL_STORAGE_QUERY_PROPERTY, q, 12, outBuf, 16, out int ret, IntPtr.Zero) || ret < 9) return null;
        return outBuf[8] != 0;
    }

    private static bool Trim(SafeFileHandle dev)
    {
        int* q = stackalloc int[3];
        q[0] = 8; // StorageDeviceTrimProperty
        byte* outBuf = stackalloc byte[16];
        if (!Native.DeviceIoControl(dev, Native.IOCTL_STORAGE_QUERY_PROPERTY, q, 12, outBuf, 16, out int ret, IntPtr.Zero) || ret < 9) return false;
        return outBuf[8] != 0;
    }

    private static (string Bus, string Model) Describe(SafeFileHandle dev)
    {
        int* q = stackalloc int[3];
        q[0] = 0; // StorageDeviceProperty
        const int size = 1024;
        byte* b = stackalloc byte[size];
        if (!Native.DeviceIoControl(dev, Native.IOCTL_STORAGE_QUERY_PROPERTY, q, 12, b, size, out int ret, IntPtr.Zero) || ret < 36) return ("", "");
        string Str(int offset) => offset > 0 && offset < ret ? (Marshal.PtrToStringAnsi((IntPtr)(b + offset)) ?? "").Trim() : "";
        string vendor = Str(*(int*)(b + 12));
        string product = Str(*(int*)(b + 16));
        int busType = *(int*)(b + 28);
        string bus = busType switch
        {
            1 => "SCSI",
            3 => "ATA",
            7 => "USB",
            8 => "RAID",
            10 => "SAS",
            11 => "SATA",
            12 => "SD",
            13 => "MMC",
            14 or 15 => L("Virtuell", "Virtual"),
            16 => "Storage Spaces",
            17 => "NVMe",
            _ => "",
        };
        string model = string.Join(' ', new[] { vendor, product }.Where(s => s.Length > 0));
        return (bus, model);
    }

    private static string L(string de, string en) => Util.L.T(de, en);
}
