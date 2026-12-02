namespace GimboDefragger.Core.Model;

/// <summary>
/// Sortierte Menge mit „größtes Element ≤ Schranke“ in O(log n) (Treap). SortedSet kann das nur über GetViewBetween,
/// und das zählt bei jedem Aufruf den ganzen Bereich durch – bei Hunderttausenden Dateien und Lücken viel zu langsam.
/// </summary>
public sealed class OrderedIndex<T>(IComparer<T> comparer)
{
    private sealed class Node(T value, int pri)
    {
        public readonly T Value = value;
        public readonly int Pri = pri;
        public Node? L;
        public Node? R;
    }

    private readonly IComparer<T> _cmp = comparer;
    private Node? _root;
    private uint _seed = 0x2545F491;

    public int Count { get; private set; }

    private int NextPri()
    {
        uint x = _seed;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        _seed = x;
        return (int)(x & 0x7FFFFFFF);
    }

    /// <summary>Teilt in (&lt; key) und (≥ key).</summary>
    private void Split(Node? t, T key, out Node? l, out Node? r)
    {
        if (t == null) { l = r = null; return; }
        if (_cmp.Compare(t.Value, key) < 0)
        {
            Split(t.R, key, out var a, out r);
            t.R = a;
            l = t;
        }
        else
        {
            Split(t.L, key, out l, out var b);
            t.L = b;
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
            return a;
        }
        b.L = Merge(a, b.L);
        return b;
    }

    public bool Contains(T value)
    {
        var t = _root;
        while (t != null)
        {
            int c = _cmp.Compare(value, t.Value);
            if (c == 0) return true;
            t = c < 0 ? t.L : t.R;
        }
        return false;
    }

    public bool Add(T value)
    {
        if (Contains(value)) return false;
        Split(_root, value, out var l, out var r);
        _root = Merge(Merge(l, new Node(value, NextPri())), r);
        Count++;
        return true;
    }

    public bool Remove(T value)
    {
        Node? parent = null, t = _root;
        while (t != null)
        {
            int c = _cmp.Compare(value, t.Value);
            if (c == 0) break;
            parent = t;
            t = c < 0 ? t.L : t.R;
        }
        if (t == null) return false;
        var merged = Merge(t.L, t.R);
        if (parent == null) _root = merged;
        else if (parent.L == t) parent.L = merged;
        else parent.R = merged;
        Count--;
        return true;
    }

    /// <summary>Größtes Element ≤ bound.</summary>
    public bool TryFloor(T bound, out T value)
    {
        Node? t = _root, best = null;
        while (t != null)
        {
            if (_cmp.Compare(t.Value, bound) <= 0) { best = t; t = t.R; }
            else t = t.L;
        }
        value = best != null ? best.Value : default!;
        return best != null;
    }
}
