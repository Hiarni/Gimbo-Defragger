namespace GimboDefragger.Core.Model;

/// <summary>Kennzahlen eines analysierten Laufwerks.</summary>
public sealed record VolumeStats
{
    public long Files { get; init; }
    public long Folders { get; init; }
    public long FragmentedFiles { get; init; }
    public long ExcessFragments { get; init; }
    public long FragmentedClusters { get; init; }
    public long FileClusters { get; init; }
    public long UsedClusters { get; init; }
    public long FreeClusters { get; init; }
    public long FreeGaps { get; init; }
    public long LargestGap { get; init; }
    public long MftClusters { get; init; }
    public long Unmovable { get; init; }
    public long ClusterSize { get; init; }

    /// <summary>Anteil der Daten, die in fragmentierten Dateien liegen (0…1).</summary>
    public double Fragmentation => FileClusters > 0 ? (double)FragmentedClusters / FileClusters : 0;

    /// <summary>Wie zersplittert der freie Platz ist: 0 = ein Stück, 1 = völlig verstreut.</summary>
    public double FreeSpaceFragmentation => FreeClusters > 0 ? 1 - (double)LargestGap / FreeClusters : 0;

    public long Bytes(long clusters) => clusters * ClusterSize;
}

/// <summary>Alles, was über ein Laufwerk bekannt ist: Belegung, freie Lücken, Dateien und die Karte.</summary>
public sealed class VolumeModel
{
    private readonly Dictionary<long, (long Parent, string Name)> _dirs = new();
    private ClusterMap? _map;

    public VolumeModel(VolumeInfo info, ClusterBitmap bitmap, List<FileItem> files, LcnRange mftZone)
    {
        Info = info;
        Bitmap = bitmap;
        Files = files;
        MftZone = mftZone;
        Free = FreeSpace.FromBitmap(bitmap, mftZone);
    }

    /// <summary>Wer das Modell ändert oder die Karte neu aufbaut, hält diese Sperre.</summary>
    public object Sync { get; } = new();

    public VolumeInfo Info { get; }

    public ClusterBitmap Bitmap { get; }

    /// <summary>Freie Lücken, in die verschoben werden darf (ohne MFT-Reserve).</summary>
    public FreeSpace Free { get; private set; }

    public List<FileItem> Files { get; }

    public LcnRange MftZone { get; }

    public long TotalClusters => Bitmap.Length;

    public ClusterMap? Map => _map;

    public DateTime AnalyzedAt { get; init; } = DateTime.Now;

    public TimeSpan AnalyzeTime { get; set; }

    /// <summary>Wie das Laufwerk eingelesen wurde ("MFT" oder "Verzeichnisse").</summary>
    public string ScanMethod { get; set; } = "";

    /// <summary>Hinweis zur Analyse (z. B. eingeschränkter Zugriff), leer wenn alles normal.</summary>
    public string Note { get; set; } = "";

    public ClusterMap BuildMap(int cells)
    {
        lock (Sync)
        {
            var m = ClusterMap.Build(this, cells);
            _map = m;
            return m;
        }
    }

    public void AddDirectoryName(long index, long parentIndex, string name) => _dirs[index] = (parentIndex, name);

    public const long RootIndex = 5;

    /// <summary>Vollständiger Pfad einer Datei.</summary>
    public string PathOf(FileItem f)
    {
        if (f.Path != null) return f.Path;
        var parts = new List<string> { f.Name };
        long idx = (long)(f.ParentId & 0xFFFFFFFFFFFF);
        int guard = 0;
        while (idx != RootIndex && guard++ < 512)
        {
            if (!_dirs.TryGetValue(idx, out var d)) { parts.Add("…"); break; }
            parts.Add(d.Name);
            idx = d.Parent;
        }
        parts.Reverse();
        return Info.Root.TrimEnd('\\') + "\\" + string.Join('\\', parts);
    }

