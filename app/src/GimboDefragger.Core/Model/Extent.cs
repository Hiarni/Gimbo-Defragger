namespace GimboDefragger.Core.Model;

/// <summary>Ein zusammenhängendes Stück einer Datei: ab <see cref="Vcn"/> (in der Datei) liegen <see cref="Length"/> Cluster ab <see cref="Lcn"/> (auf dem Laufwerk).</summary>
public readonly record struct Extent(long Vcn, long Lcn, long Length)
{
    /// <summary>Lcn -1 = Lücke ohne Speicher (sparse oder komprimiert).</summary>
    public bool IsVirtual => Lcn < 0;

    public long End => Lcn + Length;
}

/// <summary>Bereich auf dem Laufwerk (Cluster).</summary>
public readonly record struct LcnRange(long Lcn, long Length)
{
    public long End => Lcn + Length;

    public bool Overlaps(long lcn, long length) => Lcn < lcn + length && lcn < End;

    /// <summary>Teile vor, in und hinter zone (z. B. der MFT-Reserve); ein fehlender Teil hat Länge 0. Ohne Überschneidung: alles „davor“.</summary>
    public (LcnRange Before, LcnRange Inside, LcnRange After) SplitAround(LcnRange zone)
    {
        if (zone.Length <= 0 || !Overlaps(zone.Lcn, zone.Length)) return (this, default, default);
        long zs = Math.Max(Lcn, zone.Lcn), ze = Math.Min(End, zone.End);
        return (new LcnRange(Lcn, zs - Lcn), new LcnRange(zs, ze - zs), new LcnRange(ze, End - ze));
    }
}

public static class Extents
{
    /// <summary>Anzahl Fragmente: physisch zusammenhängende Stücke der belegten Cluster in Dateireihenfolge.</summary>
    public static int CountFragments(ReadOnlySpan<Extent> extents)
    {
        int n = 0;
        long next = -1;
        foreach (var e in extents)
        {
            if (e.IsVirtual || e.Length <= 0) continue;
            if (e.Lcn != next) n++;
            next = e.End;
        }
        return n;
    }

    /// <summary>Zusammenhängende Läufe wie bei <see cref="CountFragments"/>: Summe der Läufe unter <paramref name="limit"/> Clustern und der längste.</summary>
    public static (long Small, long Largest) Pieces(ReadOnlySpan<Extent> extents, long limit)
    {
        long small = 0, largest = 0, run = 0, next = -1;
        foreach (var e in extents)
        {
            if (e.IsVirtual || e.Length <= 0) continue;
            if (e.Lcn != next && run > 0)
            {
                if (run < limit) small += run;
                largest = Math.Max(largest, run);
                run = 0;
            }
            run += e.Length;
            next = e.End;
        }
        if (run > 0)
        {
            if (run < limit) small += run;
            largest = Math.Max(largest, run);
        }
        return (small, largest);
    }

    public static long CountClusters(ReadOnlySpan<Extent> extents)
    {
        long n = 0;
        foreach (var e in extents)
            if (!e.IsVirtual) n += e.Length;
        return n;
    }

    public static bool SameLayout(ReadOnlySpan<Extent> a, ReadOnlySpan<Extent> b)
    {
        var x = Physical(a);
        var y = Physical(b);
        if (x.Count != y.Count) return false;
        for (int i = 0; i < x.Count; i++)
            if (x[i] != y[i]) return false;
        return true;
    }

    /// <summary>Belegte Bereiche nach LCN sortiert und zusammengefasst.</summary>
    public static List<LcnRange> Physical(ReadOnlySpan<Extent> extents)
    {
        var list = new List<LcnRange>(extents.Length);
        foreach (var e in extents)
            if (!e.IsVirtual && e.Length > 0) list.Add(new LcnRange(e.Lcn, e.Length));
        return Normalize(list);
    }

    public static List<LcnRange> Normalize(List<LcnRange> list)
    {
        if (list.Count <= 1) return list;
        list.Sort((p, q) => p.Lcn.CompareTo(q.Lcn));
        var res = new List<LcnRange>(list.Count);
        var cur = list[0];
        for (int i = 1; i < list.Count; i++)
        {
            var r = list[i];
            if (r.Lcn <= cur.End) cur = new LcnRange(cur.Lcn, Math.Max(cur.End, r.End) - cur.Lcn);
            else { res.Add(cur); cur = r; }
        }
        res.Add(cur);
        return res;
    }

