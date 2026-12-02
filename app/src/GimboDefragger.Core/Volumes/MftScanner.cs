using System.Runtime.InteropServices;
using GimboDefragger.Core.Model;
using Microsoft.Win32.SafeHandles;

namespace GimboDefragger.Core.Volumes;

/// <summary>
/// Liest die NTFS-MFT am Stück direkt vom Laufwerk und baut daraus alle Dateien mit ihrer Lage.
/// Das ist um ein Vielfaches schneller, als jede Datei einzeln zu öffnen.
/// </summary>
internal sealed unsafe class MftScanner
{
    private readonly WindowsVolume _vol;
    private readonly SafeFileHandle _handle;
    private readonly Native.NTFS_VOLUME_DATA _d;
    private readonly VolumeInfo _info;
    private readonly int _recSize;
    private readonly long _clusterSize;

    private sealed class Partial
    {
        public MftRecord? Base;
        public List<MftStream>? ExtStreams;
        public string? ExtName;
        public long ExtParent;
    }

    public MftScanner(WindowsVolume vol, SafeFileHandle handle, Native.NTFS_VOLUME_DATA d, VolumeInfo info)
    {
        _vol = vol;
        _handle = handle;
        _d = d;
        _info = info;
        _recSize = d.BytesPerFileRecordSegment;
        _clusterSize = d.BytesPerCluster;
    }

