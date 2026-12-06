using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using GimboDefragger.Core.Model;
using Microsoft.Win32.SafeHandles;

namespace GimboDefragger.Core.Volumes;

/// <summary>
/// Echtes Laufwerk über die Defragmentierungs-Schnittstelle von Windows. Verschoben wird ausschließlich mit
/// FSCTL_MOVE_FILE: Das Dateisystem kopiert die Cluster selbst und schaltet erst danach um, die Daten bleiben
/// auch bei Stromausfall gültig. Eingelesen wird bei NTFS direkt aus der MFT (sehr schnell), sonst über die Ordner.
/// </summary>
public sealed unsafe class WindowsVolume : IVolume
{
    private readonly SafeFileHandle _volume;
    private Native.NTFS_VOLUME_DATA _ntfs;
    private readonly bool _hasNtfsData;
    private readonly List<LcnRange> _refused = new();

    public WindowsVolume(VolumeInfo info)
    {
        Native.EnablePrivileges("SeManageVolumePrivilege", "SeBackupPrivilege", "SeRestorePrivilege");
        _volume = Native.OpenVolume(info.Letter, Native.GENERIC_READ);
        if (info.IsNtfs)
        {
            Native.NTFS_VOLUME_DATA d;
            if (Native.DeviceIoControl(_volume, Native.FSCTL_GET_NTFS_VOLUME_DATA, null, 0, &d, sizeof(Native.NTFS_VOLUME_DATA), out _, IntPtr.Zero))
            {
                _ntfs = d;
                _hasNtfsData = true;
                info = info with
                {
                    ClusterSize = d.BytesPerCluster,
                    TotalClusters = d.TotalClusters,
                    MftStartLcn = d.MftStartLcn,
                    MftZoneStart = d.MftZoneStart,
                    MftZoneEnd = d.MftZoneEnd,
                    BytesPerRecord = d.BytesPerFileRecordSegment,
                };
            }
        }
        Info = info;
    }

    public VolumeInfo Info { get; }

    /// <summary>Hinweis, falls die MFT nicht gelesen werden konnte und über die Ordner eingelesen wurde.</summary>
    public string? ScanNote { get; private set; }

    private LcnRange MftZone => _hasNtfsData && _ntfs.MftZoneEnd > _ntfs.MftZoneStart
        ? new LcnRange(_ntfs.MftZoneStart, _ntfs.MftZoneEnd - _ntfs.MftZoneStart)
        : default;

    // ---------------- Belegung ----------------

    public ClusterBitmap ReadBitmap(CancellationToken ct)
    {
        long total = Info.TotalClusters;
        var words = new ulong[(total + 63) / 64];
        var bytes = MemoryMarshal.AsBytes(words.AsSpan());
        const int outSize = 8 * 1024 * 1024;
        byte* buf = (byte*)NativeMemory.Alloc(outSize + 16);
        try
        {
            long start = 0;
            while (start < total)
            {
                ct.ThrowIfCancellationRequested();
                long input = start;
                bool ok = Native.DeviceIoControl(_volume, Native.FSCTL_GET_VOLUME_BITMAP, &input, 8, buf, outSize + 16, out int ret, IntPtr.Zero);
                int err = ok ? 0 : Marshal.GetLastWin32Error();
                if (!ok && err != Native.ERROR_MORE_DATA) throw new Win32Exception(err, "FSCTL_GET_VOLUME_BITMAP");
                long got = *(long*)buf;
                long size = *(long*)(buf + 8);
                long bitsHere = Math.Min(size, (long)(ret - 16) * 8);
                if (bitsHere <= 0) break;
                long byteOfs = got / 8;
                int nBytes = (int)Math.Min((bitsHere + 7) / 8, bytes.Length - byteOfs);
                new ReadOnlySpan<byte>(buf + 16, nBytes).CopyTo(bytes.Slice((int)Math.Min(byteOfs, int.MaxValue), nBytes));
                start = got + bitsHere;
                if (ok) break;
            }
        }
        finally { NativeMemory.Free(buf); }
        return new ClusterBitmap(total, words);
    }