    /// <summary>Lage nach Verschieben von [vcn, vcn+count) nach newLcn; null, wenn der Bereich nicht ganz belegt ist (Lücken ohne Speicher sind nicht verschiebbar).</summary>
    public static Extent[]? Remap(ReadOnlySpan<Extent> extents, long vcn, long count, long newLcn)
    {
        long end = vcn + count;
        var res = new List<Extent>(extents.Length + 2);
        long covered = 0;
        bool inserted = false;
        foreach (var e in extents)
        {
            long es = e.Vcn, ee = e.Vcn + e.Length;
            if (ee <= vcn || es >= end)
            {
                if (es >= end && !inserted) { res.Add(new Extent(vcn, newLcn, count)); inserted = true; }
                res.Add(e);
                continue;
            }
            if (e.IsVirtual) return null;
            if (es < vcn) res.Add(new Extent(es, e.Lcn, vcn - es));
            long os = Math.Max(es, vcn), oe = Math.Min(ee, end);
            covered += oe - os;
            if (!inserted) { res.Add(new Extent(vcn, newLcn, count)); inserted = true; }
            if (ee > end) res.Add(new Extent(end, e.Lcn + (end - es), ee - end));
        }
        if (covered != count) return null;
        return Compact(res);
    }

    /// <summary>
    /// Wie <see cref="Remap"/> für viele Schritte (nach VCN sortiert, ohne Überschneidung) in einem Durchgang; null, wenn ein
    /// Schritt nicht ganz auf belegten Stücken liegt (dann einzeln umrechnen).
    /// </summary>
    public static Extent[]? RemapAll(ReadOnlySpan<Extent> extents, List<Extent> steps)
    {
        var res = new List<Extent>(extents.Length + steps.Count * 2);
        long need = 0, covered = 0;
        foreach (var s in steps) need += s.Length;
        int j = 0;
        bool added = false;
        foreach (var e in extents)
        {
            long cur = e.Vcn, ee = e.Vcn + e.Length;
            while (j < steps.Count && steps[j].Vcn < ee)
            {
                var s = steps[j];
                long send = s.Vcn + s.Length;
                if (send <= cur) return null;
                if (e.IsVirtual) return null;
                if (s.Vcn > cur) { res.Add(new Extent(cur, e.Lcn + (cur - e.Vcn), s.Vcn - cur)); cur = s.Vcn; }
                if (!added) { res.Add(s); added = true; }
                long oe = Math.Min(ee, send);
                covered += oe - cur;
                cur = oe;
                if (send > ee) break;
                j++;
                added = false;
            }
            if (cur == e.Vcn) res.Add(e);
            else if (cur < ee) res.Add(new Extent(cur, e.Lcn + (cur - e.Vcn), ee - cur));
        }
        return covered == need && j == steps.Count ? Compact(res) : null;
    }

    /// <summary>Fasst aufeinanderfolgende, physisch anschließende Stücke zusammen.</summary>
    public static Extent[] Compact(List<Extent> list)
    {
        var res = new List<Extent>(list.Count);
        foreach (var e in list)
        {
            if (e.Length <= 0) continue;
            if (res.Count > 0)
            {
                var p = res[^1];
                bool contiguous = p.Vcn + p.Length == e.Vcn &&
                    ((p.IsVirtual && e.IsVirtual) || (!p.IsVirtual && !e.IsVirtual && p.End == e.Lcn));
                if (contiguous) { res[^1] = p with { Length = p.Length + e.Length }; continue; }
            }
            res.Add(e.IsVirtual ? e with { Lcn = -1 } : e);
        }
        return res.ToArray();
    }

    /// <summary>a ohne b (beide normalisiert).</summary>
    public static List<LcnRange> Subtract(List<LcnRange> a, List<LcnRange> b)
    {
        var res = new List<LcnRange>();
        int j = 0;
        foreach (var r in a)
        {
            long start = r.Lcn, end = r.End;
            while (j < b.Count && b[j].End <= start) j++;
            int k = j;
            while (start < end)
            {
                if (k >= b.Count || b[k].Lcn >= end) { res.Add(new LcnRange(start, end - start)); break; }
                var c = b[k];
                if (c.Lcn > start) res.Add(new LcnRange(start, c.Lcn - start));
                start = Math.Max(start, c.End);
                k++;
            }
        }
        return res;
    }
}
