namespace GimboDefragger.Core.Model;

/// <summary>
/// Die Kästchen der Karte: das Laufwerk in gleich große Zellen geteilt, je Zelle die Anzahl Cluster pro Kategorie.
/// Wird beim Verschieben laufend nachgeführt; die Oberfläche liest über <see cref="Version"/>, ob neu gezeichnet werden muss.
/// </summary>
public sealed class ClusterMap
{
    private readonly long[] _counts;
    private volatile LcnRange[] _busy = [];
    private int _version;

    public ClusterMap(long totalClusters, int cells)
    {
        TotalClusters = Math.Max(1, totalClusters);
        cells = (int)Math.Clamp(cells, 1, TotalClusters);
        PerCell = (TotalClusters + cells - 1) / cells;
        Cells = (int)((TotalClusters + PerCell - 1) / PerCell);
        _counts = new long[Cells * ClusterKinds.Count];
    }

    public object Sync { get; } = new();

    public long TotalClusters { get; }

    public int Cells { get; }

    public long PerCell { get; }

    public int Version => Volatile.Read(ref _version);

    /// <summary>Gerade bearbeitete Bereiche (werden hervorgehoben).</summary>
    public LcnRange[] Busy
    {
        get => _busy;
        set { _busy = value; Interlocked.Increment(ref _version); }
    }

    public long CellStart(int cell) => cell * PerCell;

    public long CellLength(int cell) => Math.Min(PerCell, TotalClusters - cell * PerCell);

    public int CellOf(long lcn) => (int)Math.Clamp(lcn / PerCell, 0, Cells - 1);

    public long Count(int cell, ClusterKind kind) => _counts[cell * ClusterKinds.Count + (int)kind];

    /// <summary>Anzahl Cluster je Kategorie über alle Zellen.</summary>
    public long[] Totals()
    {
        var t = new long[ClusterKinds.Count];
        lock (Sync)
        {
            for (int c = 0; c < Cells; c++)
                for (int k = 0; k < ClusterKinds.Count; k++)
                    t[k] += _counts[c * ClusterKinds.Count + k];
        }
        return t;
    }

    public static ClusterMap Build(VolumeModel model, int cells)
    {
        var map = new ClusterMap(model.TotalClusters, cells);
        var zone = model.MftZone;
        foreach (var run in model.Bitmap.FreeRuns())
        {
            if (zone.Length > 0 && run.Overlaps(zone.Lcn, zone.Length))
            {
                long zs = Math.Max(run.Lcn, zone.Lcn), ze = Math.Min(run.End, zone.End);
                map.Add(run.Lcn, zs - run.Lcn, ClusterKind.Free, 1);
                map.Add(zs, ze - zs, ClusterKind.MftZone, 1);
                map.Add(ze, run.End - ze, ClusterKind.Free, 1);
            }
            else
            {
                map.Add(run.Lcn, run.Length, ClusterKind.Free, 1);
            }
        }
        foreach (var f in model.Files)
        {
            var kind = f.Kind;
            foreach (var e in f.Extents)
                if (!e.IsVirtual) map.Add(e.Lcn, e.Length, kind, 1);
            if (f.OtherExtents != null)
            {
                var other = kind == ClusterKind.Mft ? ClusterKind.Mft : (f.Flags & FileFlags.Metafile) != 0 ? ClusterKind.System : ClusterKind.File;
                foreach (var e in f.OtherExtents)
                    if (!e.IsVirtual) map.Add(e.Lcn, e.Length, other, 1);
            }
        }
        // Belegt, aber keiner Datei zugeordnet: Systembereiche (Bootsektor, gesperrte Metadaten …)
        for (int c = 0; c < map.Cells; c++)
        {
            long sum = 0;
            for (int k = 0; k < ClusterKinds.Count; k++) sum += map._counts[c * ClusterKinds.Count + k];
            long rest = map.CellLength(c) - sum;
            if (rest > 0) map._counts[c * ClusterKinds.Count + (int)ClusterKind.System] += rest;
        }
        return map;
    }

    private void Add(long lcn, long len, ClusterKind kind, int sign)
    {
        if (len <= 0) return;
        long end = Math.Min(lcn + len, TotalClusters);
        if (lcn < 0) lcn = 0;
        while (lcn < end)
        {
            int cell = (int)(lcn / PerCell);
            long cellEnd = Math.Min((cell + 1) * PerCell, end);
            long idx = cell * ClusterKinds.Count + (int)kind;
            long v = _counts[idx] + sign * (cellEnd - lcn);
            _counts[idx] = v < 0 ? 0 : v;
            lcn = cellEnd;
        }
    }