    public bool IsFreeNow(long lcn, long count)
    {
        if (lcn < 0 || count <= 0 || lcn + count > Info.TotalClusters) return false;
        long start = lcn & ~7L;
        long bits = lcn + count - start;
        int outSize = (int)((bits + 7) / 8) + 32;
        byte* buf = (byte*)NativeMemory.Alloc((nuint)outSize);
        try
        {
            long input = start;
            bool ok = Native.DeviceIoControl(_volume, Native.FSCTL_GET_VOLUME_BITMAP, &input, 8, buf, outSize, out int ret, IntPtr.Zero);
            int err = ok ? 0 : Marshal.GetLastWin32Error();
            // Abfrage gesperrt: NTFS prüft beim Verschieben selbst, ob das Ziel frei ist (sonst Fehler, kein Datenverlust)
            if (err is 50 or 1)
            {
                BitmapBlocked = true;
                lock (_refused) return !_refused.Any(r => r.Overlaps(lcn, count));
            }
            if (!ok && err != Native.ERROR_MORE_DATA) return false;
            long got = *(long*)buf;
            byte* bits0 = buf + 16;
            for (long c = lcn; c < lcn + count; c++)
            {
                long i = c - got;
                if (i < 0 || 16 + i / 8 >= ret) return false;
                if ((bits0[i >> 3] & (1 << (int)(i & 7))) != 0) return false;
            }
            return true;
        }
        finally { NativeMemory.Free(buf); }
    }

    // ---------------- Dateien öffnen, Lage abfragen, verschieben ----------------

    private SafeFileHandle OpenFile(FileItem f)
    {
        // Verschlüsselte Dateien (EFS) lassen sich nur mit einem Handle mit Datenzugriff verschieben; mit Sicherungsrechten
        // geht das auch ohne den Schlüssel des Besitzers. Klappt es nicht, reicht für die Lage das einfache Handle.
        if ((f.Flags & FileFlags.Encrypted) != 0 && (f.Flags & FileFlags.Mft) == 0)
        {
            var h = OpenFile(f, Native.FILE_READ_ATTRIBUTES | Native.FILE_READ_DATA | Native.SYNCHRONIZE);
            if (!h.IsInvalid) return h;
            h.Dispose();
        }
        return OpenFile(f, Native.FILE_READ_ATTRIBUTES | Native.SYNCHRONIZE);
    }

