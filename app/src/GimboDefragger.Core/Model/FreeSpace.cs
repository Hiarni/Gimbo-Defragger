namespace GimboDefragger.Core.Model;

/// <summary>
/// Freie Lücken des Laufwerks als balancierter Suchbaum (Treap) nach Startcluster. Jeder Knoten kennt die größte Lücke
/// in seinem Teilbaum, so finden "erste passende Lücke ab X" und "letzte passende Lücke" in O(log n), auch bei Millionen Lücken.
/// </summary>
public sealed class FreeSpace
{
    private sealed class Node(long start, long len, int pri)
    {
        public long Start = start;
        public long Len = len;
        public long Max = len;
        public readonly int Pri = pri;
        public Node? L;
        public Node? R;
        public long End => Start + Len;
    }

    private Node? _root;
    private uint _seed = 0x9E3779B9;

    public long TotalFree { get; private set; }

    public int GapCount { get; private set; }

    public long Largest => _root?.Max ?? 0;

    /// <summary>Lücken aus der Belegung; der reservierte Bereich (MFT-Reserve) zählt nicht als frei.</summary>
    public static FreeSpace FromBitmap(ClusterBitmap bitmap, LcnRange? reserved = null)
    {
        var fs = new FreeSpace();
        foreach (var run in bitmap.FreeRuns())
        {
            if (reserved is { Length: > 0 } z && run.Overlaps(z.Lcn, z.Length))
            {
                if (run.Lcn < z.Lcn) fs.Release(run.Lcn, z.Lcn - run.Lcn);
                if (run.End > z.End) fs.Release(z.End, run.End - z.End);
            }
            else
            {
                fs.Release(run.Lcn, run.Length);
            }
        }
        return fs;
    }

    private int NextPri()
    {
        // xorshift: deterministisch, damit Läufe reproduzierbar sind
        uint x = _seed;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        _seed = x;
        return (int)(x & 0x7FFFFFFF);
    }

    private static long M(Node? n) => n?.Max ?? 0;

    private static void Up(Node n) => n.Max = Math.Max(n.Len, Math.Max(M(n.L), M(n.R)));

    private static void Split(Node? t, long key, out Node? l, out Node? r)
    {
        if (t == null) { l = r = null; return; }
        if (t.Start < key)
        {
            Split(t.R, key, out var a, out r);
            t.R = a;
            Up(t);
            l = t;
        }
        else
        {
            Split(t.L, key, out l, out var b);
            t.L = b;
            Up(t);
            r = t;
        }
    }

    private static Node? Merge(Node? a, Node? b)
    {
        if (a == null) return b;
        if (b == null) return a;
        if (a.Pri > b.Pri)
        {
            a.R = Merge(a.R, b);
            Up(a);
            return a;
        }
        b.L = Merge(a, b.L);
        Up(b);
        return b;
    }

    private void InsertNode(long start, long len)
    {
        Split(_root, start, out var l, out var r);
        _root = Merge(Merge(l, new Node(start, len, NextPri())), r);
        TotalFree += len;
        GapCount++;
    }

    private void RemoveNode(Node n)
    {
        long start = n.Start, len = n.Len;
        Split(_root, start, out var l, out var r);
        Split(r, start + 1, out _, out var r2);
        _root = Merge(l, r2);
        TotalFree -= len;
        GapCount--;
    }

    /// <summary>Lücke mit dem größten Start ≤ lcn.</summary>
    private Node? Floor(long lcn)
    {
        Node? t = _root, best = null;
        while (t != null)
        {
            if (t.Start <= lcn) { best = t; t = t.R; }
            else t = t.L;
        }
        return best;
    }

    /// <summary>Lücke mit dem kleinsten Start ≥ lcn.</summary>
    private Node? Ceil(long lcn)
    {
        Node? t = _root, best = null;
        while (t != null)
        {
            if (t.Start >= lcn) { best = t; t = t.L; }
            else t = t.R;
        }
        return best;
    }

