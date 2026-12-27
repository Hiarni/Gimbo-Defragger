using System.Runtime.InteropServices;
using GimboDefragger.Core.Model;

namespace GimboDefragger.Core.Volumes;

/// <summary>Liest die MFT am Stück direkt vom Laufwerk: um ein Vielfaches schneller, als jede Datei einzeln zu öffnen.</summary>
internal sealed unsafe class MftScanner
{
    private readonly WindowsVolume _vol;
    private readonly Native.NTFS_VOLUME_DATA _d;
    private readonly VolumeInfo _info;
    private readonly int _recSize;
    private readonly long _clusterSize;

    public MftScanner(WindowsVolume vol, Native.NTFS_VOLUME_DATA d, VolumeInfo info)
    {
        _vol = vol;
        _d = d;
        _info = info;
        _recSize = d.BytesPerFileRecordSegment;
        _clusterSize = d.BytesPerCluster;
    }

    public VolumeModel Scan(ClusterBitmap bitmap, LcnRange zone, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var mftRuns = ReadMftLayout();
        long records = _d.MftValidDataLength / _recSize;
        var asm = new MftAssembler(_info);

        const int chunkBytes = 4 * 1024 * 1024;
        byte* buf = (byte*)NativeMemory.AlignedAlloc(chunkBytes, 4096);
        try
        {
            long totalBytes = records * _recSize;
            long vOfs = 0;
            while (vOfs < totalBytes)
            {
                ct.ThrowIfCancellationRequested();
                int len = (int)Math.Min(chunkBytes, totalBytes - vOfs);
                // auf ganze Cluster aufrunden (Rohzugriff braucht Sektorgrenzen)
                int readLen = (int)Math.Min(chunkBytes, (len + _clusterSize - 1) / _clusterSize * _clusterSize);
                ReadVirtual(mftRuns, vOfs, buf, readLen);
                int recs = len / _recSize;
                for (int i = 0; i < recs; i++)
                {
                    long index = vOfs / _recSize + i;
                    asm.AddRaw(new Span<byte>(buf + (long)i * _recSize, _recSize), index);
                }
                vOfs += len;
                progress?.Report(new ScanProgress(vOfs / _recSize, records));
            }
        }
        finally { NativeMemory.AlignedFree(buf); }

        return asm.Build(bitmap, zone);
    }

    /// <summary>Belegung aus $Bitmap (Datensatz 6), wenn Windows FSCTL_GET_VOLUME_BITMAP verweigert (z. B. Xbox-Spielefilter gameflt).</summary>
    public ClusterBitmap ReadVolumeBitmap(CancellationToken ct)
    {
        var mftRuns = ReadMftLayout();
        var runs = DataRunsOf(6, mftRuns);
        long total = _d.TotalClusters;
        var words = new ulong[(total + 63) / 64];
        var bytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes(words.AsSpan());
        long needed = (total + 7) / 8;
        if (!CoversFromStart(runs, needed, _clusterSize)) throw new InvalidDataException("$Bitmap ist unvollständig");
        const int chunk = 4 * 1024 * 1024;
        byte* buf = (byte*)NativeMemory.AlignedAlloc(chunk, 4096);
        try
        {
            foreach (var e in runs)
            {
                if (e.IsVirtual) continue;
                long vByte = e.Vcn * _clusterSize, len = e.Length * _clusterSize, done = 0;
                while (done < len && vByte + done < needed)
                {
                    ct.ThrowIfCancellationRequested();
                    int n = (int)Math.Min(chunk, len - done);
                    _vol.ReadRaw((e.Lcn * _clusterSize) + done, buf, n);
                    int copy = (int)Math.Min(n, needed - (vByte + done));
                    new ReadOnlySpan<byte>(buf, copy).CopyTo(bytes.Slice((int)(vByte + done), copy));
                    done += n;
                }
            }
        }
        finally { NativeMemory.AlignedFree(buf); }
        return new ClusterBitmap(total, words);
    }

    /// <summary>Ohne lückenlose Lage ab Anfang blieben Bereiche 0 und gälten als frei: dann lieber scheitern (Gimbo liest über die Ordner).</summary>
    internal static bool CoversFromStart(IEnumerable<Extent> runs, long neededBytes, long clusterSize)
    {
        long covered = 0;
        foreach (var e in runs.OrderBy(e => e.Vcn))
        {
            if (e.Vcn > covered || e.IsVirtual) break;
            covered = Math.Max(covered, e.Vcn + e.Length);
        }
        return covered * clusterSize >= neededBytes;
    }