    private SafeFileHandle OpenFile(FileItem f, uint access)
    {
        uint flags = Native.FILE_FLAG_BACKUP_SEMANTICS | Native.FILE_FLAG_OPEN_REPARSE_POINT;
        if ((f.Flags & FileFlags.Mft) != 0)
            return Native.CreateFileW(@"\\?\" + Info.Root + "$Mft", access, Native.FILE_SHARE_ALL, IntPtr.Zero, Native.OPEN_EXISTING, flags, IntPtr.Zero);
        if (f.Id != 0 && Info.IsNtfs)
        {
            var desc = new Native.FILE_ID_DESCRIPTOR { dwSize = 24, Type = 0, FileId = (long)f.Id };
            return Native.OpenFileById(_volume, ref desc, access, Native.FILE_SHARE_ALL, IntPtr.Zero, flags);
        }
        string path = f.Path ?? throw new InvalidOperationException("Datei ohne Pfad");
        return Native.CreateFileW(@"\\?\" + path, access, Native.FILE_SHARE_ALL, IntPtr.Zero, Native.OPEN_EXISTING, flags, IntPtr.Zero);
    }

    public Extent[]? QueryExtents(FileItem file)
    {
        using var h = OpenFile(file);
        if (h.IsInvalid) return null;
        return Retrieve(h);
    }

    internal static Extent[]? Retrieve(SafeFileHandle h)
    {
        var list = new List<Extent>();
        int outSize = 64 * 1024;
        byte* buf = (byte*)NativeMemory.Alloc((nuint)outSize);
        try
        {
            long vcn = 0;
            while (true)
            {
                long input = vcn;
                bool ok = Native.DeviceIoControl(h, Native.FSCTL_GET_RETRIEVAL_POINTERS, &input, 8, buf, outSize, out _, IntPtr.Zero);
                int err = ok ? 0 : Marshal.GetLastWin32Error();
                if (!ok && err == Native.ERROR_HANDLE_EOF) return list.ToArray(); // leer oder resident
                if (!ok && err != Native.ERROR_MORE_DATA) return null;
                int count = *(int*)buf;
                long cur = *(long*)(buf + 8);
                long* ext = (long*)(buf + 16);
                for (int i = 0; i < count; i++)
                {
                    long next = ext[i * 2];
                    long lcn = ext[i * 2 + 1];
                    list.Add(new Extent(cur, lcn, next - cur));
                    cur = next;
                }
                if (ok || count == 0) break;
                vcn = cur;
            }
            return Model.Extents.Compact(list);
        }
        finally { NativeMemory.Free(buf); }
    }

    public MoveResult Move(FileItem file, long vcn, long lcn, long count)
    {
        using var h = OpenFile(file);
        if (h.IsInvalid)
        {
            int e = Marshal.GetLastWin32Error();
            return e is Native.ERROR_FILE_NOT_FOUND or 3 /* path not found */ or Native.ERROR_INVALID_PARAMETER ? MoveResult.Gone : MoveResult.Locked;
        }
        bool added = false;
        h.DangerousAddRef(ref added);
        try
        {
            var data = new Native.MOVE_FILE_DATA
            {
                FileHandle = h.DangerousGetHandle(),
                StartingVcn = vcn,
                StartingLcn = lcn,
                ClusterCount = (int)Math.Min(count, int.MaxValue),
            };
            if (Native.DeviceIoControl(_volume, Native.FSCTL_MOVE_FILE, &data, sizeof(Native.MOVE_FILE_DATA), null, 0, out _, IntPtr.Zero))
                return MoveResult.Ok;
            int err = Marshal.GetLastWin32Error();
            Debug.WriteLine($"MOVE_FILE {file.Name} vcn {vcn} -> {lcn} x{count}: {err}");
            if (BitmapBlocked)
            {
                if (err != Native.ERROR_ACCESS_DENIED) return MoveResult.Failed;
                // ohne Belegungs-Abfrage: abgelehntes Ziel als belegt merken (IsFreeNow meldet es danach belegt)
                lock (_refused) _refused.Add(new LcnRange(lcn, count));
                return MoveResult.TargetBusy;
            }
            if (!IsFreeNow(lcn, count)) return MoveResult.TargetBusy;
            // Ziel ist frei, trotzdem verweigert: die Datei selbst lässt sich nicht verschieben (EFS ohne Zugriff, in Benutzung …)
            return err == Native.ERROR_ACCESS_DENIED ? MoveResult.Locked : MoveResult.Failed;
        }
        finally
        {
            if (added) h.DangerousRelease();
        }
    }

    // ---------------- Einlesen ----------------

    /// <summary>Windows verweigert die Belegungs-Abfrage (z. B. Xbox-Spielefilter). Freie Ziele prüft NTFS dann beim Verschieben selbst.</summary>
    public bool BitmapBlocked { get; private set; }

    /// <summary>Auch das direkte Lesen der Platte ist gesperrt: Einlesen über die Ordner, Belegung aus den Dateien berechnet.</summary>
    public bool RawBlocked { get; private set; }

    public VolumeModel Scan(IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        ClusterBitmap? bitmap = null;
        try
        {
            bitmap = ReadBitmap(ct);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode is 50 or 1)
        {
            BitmapBlocked = true;
            if (Info.IsNtfs && _hasNtfsData)
            {
                try { bitmap = new MftScanner(this, _volume, _ntfs, Info).ReadVolumeBitmap(ct); }
                catch (OperationCanceledException) { throw; }
                catch (Exception rx)
                {
                    // gesperrt oder unlesbar: dann über die Ordner einlesen statt die ganze Analyse abzubrechen
                    RawBlocked = true;
                    if (rx is not Win32Exception { NativeErrorCode: 50 or 1 or 5 }) ScanNote = rx.Message;
                }
            }
            else
            {
                RawBlocked = true;
            }
        }
        if (bitmap != null && Info.IsNtfs && _hasNtfsData)
        {
            try
            {
                var scanner = new MftScanner(this, _volume, _ntfs, Info);
                var model = scanner.Scan(bitmap, MftZone, progress, ct);
                if (BitmapBlocked)
                {
                    model.ScanMethod = "MFT · $Bitmap";
                    model.Note = Util.L.T("Windows lässt die Belegung hier nicht direkt abfragen (z. B. Xbox-Spielefilter). Gimbo liest sie aus der MFT.",
                                          "Windows does not allow querying the allocation here directly (e.g. Xbox games filter). Gimbo reads it from the MFT.");
                }
                return model;
            }
            catch (OperationCanceledException) { throw; }
            catch (Win32Exception rx) when (rx.NativeErrorCode is 50 or 1 or 5)
            {
                RawBlocked = true;
                ScanNote = rx.Message;
            }
            catch (Exception ex)
            {
                ScanNote = ex.Message;
            }
        }
        var tree = TreeScan(bitmap, progress, ct);
        if (RawBlocked)
            tree.Note = Util.L.T("Windows sperrt hier den direkten Zugriff auf die Platte (z. B. Xbox-Spielefilter). Gimbo liest die Dateien einzeln, die Karte ist dadurch etwas ungenauer und das Einlesen dauert länger.",
                                 "Windows blocks direct disk access here (e.g. Xbox games filter). Gimbo reads the files one by one, so the map is a little less exact and reading takes longer.");
        return tree;
    }

    /// <summary>NTFS-Systemdateien, die sich (mit Sicherungsrechten) einzeln öffnen lassen.</summary>
    private static readonly string[] MetaFiles = ["$Mft", "$MftMirr", "$LogFile", "$Volume", "$AttrDef", "$Bitmap", "$Boot", "$UpCase", "$Secure:$SDS", "$Extend\\$UsnJrnl:$J"];

    /// <summary>Einlesen über die Ordner (FAT, exFAT oder wenn die MFT nicht lesbar ist). Ohne Belegung wird sie aus den Dateien berechnet.</summary>
    private VolumeModel TreeScan(ClusterBitmap? bitmap, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var files = new List<FileItem>();
        var stack = new Stack<string>();
        stack.Push(Info.Root);
        var opts = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0, RecurseSubdirectories = false, ReturnSpecialDirectories = false };
        long seen = 0;
        long usedBytes = Math.Max(1, Info.UsedBytes);
        long usedClusters = bitmap != null ? bitmap.Length - bitmap.FreeClusters : usedBytes / Math.Max(1, Info.ClusterSize);
        long found = 0;
        // Hardlinks erscheinen unter mehreren Namen, liegen aber auf denselben Clustern: nur einmal zählen
        var seenStart = new HashSet<long>();

        if (Info.IsNtfs)
        {
            foreach (var name in MetaFiles)
            {
                var f = new FileItem { Name = name, Path = Info.Root + name, Flags = name == "$Mft" ? FileFlags.Mft : FileFlags.Metafile };
                using var h = Native.CreateFileW(@"\\?\" + f.Path, Native.FILE_READ_ATTRIBUTES | Native.SYNCHRONIZE, Native.FILE_SHARE_ALL, IntPtr.Zero, Native.OPEN_EXISTING, Native.FILE_FLAG_BACKUP_SEMANTICS | Native.FILE_FLAG_OPEN_REPARSE_POINT, IntPtr.Zero);
                if (h.IsInvalid) continue;
                f.Extents = Retrieve(h) ?? [];
                f.Update();
                if (f.Clusters > 0) files.Add(f);
            }
        }

        // Gesperrtes Laufwerk früh erkennen: liefern schon die ersten Dateien keine Lage, gleich aufgeben statt alles zu durchsuchen
        if (RawBlocked && files.Count == 0)
        {
            int tried = 0, ok = 0;
            try
            {
                foreach (var path in Directory.EnumerateFiles(Info.Root, "*", new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true }))
                {
                    var probe = new FileItem { Name = Path.GetFileName(path), Path = path };
                    using (var h = OpenFile(probe))
                        if (!h.IsInvalid && Retrieve(h) is { Length: > 0 }) ok++;
                    if (++tried >= 40 || ok > 0) break;
                }
            }
            catch
            {
                // Aufzählung selbst gesperrt
            }
            if (tried > 0 && ok == 0)
                throw new Engine.VolumeBlockedException(Util.L.T(
                    "Windows erlaubt auf diesem Laufwerk keinen direkten Zugriff (z. B. Xbox-Spielefilter). Analyse und Optimierung übernimmt hier die Windows-Laufwerksoptimierung.",
                    "Windows does not allow direct access on this drive (e.g. Xbox games filter). Analysis and optimization are done by the Windows drive optimizer here."));
        }

        while (stack.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            string dir = stack.Pop();
            IEnumerable<FileSystemInfo> entries;
            try { entries = new DirectoryInfo(dir).EnumerateFileSystemInfos("*", opts); }
            catch { continue; }
            foreach (var e in entries)
            {
                FileAttributes attr;
                try { attr = e.Attributes; } catch { continue; }
                bool isDir = (attr & FileAttributes.Directory) != 0;
                bool reparse = (attr & FileAttributes.ReparsePoint) != 0;
                if (isDir && !reparse) stack.Push(e.FullName);
                bool rootSystem = string.Equals(Path.GetDirectoryName(e.FullName), Info.Root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)
                    && (e.Name.Equals("pagefile.sys", StringComparison.OrdinalIgnoreCase) || e.Name.Equals("hiberfil.sys", StringComparison.OrdinalIgnoreCase)
                        || e.Name.Equals("swapfile.sys", StringComparison.OrdinalIgnoreCase) || e.Name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase));
                var f = new FileItem
                {
                    Name = e.Name,
                    Path = e.FullName,
                    Size = isDir ? 0 : ((FileInfo)e).Length,
                    Modified = e.LastWriteTime,
                    Flags = (isDir ? FileFlags.Directory : 0)
                        | ((attr & FileAttributes.Compressed) != 0 ? FileFlags.Compressed : 0)
                        | ((attr & FileAttributes.SparseFile) != 0 ? FileFlags.Sparse : 0)
                        | ((attr & FileAttributes.Encrypted) != 0 ? FileFlags.Encrypted : 0)
                        | (reparse ? FileFlags.Reparse : 0)
                        | (rootSystem ? FileFlags.Metafile : 0)
                        // FAT/exFAT: Ordner lassen sich mit FSCTL_MOVE_FILE nicht zuverlässig verschieben
                        | (isDir && !Info.IsNtfs ? FileFlags.Unmovable : 0),
                };
                using (var h = OpenFile(f))
                {
                    if (h.IsInvalid) f.Flags |= FileFlags.Locked;
                    else f.Extents = Retrieve(h) ?? [];
                }
                f.Update();
                if (f.Clusters == 0 && !isDir) continue;
                if (f.Clusters > 0 && f.Extents.FirstOrDefault(x => !x.IsVirtual) is { Length: > 0 } first && !seenStart.Add(first.Lcn)) continue;
                found += f.Clusters;
                files.Add(f);
                if (++seen % 500 == 0) progress?.Report(new ScanProgress("tree", Math.Min(found, usedClusters), usedClusters, seen));
            }
        }

        // Gesperrt und keine einzige Datei lesbar (z. B. Xbox-Spielefilter): hier darf nur Windows selbst defragmentieren
        if (RawBlocked && !files.Any(f => f.Clusters > 0 && (f.Flags & (FileFlags.Mft | FileFlags.Metafile)) == 0))
            throw new Engine.VolumeBlockedException(Util.L.T(
                "Windows erlaubt auf diesem Laufwerk keinen direkten Zugriff (z. B. Xbox-Spielefilter). Analyse und Optimierung übernimmt hier die Windows-Laufwerksoptimierung.",
                "Windows does not allow direct access on this drive (e.g. Xbox games filter). Analysis and optimization are done by the Windows drive optimizer here."));

        if (bitmap == null)
        {
            // Belegung aus den gefundenen Dateien; nicht lesbare Bereiche erkennt NTFS beim Verschieben (Ziel wird dann als belegt gemerkt)
            bitmap = new ClusterBitmap(Info.TotalClusters);
            bitmap.Set(0, 16, true);
            foreach (var f in files)
                foreach (var x in f.Extents.Concat(f.OtherExtents ?? []))
                    if (!x.IsVirtual && x.Lcn >= 0 && x.End <= Info.TotalClusters) bitmap.Set(x.Lcn, x.Length, true);
        }
        return new VolumeModel(Info, bitmap, files, MftZone) { ScanMethod = Util.L.T("Ordner", "Folders") };
    }

    /// <summary>Liest Bytes direkt vom Laufwerk (Offset und Länge auf Sektorgrenzen).</summary>
    internal void ReadRaw(long offset, byte* dest, int length)
    {
        var ov = new Native.OVERLAPPED { OffsetLow = (uint)offset, OffsetHigh = (uint)(offset >> 32) };
        if (!Native.ReadFile(_volume, dest, length, out int read, ref ov) || read != length)
            throw Native.LastError($"Lesen bei {offset}");
    }

    /// <summary>Fragt das Dateisystem, ob das Laufwerk noch eingehängt ist; schlägt das fehl (abgezogen, nicht bereit), ist es weg.</summary>
    public bool IsAlive()
    {
        if (_volume.IsInvalid || _volume.IsClosed) return false;
        return Native.DeviceIoControl(_volume, Native.FSCTL_IS_VOLUME_MOUNTED, null, 0, null, 0, out _, IntPtr.Zero);
    }

    public void Dispose() => _volume.Dispose();
}
