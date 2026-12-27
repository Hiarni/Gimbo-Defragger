using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using GimboDefragger.Core.Model;
using Microsoft.Win32.SafeHandles;

namespace GimboDefragger.Core.Volumes;

/// <summary>
/// Verschoben wird nur mit FSCTL_MOVE_FILE: das Dateisystem kopiert selbst und schaltet erst danach um, die Daten bleiben
/// auch bei Stromausfall gültig. Eingelesen wird bei NTFS direkt aus der MFT, sonst über die Ordner.
/// </summary>
public sealed unsafe class WindowsVolume : IVolume
{
    private readonly SafeFileHandle _volume;
    private Native.NTFS_VOLUME_DATA _ntfs;
    private readonly bool _hasNtfsData;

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
                    MftZoneStart = d.MftZoneStart,
                    MftZoneEnd = d.MftZoneEnd,
                };
            }
        }
        Info = info;
    }

    public VolumeInfo Info { get; }

    private LcnRange MftZone => _hasNtfsData && _ntfs.MftZoneEnd > _ntfs.MftZoneStart
        ? new LcnRange(_ntfs.MftZoneStart, _ntfs.MftZoneEnd - _ntfs.MftZoneStart)
        : default;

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
                long next = CopyBitmapChunk(new ReadOnlySpan<byte>(buf, ret), bytes);
                if (next < 0) break;
                start = next;
                if (ok) break;
            }
        }
        finally { NativeMemory.Free(buf); }
        return new ClusterBitmap(total, words);
    }

    /// <summary>
    /// Ein Stück der Antwort von FSCTL_GET_VOLUME_BITMAP (8 Byte Start-LCN, 8 Byte Anzahl Bits, dann die Bits) an seine Stelle in
    /// <paramref name="bitmap"/> kopieren. Gibt den ersten Cluster nach dem Stück zurück, -1 wenn die Antwort keine Bits enthält.
    /// </summary>
    internal static long CopyBitmapChunk(ReadOnlySpan<byte> reply, Span<byte> bitmap)
    {
        if (reply.Length <= 16) return -1;
        long got = BinaryPrimitives.ReadInt64LittleEndian(reply);
        long size = BinaryPrimitives.ReadInt64LittleEndian(reply[8..]);
        long bitsHere = Math.Min(size, (long)(reply.Length - 16) * 8);
        if (bitsHere <= 0) return -1;
        long byteOfs = got / 8;
        int nBytes = (int)Math.Min((bitsHere + 7) / 8, bitmap.Length - byteOfs);
        reply.Slice(16, nBytes).CopyTo(bitmap.Slice((int)Math.Min(byteOfs, int.MaxValue), nBytes));
        return got + bitsHere;
    }

    public bool IsFreeNow(long lcn, long count)
    {
        if (lcn < 0 || count <= 0 || lcn + count > Info.TotalClusters) return false;
        var used = ReadUsed(lcn, count, firstOnly: true, out bool blocked);
        // Abfrage gesperrt: NTFS prüft beim Verschieben selbst, ob das Ziel frei ist (sonst Fehler, kein Datenverlust);
        // abgelehnte Ziele merkt sich die Engine im Modell
        if (blocked) return true;
        return used is { Count: 0 };
    }

    public List<LcnRange>? UsedIn(long lcn, long count)
    {
        if (lcn < 0 || count <= 0 || lcn + count > Info.TotalClusters) return null;
        // Abfrage gesperrt, gescheitert oder Antwort zu kurz: null, dann wird nichts als belegt gebucht
        return ReadUsed(lcn, count, firstOnly: false, out _);
    }

    /// <summary>
    /// Liest die Belegung von [lcn, lcn + count) frisch und liefert die belegten Teilbereiche (bei firstOnly nur den ersten).
    /// null, wenn die Abfrage scheitert oder die Antwort nicht reicht; blocked, wenn Windows sie verweigert (setzt BitmapBlocked).
    /// </summary>
    private List<LcnRange>? ReadUsed(long lcn, long count, bool firstOnly, out bool blocked)
    {
        blocked = false;
        long start = lcn & ~7L;
        long bits = lcn + count - start;
        int outSize = (int)((bits + 7) / 8) + 32;
        byte* buf = (byte*)NativeMemory.Alloc((nuint)outSize);
        try
        {
            long input = start;
            bool ok = Native.DeviceIoControl(_volume, Native.FSCTL_GET_VOLUME_BITMAP, &input, 8, buf, outSize, out int ret, IntPtr.Zero);
            int err = ok ? 0 : Marshal.GetLastWin32Error();
            if (err is 50 or 1)
            {
                BitmapBlocked = true;
                blocked = true;
                return null;
            }
            if (!ok && err != Native.ERROR_MORE_DATA)
            {
                EnsureAlive();
                return null;
            }
            return UsedFromReply(new ReadOnlySpan<byte>(buf, ret), lcn, count, firstOnly);
        }
        finally { NativeMemory.Free(buf); }
    }

    /// <summary>
    /// Belegte Teilbereiche von [lcn, lcn + count) aus einer Antwort von FSCTL_GET_VOLUME_BITMAP (bei firstOnly nur der Anfang
    /// des ersten); null, wenn die Antwort den Bereich nicht abdeckt.
    /// </summary>
    internal static List<LcnRange>? UsedFromReply(ReadOnlySpan<byte> reply, long lcn, long count, bool firstOnly)
    {
        if (reply.Length < 16) return null;
        long got = BinaryPrimitives.ReadInt64LittleEndian(reply);
        var bits0 = reply[16..];
        var used = new List<LcnRange>();
        long runStart = -1;
        for (long c = lcn; c < lcn + count; c++)
        {
            long i = c - got;
            if (i < 0 || i / 8 >= bits0.Length) return null;
            // ganze 64er-Wörter ohne Wechsel überspringen: ein großes freies Ziel sonst Bit für Bit (Hunderte Millionen Schritte)
            if ((i & 63) == 0 && c + 64 <= lcn + count && (i >> 3) + 8 <= bits0.Length)
            {
                ulong word = BinaryPrimitives.ReadUInt64LittleEndian(bits0.Slice((int)(i >> 3), 8));
                if (word == (runStart < 0 ? 0UL : ulong.MaxValue)) { c += 63; continue; }
            }
            bool set = (bits0[(int)(i >> 3)] & (1 << (int)(i & 7))) != 0;
            if (set && runStart < 0) runStart = c;
            else if (!set && runStart >= 0)
            {
                used.Add(new LcnRange(runStart, c - runStart));
                runStart = -1;
            }
            if (firstOnly && runStart >= 0) break;
        }
        if (runStart >= 0) used.Add(new LcnRange(runStart, (firstOnly ? runStart + 1 : lcn + count) - runStart));
        return used;
    }

    private SafeFileHandle OpenFile(FileItem f)
    {
        // EFS-Dateien brauchen zum Verschieben ein Handle mit Datenzugriff (mit Sicherungsrechten auch ohne Schlüssel des
        // Besitzers); klappt es nicht, reicht für die Lage das einfache Handle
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

    /// <summary>Windows sperrt direkten Zugriff (z. B. Xbox-Spielefilter): die Windows-Laufwerksoptimierung übernimmt.</summary>
    private static Engine.VolumeBlockedException Blocked() => new(Util.L.T(
        "Windows erlaubt auf diesem Laufwerk keinen direkten Zugriff (z. B. Xbox-Spielefilter). Analyse und Optimierung übernimmt hier die Windows-Laufwerksoptimierung.",
        "Windows does not allow direct access on this drive (e.g. Xbox games filter). Analysis and optimization are done by the Windows drive optimizer here."));

    public Extent[]? QueryExtents(FileItem file)
    {
        using var h = OpenFile(file);
        // Datei nicht erreichbar: ist das ganze Laufwerk weg, endet der Lauf mit Fehler statt alle Dateien als gesperrt zu zählen
        if (h.IsInvalid)
        {
            // seit der Analyse gelöscht: keine Lage mehr, Platz frei; nur über die Datei-ID sicher, über den Pfad heißt
            // „nicht gefunden“ oft nur „Ordner umbenannt“
            if (file.Id != 0 && Marshal.GetLastWin32Error() is Native.ERROR_FILE_NOT_FOUND or 3 /* path not found */ or Native.ERROR_INVALID_PARAMETER) return [];
            EnsureAlive();
            return null;
        }
        var ext = Retrieve(h);
        if (ext == null) EnsureAlive();
        return ext;
    }

    /// <summary>Lage der benannten Datenströme einer Datei (nur beim Einlesen über die Ordner), null: keine.</summary>
    private static Extent[]? StreamExtents(string path)
    {
        var find = Native.FindFirstStreamW(@"\\?\" + path, 0, out var d, 0);
        if (find == -1) return null;
        List<Extent>? list = null;
        try
        {
            do
            {
                // „::$DATA“ ist der Hauptstrom; kleine Ströme liegen in der MFT
                if (d.cStreamName == "::$DATA" || d.StreamSize == 0) continue;
                using var s = Native.CreateFileW(@"\\?\" + path + d.cStreamName, Native.FILE_READ_ATTRIBUTES | Native.SYNCHRONIZE, Native.FILE_SHARE_ALL,
                    IntPtr.Zero, Native.OPEN_EXISTING, Native.FILE_FLAG_BACKUP_SEMANTICS | Native.FILE_FLAG_OPEN_REPARSE_POINT, IntPtr.Zero);
                if (!s.IsInvalid && Retrieve(s) is { Length: > 0 } x) (list ??= []).AddRange(x.Where(o => !o.IsVirtual));
            }
            while (Native.FindNextStreamW(find, out d));
        }
        finally { Native.FindClose(find); }
        return list is { Count: > 0 } ? [.. list] : null;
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
            if (file.Id != 0 && e is Native.ERROR_FILE_NOT_FOUND or 3 /* path not found */ or Native.ERROR_INVALID_PARAMETER) return MoveResult.Gone; // wie QueryExtents
            EnsureAlive();
            return MoveResult.Locked;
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
            // anderer Fehler als „verweigert“: erst prüfen, ob das Laufwerk überhaupt noch da ist
            if (err != Native.ERROR_ACCESS_DENIED) EnsureAlive();
            return MapMoveError(err, BitmapBlocked, () => IsFreeNow(lcn, count));
        }
        finally
        {
            if (added) h.DangerousRelease();
        }
    }

    /// <summary>
    /// Ohne Belegungsabfrage ist ERROR_ACCESS_DENIED eine Ablehnung mit offenem Grund (Refused). Sonst: Ziel belegt → TargetBusy;
    /// Ziel frei und verweigert → Refused (frisch freigegeben, Prüfpunkt noch nicht durch, oder Datei nicht verschiebbar wie EFS
    /// ohne Zugriff); das entscheidet die Engine, die weiß, was sie selbst frei gemacht hat.
    /// </summary>
    internal static MoveResult MapMoveError(int err, bool bitmapBlocked, Func<bool> isFreeNow)
    {
        if (bitmapBlocked) return err == Native.ERROR_ACCESS_DENIED ? MoveResult.Refused : MoveResult.Failed;
        if (!isFreeNow()) return MoveResult.TargetBusy;
        return err == Native.ERROR_ACCESS_DENIED ? MoveResult.Refused : MoveResult.Failed;
    }

    /// <summary>Windows verweigert die Belegungs-Abfrage (z. B. Xbox-Spielefilter). Freie Ziele prüft NTFS dann beim Verschieben selbst.</summary>
    public bool BitmapBlocked { get; private set; }

    /// <summary>Auch das direkte Lesen der Platte ist gesperrt: Einlesen über die Ordner, Belegung aus den Dateien berechnet.</summary>
    public bool RawBlocked { get; private set; }

    public VolumeModel Scan(IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        ClusterBitmap? bitmap = null;
        // Die MFT ließ sich nicht lesen, ohne dass Windows den Zugriff gesperrt hätte (Lesefehler oder beschädigte Daten)
        bool mftUnreadable = false;
        try
        {
            bitmap = ReadBitmap(ct);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode is not (50 or 1) && !IsAlive())
        {
            throw new VolumeLostException();
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode is 50 or 1)
        {
            BitmapBlocked = true;
            if (Info.IsNtfs && _hasNtfsData)
            {
                try { bitmap = new MftScanner(this, _ntfs, Info).ReadVolumeBitmap(ct); }
                catch (OperationCanceledException) { throw; }
                catch (Exception rx)
                {
                    // Laufwerk weg: nicht auf das Einlesen über die Ordner ausweichen, das ergäbe ein leeres Modell
                    if (!IsAlive()) throw new VolumeLostException();
                    // gesperrt oder unlesbar: dann über die Ordner einlesen statt die ganze Analyse abzubrechen
                    RawBlocked = true;
                    if (rx is not Win32Exception { NativeErrorCode: 50 or 1 or 5 })
                    {
                        mftUnreadable = true;
                        Debug.WriteLine(rx);
                    }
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
                var scanner = new MftScanner(this, _ntfs, Info);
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
            catch (Exception) when (!IsAlive())
            {
                throw new VolumeLostException();
            }
            catch (Win32Exception rx) when (rx.NativeErrorCode is 50 or 1 or 5)
            {
                RawBlocked = true;
                Debug.WriteLine(rx);
            }
            catch (Exception ex)
            {
                mftUnreadable = true;
                Debug.WriteLine(ex);
            }
        }
        var tree = TreeScan(bitmap, progress, ct);
        if (mftUnreadable)
            tree.Note = Util.L.T("Die MFT ließ sich nicht direkt lesen (Lesefehler oder beschädigte Daten). Gimbo hat die Dateien einzeln eingelesen, das dauert länger und die Karte ist ungenauer. Bitte „Laufwerk prüfen“ ausführen.",
                                 "The MFT could not be read directly (read error or damaged data). Gimbo read the files one by one, which takes longer and makes the map less exact. Please run “Check drive”.");
        else if (RawBlocked)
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
        // je Ordner, ob er unterhalb von „System Volume Information“ oder $Extend liegt (dann gehört alles darin dem System)
        var stack = new Stack<(string Dir, bool UnderSystem)>();
        stack.Push((Info.Root, false));
        var opts = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0, RecurseSubdirectories = false, ReturnSpecialDirectories = false };
        long seen = 0;
        long usedBytes = Math.Max(1, Info.UsedBytes);
        long usedClusters = bitmap != null ? bitmap.Length - bitmap.FreeClusters : usedBytes / Math.Max(1, Info.ClusterSize);
        long found = 0, bareFiles = 0;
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
                throw Blocked();
        }

        while (stack.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var (dir, dirUnderSystem) = stack.Pop();
            bool atRoot = string.Equals(dir, Info.Root, StringComparison.OrdinalIgnoreCase);
            IEnumerable<FileSystemInfo> entries;
            try { entries = new DirectoryInfo(dir).EnumerateFileSystemInfos("*", opts).ToList(); } // Lesefehler kommen erst beim Durchlaufen
            catch
            {
                // Stammordner nicht lesbar und Laufwerk weg: Fehler statt einer „fertigen“ Analyse ohne Dateien
                if (atRoot) EnsureAlive();
                continue;
            }
            foreach (var e in entries)
            {
                FileAttributes attr;
                try { attr = e.Attributes; } catch { continue; }
                bool isDir = (attr & FileAttributes.Directory) != 0;
                bool reparse = (attr & FileAttributes.ReparsePoint) != 0;
                bool underSystem = dirUnderSystem || (atRoot && isDir && IsSystemDir(e.Name));
                if (isDir && !reparse) stack.Push((e.FullName, underSystem));
                var f = new FileItem
                {
                    Name = e.Name,
                    Path = e.FullName,
                    Size = isDir ? 0 : ((FileInfo)e).Length,
                    Modified = MftAssembler.SafeTime(() => e.LastWriteTime),
                    Flags = TreeFlags(e.Name, attr, Info.IsNtfs, atRoot, underSystem),
                };
                using (var h = OpenFile(f))
                {
                    if (h.IsInvalid) f.Flags |= FileFlags.Locked;
                    else f.Extents = Retrieve(h) ?? [];
                }
                // benannte Datenströme: ohne MFT sonst unbekannt, ihre Cluster gälten bei falscher Belegung als frei
                if (Info.IsNtfs && !isDir) f.OtherExtents = StreamExtents(e.FullName);
                f.Update();
                if (f.Clusters == 0 && !isDir && f.OtherExtents == null) { bareFiles++; continue; }
                if (f.Clusters > 0 && f.Extents.FirstOrDefault(x => !x.IsVirtual) is { Length: > 0 } first && !seenStart.Add(first.Lcn)) continue;
                found += f.Clusters;
                files.Add(f);
                if (++seen % 500 == 0) progress?.Report(new ScanProgress(Math.Min(found, usedClusters), usedClusters));
            }
        }

        // mittendrin abgezogen: jeder weitere Ordner scheiterte still, das Ergebnis wäre eine „fertige“ Analyse mit zu wenigen Dateien
        EnsureAlive();

        // Gesperrt und keine einzige Datei lesbar (z. B. Xbox-Spielefilter): hier darf nur Windows selbst defragmentieren
        if (RawBlocked && !files.Any(f => f.Clusters > 0 && (f.Flags & (FileFlags.Mft | FileFlags.Metafile)) == 0))
            throw Blocked();

        if (bitmap == null)
        {
            // Belegung aus den gefundenen Dateien; nicht lesbare Bereiche erkennt NTFS beim Verschieben (Ziel wird dann als belegt gemerkt)
            bitmap = new ClusterBitmap(Info.TotalClusters);
            bitmap.Set(0, 16, true);
            foreach (var f in files)
                foreach (var x in f.Extents.Concat(f.OtherExtents ?? []))
                    if (!x.IsVirtual && x.Lcn >= 0 && x.End <= Info.TotalClusters) bitmap.Set(x.Lcn, x.Length, true);
        }
        return new VolumeModel(Info, bitmap, files, MftZone) { ScanMethod = Util.L.T("Ordner", "Folders"), BareFiles = bareFiles };
    }

    /// <summary>Ordner im Stamm, deren ganzer Inhalt dem System gehört (wie beim Einlesen über die MFT).</summary>
    internal static bool IsSystemDir(string name) =>
        name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) || name.Equals("$Extend", StringComparison.OrdinalIgnoreCase);

    /// <summary>Kennzeichen beim Einlesen über die Ordner; underSystem: selbst Systemordner im Stamm oder darin.</summary>
    internal static FileFlags TreeFlags(string name, FileAttributes attr, bool isNtfs, bool atRoot, bool underSystem)
    {
        bool isDir = (attr & FileAttributes.Directory) != 0;
        bool rootSystem = atRoot && (isDir ? IsSystemDir(name) : MftAssembler.IsRootSystemFile(name));
        bool bootLoader = !isDir && MftAssembler.IsBootLoader(name, atRoot);
        return (isDir ? FileFlags.Directory : 0)
            | ((attr & FileAttributes.Compressed) != 0 ? FileFlags.Compressed : 0)
            | ((attr & FileAttributes.Encrypted) != 0 ? FileFlags.Encrypted : 0)
            | (rootSystem || underSystem ? FileFlags.Metafile : 0)
            // FAT/exFAT: Ordner lassen sich mit FSCTL_MOVE_FILE nicht zuverlässig verschieben; Dateien mit System-Attribut
            // (Bootlader wie ldlinux.sys, deren Lage im Bootsektor steht) bleiben ebenfalls liegen
            | (!isNtfs && (isDir || (attr & FileAttributes.System) != 0) ? FileFlags.Unmovable : 0)
            | (bootLoader ? FileFlags.Unmovable : 0);
    }

    /// <summary>Liest Bytes direkt vom Laufwerk (Offset und Länge auf Sektorgrenzen).</summary>
    internal void ReadRaw(long offset, byte* dest, int length)
    {
        var ov = new Native.OVERLAPPED { OffsetLow = (uint)offset, OffsetHigh = (uint)(offset >> 32) };
        if (!Native.ReadFile(_volume, dest, length, out int read, ref ov) || read != length)
            throw Native.LastError($"Lesen bei {offset}");
    }

    public bool IsDirty
    {
        get
        {
            uint state = 0;
            // 1: VOLUME_IS_DIRTY
            return Native.DeviceIoControl(_volume, Native.FSCTL_IS_VOLUME_DIRTY, null, 0, &state, sizeof(uint), out _, IntPtr.Zero) && (state & 1) != 0;
        }
    }

    /// <summary>Fragt das Dateisystem, ob das Laufwerk noch eingehängt ist; schlägt das fehl (abgezogen, nicht bereit), ist es weg.</summary>
    public bool IsAlive()
    {
        if (_volume.IsInvalid || _volume.IsClosed) return false;
        return Native.DeviceIoControl(_volume, Native.FSCTL_IS_VOLUME_MOUNTED, null, 0, null, 0, out _, IntPtr.Zero);
    }

    /// <summary>Nur auf Fehlerwegen aufrufen (vorher den Fehlercode sichern): ist das Laufwerk weg, endet Lauf bzw. Analyse mit Fehler.</summary>
    private void EnsureAlive()
    {
        if (!IsAlive()) throw new VolumeLostException();
    }

    public void Dispose() => _volume.Dispose();
}