    /// <summary>Lage des unbenannten Datenstroms eines Datensatzes (samt Erweiterungsdatensätzen).</summary>
    private List<Extent> DataRunsOf(long index, List<Extent> mftRuns)
    {
        int len = (int)Math.Max(_recSize, _clusterSize);
        byte* rb = (byte*)NativeMemory.AlignedAlloc((nuint)len, 4096);
        try
        {
            ReadVirtual(mftRuns, index * _recSize, rb, _recSize, allowPartialCluster: true);
            var span = new Span<byte>(rb, _recSize);
            if (!MftParser.ApplyFixup(span)) throw new InvalidDataException($"MFT-Datensatz {index} ist ungültig");
            var r = MftParser.Parse(span, index) ?? throw new InvalidDataException($"MFT-Datensatz {index} ist leer");
            var segs = r.Streams.Where(s => s.Type == MftParser.AttrData && s.Name.Length == 0).ToList();
            var attrList = AttributeListOf(r);
            if (attrList != null)
                foreach (var (type, seg, _) in attrList)
                    // ein kaputter Erweiterungsdatensatz macht die Lage unvollständig, nicht still kürzer
                    if (type == MftParser.AttrData && seg != index) segs.AddRange(ReadDataStreams(seg, mftRuns, strict: true)!);
            var runs = JoinRuns(segs);
            if (runs.Count == 0) throw new InvalidDataException($"Datensatz {index} ohne Lauflisten");
            return runs;
        }
        finally { NativeMemory.AlignedFree(rb); }
    }

    /// <summary>Lage der MFT selbst aus Datensatz 0 (samt Erweiterungsdatensätzen, falls die MFT sehr zersplittert ist).</summary>
    private List<Extent> ReadMftLayout()
    {
        int readLen = (int)Math.Max(_clusterSize, _recSize);
        readLen = (int)((readLen + _clusterSize - 1) / _clusterSize * _clusterSize);
        byte* buf = (byte*)NativeMemory.AlignedAlloc((nuint)readLen, 4096);
        try
        {
            _vol.ReadRaw(_d.MftStartLcn * _clusterSize, buf, readLen);
            var span = new Span<byte>(buf, _recSize);
            if (!MftParser.ApplyFixup(span)) throw new InvalidDataException("MFT-Datensatz 0 ist ungültig");
            var r0 = MftParser.Parse(span, 0) ?? throw new InvalidDataException("MFT-Datensatz 0 ist leer");
            var segs = r0.Streams.Where(s => s.Type == MftParser.AttrData && s.Name.Length == 0).ToList();
            var pending = AttributeListOf(r0)?.Where(a => a.Type == MftParser.AttrData && a.Segment != 0).Select(a => a.Segment).Distinct().ToList() ?? [];
            var runs = JoinExtensions(segs, pending, _recSize, _clusterSize, (seg, known) => ReadDataStreams(seg, known, strict: false));
            if (runs.Count == 0) throw new InvalidDataException("MFT ohne Lauflisten");
            return runs;
        }
        finally { NativeMemory.AlignedFree(buf); }
    }

    /// <summary>
    /// Ein Erweiterungsdatensatz kann in einem MFT-Teil liegen, den erst ein anderer beschreibt: Erreichbares lesen, Lage nachziehen,
    /// wiederholen. read: Datenstücke über die bisher bekannte Lage (null: unlesbar, übergangen).
    /// </summary>
    internal static List<Extent> JoinExtensions(List<MftStream> segs, List<long> pending, long recSize, long clusterSize,
        Func<long, List<Extent>, IEnumerable<MftStream>?> read)
    {
        var runs = JoinRuns(segs);
        for (bool progress = true; progress && pending.Count > 0;)
        {
            progress = false;
            foreach (long seg in pending.ToList())
            {
                long vcn = seg * recSize / clusterSize;
                if (!runs.Any(x => !x.IsVirtual && x.Vcn <= vcn && vcn < x.Vcn + x.Length)) continue;
                pending.Remove(seg);
                progress = true;
                if (read(seg, runs) is not { } more) continue;
                segs.AddRange(more);
                runs = JoinRuns(segs);
            }
        }
        if (pending.Count > 0) throw new InvalidDataException($"MFT-Erweiterungsdatensatz {pending[0]} nicht erreichbar");
        return runs;
    }

