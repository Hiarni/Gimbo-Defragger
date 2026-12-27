namespace GimboDefragger.Core.Model;

public sealed record VolumeStats
{
    public long Files { get; init; }
    public long Folders { get; init; }
    public long FragmentedFiles { get; init; }
    public long ExcessFragments { get; init; }
    public long FragmentedClusters { get; init; }
    /// <summary>Davon verschiebbar (nicht ausgeschlossen, gesperrt, komprimiert); null = unbekannt (Werte von Windows), dann gilt <see cref="FragmentedClusters"/>.</summary>
    public long? MovableFragmentedClusters { get; init; }
    public long FileClusters { get; init; }
    public long FreeClusters { get; init; }
    /// <summary>Freier Platz ohne MFT-Reserve, also der Platz, auf den sich Lücken und größte Lücke beziehen (0 = unbekannt).</summary>
    public long FreeUsable { get; init; }
    public long FreeGaps { get; init; }
    public long LargestGap { get; init; }
    public long MftClusters { get; init; }
    public long Unmovable { get; init; }
    public long ClusterSize { get; init; }

    /// <summary>Anteil der Daten, die in fragmentierten Dateien liegen (0…1).</summary>
    public double Fragmentation => FileClusters > 0 ? (double)FragmentedClusters / FileClusters : 0;

    /// <summary>Behebbarer Anteil für Automatik und Empfehlung (nur verschiebbare Dateien), gleicher Nenner wie <see cref="Fragmentation"/>.</summary>
    public double ActionableFragmentation => FileClusters > 0 ? (double)(MovableFragmentedClusters ?? FragmentedClusters) / FileClusters : 0;

    /// <summary>Wie zersplittert der freie Platz ist: 0 = ein Stück, 1 = völlig verstreut. Ohne MFT-Reserve, wie die Lücken.</summary>
    public double FreeSpaceFragmentation
    {
        get
        {
            long free = FreeUsable > 0 ? FreeUsable : FreeClusters;
            return free > 0 ? Math.Clamp(1 - (double)LargestGap / free, 0, 1) : 0;
        }
    }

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

    /// <summary>Dateien und Ordner ohne Cluster außerhalb der MFT (leer oder ganz in der MFT): ohne Eintrag, nur für die Anzeige gezählt.</summary>
    public long BareFiles { get; init; }
    public long BareFolders { get; init; }

    /// <summary>Wer das Modell ändert oder die Karte neu aufbaut, hält diese Sperre.</summary>
    public object Sync { get; } = new();

    public VolumeInfo Info { get; }

    /// <summary>Ab dieser Größe (64 MB, wie Windows) zählt ein Stück nicht mehr als Zersplitterung.</summary>
    public long BigPiece => Math.Max(1, (64L << 20) / Math.Max(1, Info.ClusterSize));

    /// <summary>
    /// Bleibt, wie sie ist (außer der Nutzer wählt sie): in kleinen Stücken liegen höchstens 10 % und weniger als 64 MB, z. B. eine gewachsene
    /// VM-Datei oder eine Datei aus lauter großen Stücken. Ganz neu schreiben brächte nichts Spürbares; zählt deshalb nicht für die Automatik.
    /// </summary>
    public bool LeftAsIs(FileItem f) => LeftAsIs(f, Extents.Pieces(f.Extents, BigPiece).Small);

    private bool LeftAsIs(FileItem f, long small) => f.Fragments > 1 && small * 10 <= f.Clusters && small < BigPiece;

    public ClusterBitmap Bitmap { get; }

    /// <summary>Freie Lücken, in die verschoben werden darf (ohne MFT-Reserve).</summary>
    public FreeSpace Free { get; private set; }

    public List<FileItem> Files { get; }

    public LcnRange MftZone { get; }

    public long TotalClusters => Bitmap.Length;

    public ClusterMap? Map => _map;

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

    public string PathOf(FileItem f) => f.Path ?? PathOf(f.ParentId, f.Name);

    /// <summary>Alle Pfade einer Datei, der angezeigte zuerst (mehrere nur bei harten Links).</summary>
    public IEnumerable<string> PathsOf(FileItem f) =>
        f.OtherNames == null ? [PathOf(f)] : f.OtherNames.Select(n => PathOf(n.ParentId, n.Name)).Prepend(PathOf(f));