    public VolumeStats ComputeStats()
    {
        lock (Sync)
        {
            long files = 0, folders = 0, fragFiles = 0, excess = 0, fragClusters = 0, fileClusters = 0, mft = 0, unmovable = 0;
            foreach (var f in Files)
            {
                if (f.IsDirectory) folders++; else files++;
                if ((f.Flags & FileFlags.Mft) != 0) { mft += f.Clusters; continue; }
                if ((f.Flags & FileFlags.Metafile) != 0) { unmovable += f.Clusters; continue; }
                fileClusters += f.Clusters;
                if (f.Fragments > 1)
                {
                    fragFiles++;
                    excess += f.Fragments - 1;
                    fragClusters += f.Clusters;
                }
            }
            long free = Bitmap.FreeClusters;
            return new VolumeStats
            {
                Files = files,
                Folders = folders,
                FragmentedFiles = fragFiles,
                ExcessFragments = excess,
                FragmentedClusters = fragClusters,
                FileClusters = fileClusters,
                UsedClusters = TotalClusters - free,
                FreeClusters = free,
                FreeGaps = Free.GapCount,
                LargestGap = Free.Largest,
                MftClusters = mft,
                Unmovable = unmovable,
                ClusterSize = Info.ClusterSize,
            };
        }
    }

    /// <summary>Die am stärksten fragmentierten Dateien.</summary>
    public List<FileItem> MostFragmented(int count)
    {
        lock (Sync)
        {
            return Files.Where(f => f.Fragments > 1)
                .OrderByDescending(f => f.Fragments).ThenByDescending(f => f.Clusters)
                .Take(count).ToList();
        }
    }

    /// <summary>Dateien, die Cluster im Bereich belegen (für die Anzeige beim Darüberfahren über ein Kästchen).</summary>
    public List<FileItem> FilesIn(long lcn, long len, int max = 50)
    {
        var res = new List<FileItem>();
        lock (Sync)
        {
            foreach (var f in Files)
            {
                if (Hits(f.Extents, lcn, len) || (f.OtherExtents != null && Hits(f.OtherExtents, lcn, len)))
                {
                    res.Add(f);
                    if (res.Count >= max) break;
                }
            }
        }
        return res;

        static bool Hits(Extent[] ext, long lcn, long len)
        {
            foreach (var e in ext)
                if (!e.IsVirtual && e.Lcn < lcn + len && lcn < e.End) return true;
            return false;
        }
    }

    /// <summary>Lage einer Datei hat sich geändert: Belegung, Lücken und Karte nachziehen.</summary>
    internal void ApplyNewLayout(FileItem f, Extent[] newExtents, ClusterKind oldKind, List<LcnRange>? releasedHint = null)
    {
        var oldRanges = Model.Extents.Physical(f.Extents);
        var newRanges = Model.Extents.Physical(newExtents);
        var freed = Model.Extents.Subtract(oldRanges, newRanges);
        var taken = Model.Extents.Subtract(newRanges, oldRanges);
        foreach (var r in freed)
        {
            Bitmap.Set(r.Lcn, r.Length, false);
            ReleaseOutsideZone(r);
        }
        foreach (var r in taken)
        {
            Bitmap.Set(r.Lcn, r.Length, true);
            Free.Occupy(r.Lcn, r.Length);
        }
        f.Extents = newExtents;
        f.Update();
        _map?.Update(freed, oldKind, taken, f.Kind, MftZone);
        // Unverändert gebliebene Teile bekommen ggf. eine neue Farbe (z. B. fragmentiert → optimiert)
        if (oldKind != f.Kind)
        {
            var kept = Model.Extents.Subtract(oldRanges, freed);
            _map?.Recolor(kept, oldKind, f.Kind);
        }
    }

    internal void ReleaseOutsideZone(LcnRange r)
    {
        var z = MftZone;
        if (z.Length > 0 && r.Overlaps(z.Lcn, z.Length))
        {
            if (r.Lcn < z.Lcn) Free.Release(r.Lcn, z.Lcn - r.Lcn);
            if (r.End > z.End) Free.Release(z.End, r.End - z.End);
        }
        else
        {
            Free.Release(r.Lcn, r.Length);
        }
    }

    /// <summary>Ein laut Modell freier Bereich ist in Wirklichkeit belegt.</summary>
    internal void MarkForeign(LcnRange r)
    {
        Bitmap.Set(r.Lcn, r.Length, true);
        Free.Occupy(r.Lcn, r.Length);
        _map?.MarkForeign(r, MftZone);
    }

    internal void SetFlags(FileItem f, FileFlags add, FileFlags remove = FileFlags.None)
    {
        var old = f.Kind;
        f.Flags = (f.Flags | add) & ~remove;
        if (old != f.Kind) _map?.Recolor(Model.Extents.Physical(f.Extents), old, f.Kind);
    }
}