    /// <summary>Eine Datei hat ihre Lage oder Kategorie geändert.</summary>
    public void Update(IReadOnlyList<LcnRange> oldRanges, ClusterKind oldKind, IReadOnlyList<LcnRange> newRanges, ClusterKind newKind, LcnRange mftZone)
    {
        lock (Sync)
        {
            foreach (var r in oldRanges)
            {
                Add(r.Lcn, r.Length, oldKind, -1);
                AddFree(r, mftZone, 1);
            }
            foreach (var r in newRanges)
            {
                AddFree(r, mftZone, -1);
                Add(r.Lcn, r.Length, newKind, 1);
            }
        }
        Interlocked.Increment(ref _version);
    }

    /// <summary>Kategorie ändert sich ohne Verschieben.</summary>
    public void Recolor(IReadOnlyList<LcnRange> ranges, ClusterKind oldKind, ClusterKind newKind)
    {
        if (oldKind == newKind) return;
        lock (Sync)
        {
            foreach (var r in ranges)
            {
                Add(r.Lcn, r.Length, oldKind, -1);
                Add(r.Lcn, r.Length, newKind, 1);
            }
        }
        Interlocked.Increment(ref _version);
    }

    /// <summary>
    /// Eine Datei übernimmt Cluster, die laut Modell schon belegt waren (z. B. von einer inzwischen gelöschten Datei oder als
    /// „System“). „Frei“ bleibt unangetastet; umgebucht wird je Kästchen von „System“, soweit dort genug steht. Reicht das nicht,
    /// steht die Kategorie des Vorbesitzers bis zur nächsten Analyse etwas zu hoch. Die Summe je Kästchen und die freien
    /// Cluster stimmen aber weiter.
    /// </summary>
    public void Reassign(IReadOnlyList<LcnRange> ranges, ClusterKind newKind)
    {
        if (ranges.Count == 0) return;
        lock (Sync)
        {
            foreach (var r in ranges)
            {
                long lcn = Math.Max(0, r.Lcn), end = Math.Min(r.End, TotalClusters);
                while (lcn < end)
                {
                    int cell = (int)(lcn / PerCell);
                    long cellEnd = Math.Min((cell + 1) * PerCell, end);
                    long n = cellEnd - lcn;
                    int b = cell * ClusterKinds.Count;
                    if (newKind != ClusterKind.System)
                    {
                        long take = Math.Min(_counts[b + (int)ClusterKind.System], n);
                        _counts[b + (int)ClusterKind.System] -= take;
                        _counts[b + (int)newKind] += take;
                    }
                    lcn = cellEnd;
                }
            }
        }
        Interlocked.Increment(ref _version);
    }

    /// <summary>Ein freier Bereich ist unerwartet belegt (von Windows oder einem anderen Programm).</summary>
    public void MarkForeign(LcnRange r, LcnRange mftZone)
    {
        lock (Sync)
        {
            AddFree(r, mftZone, -1);
            Add(r.Lcn, r.Length, ClusterKind.System, 1);
        }
        Interlocked.Increment(ref _version);
    }

    private void AddFree(LcnRange r, LcnRange zone, int sign)
    {
        if (zone.Length > 0 && r.Overlaps(zone.Lcn, zone.Length))
        {
            long zs = Math.Max(r.Lcn, zone.Lcn), ze = Math.Min(r.End, zone.End);
            Add(r.Lcn, zs - r.Lcn, ClusterKind.Free, sign);
            Add(zs, ze - zs, ClusterKind.MftZone, sign);
            Add(ze, r.End - ze, ClusterKind.Free, sign);
        }
        else
        {
            Add(r.Lcn, r.Length, ClusterKind.Free, sign);
        }
    }

    /// <summary>
    /// Farbe einer Zelle: die vorherrschende belegte Kategorie (Fragmentiertes zählt doppelt, damit es auffällt);
    /// fast leere Zellen sind frei. <paramref name="fill"/> = belegter Anteil (0…1).
    /// </summary>
    public ClusterKind Dominant(int cell, out double fill)
    {
        int b = cell * ClusterKinds.Count;
        long len = CellLength(cell);
        long free = _counts[b + (int)ClusterKind.Free];
        long zone = _counts[b + (int)ClusterKind.MftZone];
        long used = Math.Max(0, len - free - zone);
        fill = len > 0 ? (double)used / len : 0;
        if (used * 50 < len) return zone > free ? ClusterKind.MftZone : ClusterKind.Free;
        ClusterKind best = ClusterKind.System;
        long bestScore = -1;
        for (int k = (int)ClusterKind.File; k < ClusterKinds.Count; k++)
        {
            if (k == (int)ClusterKind.MftZone) continue;
            long score = _counts[b + k];
            if (k == (int)ClusterKind.Fragmented) score *= 2;
            if (score > bestScore) { bestScore = score; best = (ClusterKind)k; }
        }
        return best;
    }
}