    /// <summary>Bereich wird frei (berührt oder überschneidet er vorhandene Lücken, werden sie vereinigt).</summary>
    public void Release(long lcn, long len)
    {
        if (len <= 0) return;
        long start = lcn, end = lcn + len;
        var p = Floor(start);
        if (p != null && p.End >= start)
        {
            start = p.Start;
            end = Math.Max(end, p.End);
            RemoveNode(p);
        }
        while (true)
        {
            var s = Ceil(start);
            if (s == null || s.Start > end) break;
            end = Math.Max(end, s.End);
            RemoveNode(s);
        }
        InsertNode(start, end - start);
    }

    /// <summary>Bereich wird belegt; er muss ganz in einer Lücke liegen.</summary>
    public bool Allocate(long lcn, long len)
    {
        if (len <= 0) return true;
        var g = Floor(lcn);
        if (g == null || g.End < lcn + len) return false;
        long gs = g.Start, ge = g.End;
        RemoveNode(g);
        if (lcn > gs) InsertNode(gs, lcn - gs);
        if (ge > lcn + len) InsertNode(lcn + len, ge - (lcn + len));
        return true;
    }

    /// <summary>Entfernt alles Freie innerhalb des Bereichs (Abgleich mit der Wirklichkeit).</summary>
    public void Occupy(long lcn, long len)
    {
        if (len <= 0) return;
        long end = lcn + len;
        var p = Floor(lcn);
        if (p != null && p.End > lcn)
        {
            long ps = p.Start, pe = p.End;
            RemoveNode(p);
            if (ps < lcn) InsertNode(ps, lcn - ps);
            if (pe > end) { InsertNode(end, pe - end); return; }
        }
        while (true)
        {
            var s = Ceil(lcn);
            if (s == null || s.Start >= end) break;
            long se = s.End;
            RemoveNode(s);
            if (se > end) { InsertNode(end, se - end); break; }
        }
    }

    public bool IsFree(long lcn, long len)
    {
        var g = Floor(lcn);
        return g != null && g.End >= lcn + len;
    }

    /// <summary>Niedrigste Startposition ≥ minLcn, an der <paramref name="need"/> Cluster frei sind und die bis maxEnd endet; -1 wenn keine.</summary>
    public long FirstFit(long need, long minLcn = 0, long maxEnd = long.MaxValue)
    {
        if (need <= 0) return -1;
        var g = Floor(minLcn);
        if (g != null && g.End > minLcn && g.End - minLcn >= need)
            return minLcn + need <= maxEnd ? minLcn : -1;
        var n = LeftmostFit(_root, minLcn, need);
        if (n == null || n.Start + need > maxEnd) return -1;
        return n.Start;
    }

    private static Node? LeftmostFit(Node? t, long minLcn, long need)
    {
        while (t != null && t.Max >= need)
        {
            if (t.Start < minLcn) { t = t.R; continue; }
            var left = LeftmostFit(t.L, minLcn, need);
            if (left != null) return left;
            if (t.Len >= need) return t;
            t = t.R;
        }
        return null;
    }

    /// <summary>Höchste Position (am Ende einer Lücke), an der need Cluster frei sind, Start ≥ minLcn; -1 wenn keine.</summary>
    public long LastFit(long need, long minLcn = 0)
    {
        if (need <= 0) return -1;
        var t = _root;
        Node? found = null;
        while (t != null && t.Max >= need)
        {
            if (M(t.R) >= need) { t = t.R; continue; }
            if (t.Len >= need) { found = t; break; }
            t = t.L;
        }
        if (found == null) return -1;
        long start = found.End - need;
        return start >= minLcn ? start : -1;
    }

    /// <summary>Die Lücke, die lcn enthält oder als nächste danach beginnt.</summary>
    public LcnRange? GapAtOrAfter(long lcn)
    {
        var g = Floor(lcn);
        if (g != null && g.End > lcn) return new LcnRange(g.Start, g.Len);
        var n = Ceil(lcn);
        return n == null ? null : new LcnRange(n.Start, n.Len);
    }

    /// <summary>Lücken in aufsteigender Reihenfolge (Momentaufnahme).</summary>
    public List<LcnRange> ToList()
    {
        var list = new List<LcnRange>(GapCount);
        var stack = new Stack<Node>();
        var t = _root;
        while (t != null || stack.Count > 0)
        {
            while (t != null) { stack.Push(t); t = t.L; }
            t = stack.Pop();
            list.Add(new LcnRange(t.Start, t.Len));
            t = t.R;
        }
        return list;
    }
}