    /// <summary>Teile eines Datenstroms aus mehreren Datensätzen, nach Start-VCN geordnet (doppelte Teile einmal).</summary>
    internal static List<Extent> JoinRuns(IEnumerable<MftStream> segs) =>
        segs.GroupBy(s => s.StartVcn).Select(g => g.First()).OrderBy(s => s.StartVcn).SelectMany(s => s.Runs).ToList();

    /// <summary>Unbenannte Datenströme eines Erweiterungsdatensatzes, gelesen über die Lage der MFT.</summary>
    private IEnumerable<MftStream>? ReadDataStreams(long seg, List<Extent> mftRuns, bool strict)
    {
        byte* rb = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(_recSize, (int)_clusterSize), 4096);
        try
        {
            ReadVirtual(mftRuns, seg * _recSize, rb, _recSize, allowPartialCluster: true);
            return DataStreamsOf(new Span<byte>(rb, _recSize), seg, strict);
        }
        finally { NativeMemory.AlignedFree(rb); }
    }

    /// <summary>strict: ein kaputter Datensatz ist ein Fehler; sonst null (übergangen).</summary>
    internal static List<MftStream>? DataStreamsOf(Span<byte> record, long seg, bool strict)
    {
        if (!MftParser.ApplyFixup(record)) return strict ? throw new InvalidDataException($"MFT-Erweiterungsdatensatz {seg} ist ungültig") : null;
        var r = MftParser.Parse(record, seg);
        if (r == null) return strict ? throw new InvalidDataException($"MFT-Erweiterungsdatensatz {seg} ist leer") : null;
        return r.Streams.Where(s => s.Type == MftParser.AttrData && s.Name.Length == 0).ToList();
    }

    /// <summary>Attributliste eines Datensatzes; liegt sie außerhalb (nicht-resident), wird sie vom Laufwerk gelesen.</summary>
    private List<(uint Type, long Segment, long StartVcn)>? AttributeListOf(MftRecord r)
    {
        if (r.AttributeList != null) return r.AttributeList;
        if (r.AttributeListRuns is not { Count: > 0 } runs || r.AttributeListSize <= 0 || r.AttributeListSize > 64L * 1024 * 1024) return null;
        long clusters = runs.Where(e => !e.IsVirtual).Sum(e => e.Length);
        long bytes = clusters * _clusterSize;
        if (bytes < r.AttributeListSize) return null;
        var data = new byte[r.AttributeListSize];
        byte* buf = (byte*)NativeMemory.AlignedAlloc((nuint)_clusterSize, 4096);
        try
        {
            long pos = 0;
            foreach (var e in runs)
            {
                for (long c = 0; c < e.Length && pos < data.Length; c++)
                {
                    int take = (int)Math.Min(_clusterSize, data.Length - pos);
                    if (e.IsVirtual) new Span<byte>(data, (int)pos, take).Clear();
                    else
                    {
                        _vol.ReadRaw((e.Lcn + c) * _clusterSize, buf, (int)_clusterSize);
                        new ReadOnlySpan<byte>(buf, take).CopyTo(data.AsSpan((int)pos, take));
                    }
                    pos += take;
                }
            }
        }
        finally { NativeMemory.AlignedFree(buf); }
        return MftParser.ParseAttributeList(data);
    }

    private void ReadVirtual(List<Extent> runs, long vOfs, byte* dest, int length, bool allowPartialCluster = false) =>
        ReadVirtual(runs, _clusterSize, _vol.ReadRaw, vOfs, dest, length, allowPartialCluster);

    /// <summary>Liest roh vom Laufwerk ab Byte <c>offset</c> (an Sektorgrenzen, in einen ausgerichteten Puffer).</summary>
    internal delegate void RawRead(long offset, byte* dest, int length);

    /// <summary>Liest einen Bereich der MFT über ihre Lage auf dem Laufwerk (die MFT kann selbst fragmentiert sein).</summary>
    internal static void ReadVirtual(List<Extent> runs, long clusterSize, RawRead read, long vOfs, byte* dest, int length, bool allowPartialCluster = false)
    {
        int done = 0;
        while (done < length)
        {
            long vcn = (vOfs + done) / clusterSize;
            long inCluster = (vOfs + done) % clusterSize;
            var e = runs.FirstOrDefault(x => x.Vcn <= vcn && vcn < x.Vcn + x.Length);
            if (e.Length == 0 || e.IsVirtual) throw new InvalidDataException($"MFT-Bereich {vOfs + done} nicht zugeordnet");
            long clustersLeft = e.Vcn + e.Length - vcn;
            long phys = (e.Lcn + (vcn - e.Vcn)) * clusterSize + inCluster;
            int n = (int)Math.Min(length - done, clustersLeft * clusterSize - inCluster);
            if (inCluster != 0 || n % 512 != 0)
            {
                if (!allowPartialCluster && inCluster != 0) throw new InvalidDataException("MFT-Lesen nicht auf Clustergrenze");
                // über einen Clusterpuffer lesen
                byte* tmp = (byte*)NativeMemory.AlignedAlloc((nuint)clusterSize, 4096);
                try
                {
                    long cstart = phys - inCluster;
                    read(cstart, tmp, (int)clusterSize);
                    int take = (int)Math.Min(n, clusterSize - inCluster);
                    Buffer.MemoryCopy(tmp + inCluster, dest + done, take, take);
                    done += take;
                }
                finally { NativeMemory.AlignedFree(tmp); }
                continue;
            }
            read(phys, dest + done, n);
            done += n;
        }
    }
}