    public VolumeModel Scan(ClusterBitmap bitmap, LcnRange zone, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var mftRuns = ReadMftLayout();
        long records = _d.MftValidDataLength / _recSize;
        var partials = new Dictionary<long, Partial>();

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
                    var span = new Span<byte>(buf + (long)i * _recSize, _recSize);
                    if (!MftParser.ApplyFixup(span) || !MftParser.Interesting(span, index)) continue;
                    MftRecord? r;
                    try { r = MftParser.Parse(span, index); }
                    catch (Exception ex) when (ex is ArgumentException or IndexOutOfRangeException or InvalidDataException)
                    {
                        continue; // ein beschädigter Datensatz darf nicht die ganze Analyse kippen
                    }
                    if (r == null) continue;
                    Collect(partials, r);
                }
                vOfs += len;
                progress?.Report(new ScanProgress("mft", vOfs / _recSize, records, partials.Count));
            }
        }
        finally { NativeMemory.AlignedFree(buf); }

        return Build(partials, bitmap, zone);
    }

    private static void Collect(Dictionary<long, Partial> partials, MftRecord r)
    {
        if (r.IsExtension && r.BaseIndex != r.Index)
        {
            if (r.Streams.Count == 0 && r.Name == null) return;
            if (!partials.TryGetValue(r.BaseIndex, out var p)) partials[r.BaseIndex] = p = new Partial();
            (p.ExtStreams ??= new()).AddRange(r.Streams);
            if (r.Name != null && r.NameSpace != 2) { p.ExtName = r.Name; p.ExtParent = r.ParentRef; }
            return;
        }
        // Kleine Dateien liegen ganz in der MFT (resident) und brauchen keinen Eintrag, Ordner schon (für die Pfade).
        if (!r.IsDirectory && r.Streams.Count == 0 && !r.HasAttributeList && r.Index >= 24) return;
        if (!partials.TryGetValue(r.Index, out var b)) partials[r.Index] = b = new Partial();
        b.Base = r;
    }

    private VolumeModel Build(Dictionary<long, Partial> partials, ClusterBitmap bitmap, LcnRange zone)
    {
        var files = new List<FileItem>(partials.Count);
        var dirParents = new Dictionary<long, (long Parent, string Name)>();
        foreach (var (idx, p) in partials)
        {
            if (p.Base is not { } b || !b.IsDirectory) continue;
            string name = b.Name ?? p.ExtName ?? "";
            long parent = (b.Name != null ? b.ParentRef : p.ExtParent) & 0xFFFFFFFFFFFF;
            dirParents[idx] = (parent, name);
        }

        // Ordner unterhalb von $Extend und "System Volume Information" gehören dem System
        var systemDirs = new HashSet<long> { 11 };
        foreach (var (idx, d) in dirParents)
            if (d.Parent == VolumeModel.RootIndex && d.Name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase))
                systemDirs.Add(idx);

        bool UnderSystem(long parent)
        {
            int guard = 0;
            while (parent != VolumeModel.RootIndex && guard++ < 256)
            {
                if (systemDirs.Contains(parent)) return true;
                if (!dirParents.TryGetValue(parent, out var d)) return false;
                parent = d.Parent;
            }
            return false;
        }

        foreach (var (idx, p) in partials)
        {
            if (p.Base is not { } b) continue;
            var streams = new List<MftStream>(b.Streams);
            if (p.ExtStreams != null) streams.AddRange(p.ExtStreams);
            string name = b.Name ?? p.ExtName ?? $"#{idx}";
            long parentRef = b.Name != null ? b.ParentRef : p.ExtParent;
            long parentIdx = parentRef & 0xFFFFFFFFFFFF;

            uint mainType = b.IsDirectory ? MftParser.AttrIndexAllocation : MftParser.AttrData;
            string mainName = b.IsDirectory ? "$I30" : "";
            var main = streams.Where(s => s.Type == mainType && s.Name == mainName).OrderBy(s => s.StartVcn).ToList();
            var other = streams.Where(s => !(s.Type == mainType && s.Name == mainName)).OrderBy(s => s.Type).ThenBy(s => s.StartVcn).ToList();

            var mainExt = Extents.Compact(main.SelectMany(s => s.Runs).ToList());
            var otherExt = other.Count == 0 ? null : other.SelectMany(s => s.Runs).ToArray();
            if (mainExt.Length == 0 && otherExt == null) continue;

            ushort sflags = 0;
            long size = b.ResidentDataSize >= 0 ? b.ResidentDataSize : 0;
            foreach (var s in main)
            {
                sflags |= s.Flags;
                if (s.StartVcn == 0 && s.DataSize >= 0) size = s.DataSize;
            }

            var flags = FileFlags.None;
            if (b.IsDirectory) flags |= FileFlags.Directory;
            if ((sflags & 0x0001) != 0 || (b.Attributes & 0x800) != 0) flags |= FileFlags.Compressed;
            if ((sflags & 0x8000) != 0 || (b.Attributes & 0x200) != 0) flags |= FileFlags.Sparse;
            if ((sflags & 0x4000) != 0 || (b.Attributes & 0x4000) != 0) flags |= FileFlags.Encrypted;
            if ((b.Attributes & 0x400) != 0) flags |= FileFlags.Reparse;
            if (idx == 0) flags |= FileFlags.Mft;
            else if (idx < 24 || UnderSystem(parentIdx) || (parentIdx == VolumeModel.RootIndex && IsRootSystemFile(name)))
                flags |= FileFlags.Metafile;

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
            };
            f.Update();
            files.Add(f);
        }

        var model = new VolumeModel(_info, bitmap, files, zone) { ScanMethod = "MFT" };
        foreach (var (idx, d) in dirParents) model.AddDirectoryName(idx, d.Parent, d.Name);
        return model;
    }

    private static DateTime SafeTime(long ft)
    {
        try { return DateTime.FromFileTime(ft); } catch { return default; }
    }

    private static bool IsRootSystemFile(string name) =>
        name.Equals("pagefile.sys", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("hiberfil.sys", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("swapfile.sys", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("DumpStack.log.tmp", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Belegung direkt aus der NTFS-Systemdatei $Bitmap (Datensatz 6) lesen. Ausweg, wenn Windows FSCTL_GET_VOLUME_BITMAP
    /// verweigert (z. B. wegen des Xbox-Spielefilters gameflt auf Spielelaufwerken).
    /// </summary>
    public ClusterBitmap ReadVolumeBitmap(CancellationToken ct)
    {
        var mftRuns = ReadMftLayout();
        var runs = DataRunsOf(6, mftRuns);
        long total = _d.TotalClusters;
        var words = new ulong[(total + 63) / 64];
        var bytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes(words.AsSpan());
        long needed = (total + 7) / 8;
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
                {
                    if (type != MftParser.AttrData || seg == index) continue;
                    ReadVirtual(mftRuns, seg * _recSize, rb, _recSize, allowPartialCluster: true);
                    var s2 = new Span<byte>(rb, _recSize);
                    if (!MftParser.ApplyFixup(s2)) continue;
                    var rx = MftParser.Parse(s2, seg);
                    if (rx != null) segs.AddRange(rx.Streams.Where(s => s.Type == MftParser.AttrData && s.Name.Length == 0));
                }
            var runs = segs.GroupBy(s => s.StartVcn).Select(g => g.First()).OrderBy(s => s.StartVcn).SelectMany(s => s.Runs).ToList();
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
            var runs = segs.OrderBy(s => s.StartVcn).SelectMany(s => s.Runs).ToList();
            var attrList = AttributeListOf(r0);
            if (attrList != null)
            {
                foreach (var (type, seg, _) in attrList)
                {
                    if (type != MftParser.AttrData || seg == 0) continue;
                    byte* rb = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(_recSize, (int)_clusterSize), 4096);
                    try
                    {
                        ReadVirtual(runs, seg * _recSize, rb, _recSize, allowPartialCluster: true);
                        var s2 = new Span<byte>(rb, _recSize);
                        if (!MftParser.ApplyFixup(s2)) continue;
                        var rx = MftParser.Parse(s2, seg);
                        if (rx != null) segs.AddRange(rx.Streams.Where(s => s.Type == MftParser.AttrData && s.Name.Length == 0));
                    }
                    finally { NativeMemory.AlignedFree(rb); }
                }
                runs = segs.GroupBy(s => s.StartVcn).Select(g => g.First()).OrderBy(s => s.StartVcn).SelectMany(s => s.Runs).ToList();
            }
            if (runs.Count == 0) throw new InvalidDataException("MFT ohne Lauflisten");
            return runs;
        }
        finally { NativeMemory.AlignedFree(buf); }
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

    /// <summary>Liest einen Bereich der MFT über ihre Lage auf dem Laufwerk (die MFT kann selbst fragmentiert sein).</summary>
    private void ReadVirtual(List<Extent> runs, long vOfs, byte* dest, int length, bool allowPartialCluster = false)
    {
        int done = 0;
        while (done < length)
        {
            long vcn = (vOfs + done) / _clusterSize;
            long inCluster = (vOfs + done) % _clusterSize;
            var e = runs.FirstOrDefault(x => x.Vcn <= vcn && vcn < x.Vcn + x.Length);
            if (e.Length == 0 || e.IsVirtual) throw new InvalidDataException($"MFT-Bereich {vOfs + done} nicht zugeordnet");
            long clustersLeft = e.Vcn + e.Length - vcn;
            long phys = (e.Lcn + (vcn - e.Vcn)) * _clusterSize + inCluster;
            int n = (int)Math.Min(length - done, clustersLeft * _clusterSize - inCluster);
            if (inCluster != 0 || n % 512 != 0)
            {
                if (!allowPartialCluster && inCluster != 0) throw new InvalidDataException("MFT-Lesen nicht auf Clustergrenze");
                // über einen Clusterpuffer lesen
                byte* tmp = (byte*)NativeMemory.AlignedAlloc((nuint)_clusterSize, 4096);
                try
                {
                    long cstart = phys - inCluster;
                    _vol.ReadRaw(cstart, tmp, (int)_clusterSize);
                    int take = (int)Math.Min(n, _clusterSize - inCluster);
                    Buffer.MemoryCopy(tmp + inCluster, dest + done, take, take);
                    done += take;
                }
                finally { NativeMemory.AlignedFree(tmp); }
                continue;
            }
            _vol.ReadRaw(phys, dest + done, n);
            done += n;
        }
    }
}
