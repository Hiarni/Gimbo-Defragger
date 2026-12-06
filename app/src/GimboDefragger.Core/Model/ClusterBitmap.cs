using System.Numerics;

namespace GimboDefragger.Core.Model;

/// <summary>Belegung des Laufwerks: ein Bit je Cluster, 1 = belegt.</summary>
public sealed class ClusterBitmap
{
    private readonly ulong[] _bits;

    /// <summary>Belegte Cluster innerhalb des Laufwerks, laufend in <see cref="Set"/> nachgeführt (FreeClusters ohne Durchzählen).</summary>
    private long _used;

    public ClusterBitmap(long clusters)
    {
        Length = clusters;
        _bits = new ulong[(clusters + 63) / 64];
        MarkTail();
        CountAll();
    }

    public ClusterBitmap(long clusters, ulong[] bits)
    {
        Length = clusters;
        _bits = bits;
        MarkTail();
        CountAll();
    }

    // Bits jenseits des Endes gelten als belegt (gehören nicht zum Laufwerk).
    private void MarkTail()
    {
        int rest = (int)(Length % 64);
        if (rest != 0 && _bits.Length > 0) _bits[^1] |= ~0UL << rest;
    }

    // Einmal zählen; die Bits jenseits des Endes (nach MarkTail alle gesetzt) gehören nicht dazu.
    private void CountAll()
    {
        long n = 0;
        foreach (var w in _bits) n += BitOperations.PopCount(w);
        _used = n - ((long)_bits.Length * 64 - Length);
    }

    public long Length { get; }

    public ClusterBitmap Clone() => new(Length, (ulong[])_bits.Clone());

    public bool this[long lcn] => (_bits[lcn >> 6] & (1UL << (int)(lcn & 63))) != 0;

    public void Set(long lcn, long count, bool used)
    {
        long end = Math.Min(lcn + count, Length);
        if (lcn < 0) lcn = 0;
        while (lcn < end)
        {
            int bit = (int)(lcn & 63);
            long word = lcn >> 6;
            int n = (int)Math.Min(64 - bit, end - lcn);
            ulong mask = n == 64 ? ~0UL : ((1UL << n) - 1) << bit;
            ulong old = _bits[word];
            ulong nw = used ? old | mask : old & ~mask;
            _used += BitOperations.PopCount(nw) - BitOperations.PopCount(old);
            _bits[word] = nw;
            lcn += n;
        }
    }

    public long CountUsed(long lcn, long count)
    {
        long end = Math.Min(lcn + count, Length);
        if (lcn < 0) lcn = 0;
        long used = 0;
        while (lcn < end)
        {
            int bit = (int)(lcn & 63);
            long word = lcn >> 6;
            int n = (int)Math.Min(64 - bit, end - lcn);
            ulong mask = n == 64 ? ~0UL : ((1UL << n) - 1) << bit;
            used += BitOperations.PopCount(_bits[word] & mask);
            lcn += n;
        }
        return used;
    }

    public bool IsFree(long lcn, long count) => lcn >= 0 && lcn + count <= Length && CountUsed(lcn, count) == 0;

    /// <summary>Alle freien Bereiche in aufsteigender Reihenfolge.</summary>
    public IEnumerable<LcnRange> FreeRuns()
    {
        long lcn = 0;
        while (lcn < Length)
        {
            long start = NextFree(lcn);
            if (start >= Length) yield break;
            long end = NextUsed(start);
            yield return new LcnRange(start, end - start);
            lcn = end;
        }
    }

    /// <summary>Teilt den Bereich in aufeinanderfolgende Stücke, die laut Belegung frei bzw. belegt sind.</summary>
    public IEnumerable<(LcnRange Range, bool Used)> Runs(long lcn, long count)
    {
        long end = Math.Min(lcn + count, Length);
        if (lcn < 0) lcn = 0;
        while (lcn < end)
        {
            bool used = this[lcn];
            long next = Math.Min(end, used ? NextFree(lcn) : NextUsed(lcn));
            yield return (new LcnRange(lcn, next - lcn), used);
            lcn = next;
        }
    }

    private long NextFree(long lcn)
    {
        while (lcn < Length)
        {
            long word = lcn >> 6;
            int bit = (int)(lcn & 63);
            ulong inv = ~_bits[word] & (~0UL << bit);
            if (inv != 0) return Math.Min(Length, (word << 6) + BitOperations.TrailingZeroCount(inv));
            lcn = (word + 1) << 6;
        }
        return Length;
    }

    private long NextUsed(long lcn)
    {
        while (lcn < Length)
        {
            long word = lcn >> 6;
            int bit = (int)(lcn & 63);
            ulong w = _bits[word] & (~0UL << bit);
            if (w != 0) return Math.Min(Length, (word << 6) + BitOperations.TrailingZeroCount(w));
            lcn = (word + 1) << 6;
        }
        return Length;
    }

    public long FreeClusters => Length - _used;
}