/// <summary>
/// Baut die Dateien: ohne Attributliste (Normalfall) sofort, ohne den Datensatz aufzubewahren; mit Attributliste erst am Schluss
/// samt Erweiterungsdatensätzen.
/// </summary>
internal sealed class MftAssembler(VolumeInfo info)
{
    internal sealed class Partial
    {
        public MftRecord? Base;
        public List<MftStream>? ExtStreams;
        public string? ExtName;
        public long ExtParent;
        /// <summary>Alle langen Namen aus den Erweiterungen (harte Links).</summary>
        public List<(long ParentRef, string Name)>? ExtNames;
        /// <summary>Folgenummer, auf die die Erweiterungen verweisen (0 = unbekannt).</summary>
        public ushort ExtSeq;
    }

    private readonly Dictionary<long, Partial> _partials = new();
    private readonly List<FileItem> _files = new();
    private readonly Dictionary<long, (long Parent, string Name)> _dirParents = new();
    // ganz in der MFT liegende Dateien und Ordner: ohne Eintrag, aber in „Dateien“ und „Ordner“ mitgezählt
    private long _bareFiles, _bareFolders;

    /// <summary>Ein Datensatz, wie er von der Platte kommt.</summary>
    public void AddRaw(Span<byte> rec, long index)
    {
        if (!MftParser.ApplyFixup(rec)) return;
        if (!MftParser.Interesting(rec, index))
        {
            // benutzt, aber übersprungen: eine Datei ganz in der MFT
            if (MftParser.InUse(rec)) _bareFiles++;
            return;
        }
        MftRecord? r;
        try { r = MftParser.Parse(rec, index); }
        catch (Exception ex) when (ex is ArgumentException or IndexOutOfRangeException or InvalidDataException)
        {
            return; // ein beschädigter Datensatz darf nicht die ganze Analyse kippen
        }
        if (r != null) Add(r);
    }

    public void Add(MftRecord r)
    {
        if (r.IsExtension && r.BaseIndex != r.Index)
        {
            if (r.Streams.Count == 0 && r.Name == null) return;
            if (!_partials.TryGetValue(r.BaseIndex, out var p)) _partials[r.BaseIndex] = p = new Partial();
            if (r.BaseSeq != 0)
            {
                // zwei Belegungen desselben Platzes: die neuere (höhere Folgenummer) gilt, gleich in welcher Reihenfolge gelesen
                if (p.ExtSeq != 0 && r.BaseSeq != p.ExtSeq)
                {
                    if (r.BaseSeq < p.ExtSeq) return;
                    p.ExtStreams = null;
                    p.ExtName = null;
                    p.ExtNames = null;
                }
                p.ExtSeq = r.BaseSeq;
            }
            (p.ExtStreams ??= new()).AddRange(r.Streams);
            if (r.Name != null && r.NameSpace != 2)
            {
                p.ExtName = r.Name;
                p.ExtParent = r.ParentRef;
                (p.ExtNames ??= new()).Add((r.ParentRef, r.Name));
                if (r.MoreNames != null) p.ExtNames.AddRange(r.MoreNames);
            }
            return;
        }
        // Kleine Dateien liegen ganz in der MFT (resident) und brauchen keinen Eintrag, Ordner schon (für die Pfade).
        if (!r.IsDirectory && r.Streams.Count == 0 && !r.HasAttributeList && r.Index >= 24) { _bareFiles++; return; }
        // Ohne Attributliste gibt es keine Erweiterungsdatensätze: gleich die Datei bauen, den Datensatz nicht aufheben
        if (!r.HasAttributeList && !_partials.ContainsKey(r.Index))
        {
            Make(r.Index, r, null);
            return;
        }
        if (!_partials.TryGetValue(r.Index, out var b)) _partials[r.Index] = b = new Partial();
        b.Base = r;
    }