    public string PathOf(ulong parentId, string name)
    {
        var parts = new List<string> { name };
        long idx = (long)(parentId & 0xFFFFFFFFFFFF);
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
            long files = 0, folders = 0, fragFiles = 0, excess = 0, fragClusters = 0, movableFrag = 0, fileClusters = 0, mft = 0, unmovable = 0;
            long big = BigPiece;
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
                    // wie Windows: Stücke ab 64 MB zählen nicht (eine gewachsene VM-Datei zählt mit ihrem kleinen Rest, nicht ganz)
                    long small = Extents.Pieces(f.Extents, big).Small;
                    fragClusters += small;
                    if (f.Movable && !LeftAsIs(f, small)) movableFrag += small;
                }
            }
            long free = Bitmap.FreeClusters;
            return new VolumeStats
            {
                Files = files + BareFiles,
                Folders = folders + BareFolders,
                FragmentedFiles = fragFiles,
                ExcessFragments = excess,
                FragmentedClusters = fragClusters,
                MovableFragmentedClusters = movableFrag,
                FileClusters = fileClusters,
                FreeClusters = free,
                FreeUsable = Free.TotalFree,
                FreeGaps = Free.GapCount,
                LargestGap = Free.Largest,
                MftClusters = mft,
                Unmovable = unmovable,
                ClusterSize = Info.ClusterSize,
            };
        }
    }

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
    // shortcut: geht unter der Sperre alle Dateien durch (bei Millionen Dateien einige 10 ms je Tooltip, ein Lauf wartet so lange);
    // ein Index nach Lage lohnt erst, wenn das spürbar ruckelt. Kästchen nur mit System auszulassen ginge nicht: dort stehen gesperrte Dateien.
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
    internal void ApplyNewLayout(FileItem f, Extent[] newExtents, ClusterKind oldKind)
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
        // nach Änderung von außen können neue Cluster laut Modell noch belegt sein (gelöschte Datei): nicht von „frei“ abziehen
        var takenFree = new List<LcnRange>(taken.Count);
        List<LcnRange>? takenUsed = null;
        foreach (var r in taken)
        {
            foreach (var (part, used) in Bitmap.Runs(r.Lcn, r.Length))
                if (used) (takenUsed ??= new()).Add(part); else takenFree.Add(part);
            Bitmap.Set(r.Lcn, r.Length, true);
            Free.Occupy(r.Lcn, r.Length);
        }
        f.Extents = newExtents;
        f.Update();
        _map?.Update(freed, oldKind, takenFree, f.Kind, MftZone);
        if (takenUsed != null) _map?.Reassign(takenUsed, f.Kind);
        // Unverändert gebliebene Teile bekommen ggf. eine neue Farbe (z. B. fragmentiert → optimiert)
        if (oldKind != f.Kind)
        {
            var kept = Model.Extents.Subtract(oldRanges, freed);
            _map?.Recolor(kept, oldKind, f.Kind);
        }
    }

    internal void ReleaseOutsideZone(LcnRange r)
    {
        var (before, _, after) = r.SplitAround(MftZone);
        if (before.Length > 0) Free.Release(before.Lcn, before.Length);
        if (after.Length > 0) Free.Release(after.Lcn, after.Length);
    }

    /// <summary>Laut Modell frei, in Wirklichkeit belegt; schon als belegt geführte Teile bleiben (sonst doppelt in der Karte).</summary>
    internal void MarkForeign(LcnRange r)
    {
        foreach (var (part, used) in Bitmap.Runs(r.Lcn, r.Length).ToList())
        {
            if (used) continue;
            Bitmap.Set(part.Lcn, part.Length, true);
            _map?.MarkForeign(part, MftZone);
        }
        Free.Occupy(r.Lcn, r.Length);
    }

    internal void SetFlags(FileItem f, FileFlags add, FileFlags remove = FileFlags.None)
    {
        var old = f.Kind;
        f.Flags = (f.Flags | add) & ~remove;
        if (old != f.Kind) _map?.Recolor(Model.Extents.Physical(f.Extents), old, f.Kind);
    }
}