    public VolumeModel Build(ClusterBitmap bitmap, LcnRange zone)
    {
        foreach (var (idx, p) in _partials)
            if (p.Base is { } b) Make(idx, b, p);
        _partials.Clear();

        // Ordner unterhalb von $Extend und "System Volume Information" gehören dem System
        var systemDirs = new HashSet<long> { 11 };
        foreach (var (idx, d) in _dirParents)
            if (d.Parent == VolumeModel.RootIndex && d.Name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase))
                systemDirs.Add(idx);

        // je Ordner gemerkt, ob er darunter liegt: die Elternkette wird so für jeden Ordner nur einmal abgelaufen
        var memo = new Dictionary<long, bool>();
        var chain = new List<long>();
        bool UnderSystem(long parent)
        {
            bool result = false, done = false;
            int guard = 0;
            while (guard++ < 256)
            {
                if (parent == VolumeModel.RootIndex) { done = true; break; }
                if (memo.TryGetValue(parent, out result)) { done = true; break; }
                if (systemDirs.Contains(parent)) { result = true; done = true; break; }
                chain.Add(parent);
                if (!_dirParents.TryGetValue(parent, out var d)) { done = true; break; }
                parent = d.Parent;
            }
            // Kette zu lang (Schleife in beschädigten Daten): nichts merken, gilt als „nicht darunter“
            if (!done) result = false;
            else foreach (var c in chain) memo[c] = result;
            chain.Clear();
            return result;
        }

        foreach (var f in _files)
        {
            if ((f.Flags & (FileFlags.Mft | FileFlags.Metafile)) != 0) continue;
            if (UnderSystem((long)(f.ParentId & 0xFFFFFFFFFFFF))) f.Flags |= FileFlags.Metafile;
        }

        var model = new VolumeModel(info, bitmap, _files, zone) { ScanMethod = "MFT", BareFiles = _bareFiles, BareFolders = _bareFolders };
        foreach (var (idx, d) in _dirParents) model.AddDirectoryName(idx, d.Parent, d.Name);
        return model;
    }

    /// <summary>Hat der Basisdatensatz nur den DOS-Namen (Namensraum 2), gewinnt der lange aus einem Erweiterungsdatensatz (viele Hardlinks).</summary>
    internal static (string? Name, long ParentRef) NameOf(MftRecord b, Partial? p)
    {
        bool useExt = p?.ExtName != null && (b.Name == null || b.NameSpace == 2);
        return useExt ? (p!.ExtName, p.ExtParent) : (b.Name, b.ParentRef);
    }

    private void Make(long idx, MftRecord b, Partial? p)
    {
        // Erweiterungen nur für einen Basisdatensatz mit Attributliste und passender Folgenummer (nach einem Absturz kann ein
        // veralteter Erweiterungsdatensatz auf einen Platz zeigen, den inzwischen eine andere Datei belegt)
        if (p?.ExtStreams != null && (!b.HasAttributeList || (p.ExtSeq != 0 && p.ExtSeq != b.Sequence)))
        {
            p.ExtStreams = null;
            p.ExtName = null;
            p.ExtNames = null;
        }
        var (nm, parentRef) = NameOf(b, p);
        long parentIdx = parentRef & 0xFFFFFFFFFFFF;
        if (b.IsDirectory) _dirParents[idx] = (parentIdx, nm ?? "");
        string name = nm ?? $"#{idx}";

        uint mainType = b.IsDirectory ? MftParser.AttrIndexAllocation : MftParser.AttrData;
        string mainName = b.IsDirectory ? "$I30" : "";
        Extent[] mainExt;
        Extent[]? otherExt;
        ushort sflags = 0;
        long size = b.ResidentDataSize >= 0 ? b.ResidentDataSize : 0;
        if (p?.ExtStreams == null && b.Streams.Count == 1 && b.Streams[0].Type == mainType && b.Streams[0].Name == mainName)
        {
            // Normalfall: genau ein Datenstrom
            var s = b.Streams[0];
            mainExt = Extents.Compact(s.Runs);
            otherExt = null;
            sflags = s.Flags;
            if (s.StartVcn == 0 && s.DataSize >= 0) size = s.DataSize;
        }
        else
        {
            var streams = p?.ExtStreams == null ? b.Streams : [.. b.Streams, .. p.ExtStreams];
            var main = streams.Where(s => s.Type == mainType && s.Name == mainName).OrderBy(s => s.StartVcn).ToList();
            var other = streams.Where(s => !(s.Type == mainType && s.Name == mainName)).OrderBy(s => s.Type).ThenBy(s => s.StartVcn).ToList();
            mainExt = Extents.Compact(main.SelectMany(s => s.Runs).ToList());
            otherExt = other.Count == 0 ? null : other.SelectMany(s => s.Runs).ToArray();
            foreach (var s in main)
            {
                sflags |= s.Flags;
                if (s.StartVcn == 0 && s.DataSize >= 0) size = s.DataSize;
            }
        }
        // eine nicht residente Attributliste belegt eigene Cluster: nie als frei führen
        if (b.AttributeListRuns is { Count: > 0 } al) otherExt = [.. otherExt ?? [], .. al.Where(x => !x.IsVirtual)];
        if (mainExt.Length == 0 && otherExt == null)
        {
            if (idx >= 24) { if (b.IsDirectory) _bareFolders++; else _bareFiles++; }
            return;
        }

        var flags = FileFlags.None;
        if (b.IsDirectory) flags |= FileFlags.Directory;
        if ((sflags & 0x0001) != 0 || (b.Attributes & 0x800) != 0) flags |= FileFlags.Compressed;
        if ((sflags & 0x4000) != 0 || (b.Attributes & 0x4000) != 0) flags |= FileFlags.Encrypted;
        // Unterhalb von $Extend und System Volume Information setzt Build das Kennzeichen, sobald alle Ordner bekannt sind
        if (idx == 0) flags |= FileFlags.Mft;
        else if (idx < 24 || (parentIdx == VolumeModel.RootIndex && IsRootSystemFile(name)))
            flags |= FileFlags.Metafile;
        if (!b.IsDirectory && IsBootLoader(name, parentIdx == VolumeModel.RootIndex)) flags |= FileFlags.Unmovable;
        // beschädigte Laufliste über das Laufwerksende hinaus: nicht anfassen (die Karte begrenzt selbst)
        if (mainExt.Concat(otherExt ?? []).Any(e => !e.IsVirtual && e.Lcn > info.TotalClusters - e.Length)) flags |= FileFlags.Unmovable;

        var f = new FileItem
        {
            Id = ((ulong)b.Sequence << 48) | (ulong)idx,
            ParentId = (ulong)parentRef,
            Name = name,
            Size = size,
            Modified = b.Modified > 0 ? SafeTime(b.Modified) : default,
            Flags = flags,
            Extents = mainExt,
            OtherExtents = otherExt,
            OtherNames = b.MoreNames == null && p?.ExtNames == null ? null
                : [.. (b.MoreNames ?? []).Concat(p?.ExtNames ?? []).Where(n => n != (parentRef, name)).Select(n => ((ulong)n.ParentRef, n.Name))],
        };
        f.Update();
        _files.Add(f);
    }

    private static DateTime SafeTime(long ft) => SafeTime(() => DateTime.FromFileTime(ft));

    /// <summary>Beschädigte Zeitstempel (etwa nach dem Jahr 9999) gelten als „ohne Datum“, statt das Einlesen abzubrechen.</summary>
    internal static DateTime SafeTime(Func<DateTime> read)
    {
        try { return read(); } catch (ArgumentOutOfRangeException) { return default; }
    }

    /// <summary>Systemdateien im Stammordner, die Windows selbst verwaltet (Einlesen über MFT und über die Ordner).</summary>
    internal static bool IsRootSystemFile(string name) =>
        name.Equals("pagefile.sys", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("hiberfil.sys", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("swapfile.sys", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("DumpStack.log.tmp", StringComparison.OrdinalIgnoreCase);

    /// <summary>Bootlader mit fester Lage im Bootsektor (Syslinux, z. B. Rufus-Sticks; altes DOS): verschoben startet der Stick nicht mehr.
    /// Syslinux auch in Unterordnern (syslinux -d \boot\syslinux), DOS nur im Stamm.</summary>
    internal static bool IsBootLoader(string name, bool atRoot) =>
        name.Equals("ldlinux.sys", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("ldlinux.c32", StringComparison.OrdinalIgnoreCase) ||
        atRoot && (name.Equals("io.sys", StringComparison.OrdinalIgnoreCase) || name.Equals("msdos.sys", StringComparison.OrdinalIgnoreCase));
}
