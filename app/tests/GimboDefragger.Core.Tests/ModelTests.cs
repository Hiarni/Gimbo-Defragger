using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;

namespace GimboDefragger.Core.Tests;

public class FreeSpaceTests
{
    [Fact]
    public void Matches_brute_force_under_random_operations()
    {
        const int N = 3000;
        var rng = new Random(1);
        var used = new bool[N];
        var fs = new FreeSpace();
        fs.Release(0, N);
        for (int step = 0; step < 4000; step++)
        {
            int op = rng.Next(4);
            if (op == 0)
            {
                long need = 1 + rng.Next(40);
                long min = rng.Next(N);
                long at = fs.FirstFit(need, min);
                Assert.Equal(BruteFirst(used, need, min), at);
                if (at >= 0)
                {
                    Assert.True(fs.Allocate(at, need));
                    for (long i = at; i < at + need; i++) used[i] = true;
                }
            }
            else if (op == 1)
            {
                long need = 1 + rng.Next(40);
                long at = fs.LastFit(need);
                Assert.Equal(BruteLast(used, need), at);
            }
            else if (op == 2)
            {
                // zufälligen belegten Bereich freigeben
                long s = rng.Next(N), len = 1 + rng.Next(30);
                len = Math.Min(len, N - s);
                bool all = true;
                for (long i = s; i < s + len; i++) all &= used[i];
                if (!all) continue;
                fs.Release(s, len);
                for (long i = s; i < s + len; i++) used[i] = false;
            }
            else
            {
                long s = rng.Next(N), len = Math.Min(1 + rng.Next(30), N - s);
                fs.Occupy(s, len);
                for (long i = s; i < s + len; i++) used[i] = true;
            }
            if (step % 97 == 0) AssertSame(used, fs);
        }
        AssertSame(used, fs);
    }

    [Fact]
    public void Building_from_the_bitmap_in_one_pass_matches_inserting_each_gap()
    {
        var rng = new Random(11);
        for (int round = 0; round < 300; round++)
        {
            int n = 1 + rng.Next(400);
            var used = new bool[n];
            for (int i = 0; i < n; i++) used[i] = rng.Next(3) == 0;
            var bm = new ClusterBitmap(n);
            for (int i = 0; i < n; i++) if (used[i]) bm.Set(i, 1, true);
            LcnRange? reserve = rng.Next(3) == 0 ? new LcnRange(rng.Next(n), 1 + rng.Next(40)) : null;
            if (reserve is { } z) for (long i = z.Lcn; i < Math.Min(n, z.End); i++) used[i] = true;

            var fast = FreeSpace.FromBitmap(bm, reserve);
            AssertSame(used, fast);
            // dieselben Antworten wie der Baum aus einzeln eingefügten Lücken
            var slow = new FreeSpace();
            foreach (var g in fast.ToList()) slow.Release(g.Lcn, g.Length);
            for (int need = 1; need < 20; need += 3)
            {
                long min = rng.Next(n);
                Assert.Equal(slow.FirstFit(need, min), fast.FirstFit(need, min));
                Assert.Equal(slow.LastFit(need, min), fast.LastFit(need, min));
                Assert.Equal(slow.LastFit(need, 0, min + need), fast.LastFit(need, 0, min + need));
            }
            // danach weiter ändern: der Baum bleibt gültig
            long s = rng.Next(n), len = Math.Min(1 + rng.Next(20), n - s);
            fast.Occupy(s, len);
            for (long i = s; i < s + len; i++) used[i] = true;
            AssertSame(used, fast);
        }
        // nicht aufsteigend oder sich berührend: wie bisher einzeln, mit Zusammenfassen
        var odd = FreeSpace.FromSorted([new LcnRange(10, 5), new LcnRange(15, 3), new LcnRange(2, 2)]);
        Assert.Equal([new LcnRange(2, 2), new LcnRange(10, 8)], odd.ToList());
    }

    private static void AssertSame(bool[] used, FreeSpace fs)
    {
        var gaps = fs.ToList();
        var expect = new List<LcnRange>();
        for (int i = 0; i < used.Length;)
        {
            if (used[i]) { i++; continue; }
            int j = i;
            while (j < used.Length && !used[j]) j++;
            expect.Add(new LcnRange(i, j - i));
            i = j;
        }
        Assert.Equal(expect, gaps);
        Assert.Equal(expect.Sum(g => g.Length), fs.TotalFree);
        Assert.Equal(expect.Count, fs.GapCount);
        Assert.Equal(expect.Count == 0 ? 0 : expect.Max(g => g.Length), fs.Largest);
    }

    private static long BruteFirst(bool[] used, long need, long min)
    {
        for (long s = min; s + need <= used.Length; s++)
        {
            bool ok = true;
            for (long i = s; i < s + need && ok; i++) ok = !used[i];
            if (ok) return s;
        }
        return -1;
    }

    private static long BruteLast(bool[] used, long need)
    {
        for (long s = used.Length - need; s >= 0; s--)
        {
            bool ok = true;
            for (long i = s; i < s + need && ok; i++) ok = !used[i];
            if (ok) return s;
        }
        return -1;
    }
}

public class ExtentTests
{
    [Fact]
    public void Fragments_ignore_sparse_and_join_contiguous()
    {
        Extent[] e = [new(0, 100, 4), new(4, -1, 12), new(16, 104, 4), new(20, 500, 2)];
        Assert.Equal(2, Extents.CountFragments(e));
        Assert.Equal(10, Extents.CountClusters(e));
    }

    [Fact]
    public void Remap_moves_range_across_extents()
    {
        Extent[] e = [new(0, 100, 10), new(10, 300, 10)];
        var r = Extents.Remap(e, 5, 10, 1000)!;
        Assert.Equal([new Extent(0, 100, 5), new Extent(5, 1000, 10), new Extent(15, 305, 5)], r);
        var whole = Extents.Remap(e, 0, 20, 50)!;
        Assert.Equal([new Extent(0, 50, 20)], whole);
        Assert.Null(Extents.Remap(e, 15, 10, 0)); // über das Ende hinaus
    }

    [Fact]
    public void Remap_refuses_sparse_ranges()
    {
        Extent[] e = [new(0, 100, 4), new(4, -1, 4)];
        Assert.Null(Extents.Remap(e, 2, 4, 900));
    }

    [Fact]
    public void Subtract_ranges()
    {
        var a = new List<LcnRange> { new(0, 10), new(20, 10) };
        var b = new List<LcnRange> { new(5, 20) };
        Assert.Equal([new LcnRange(0, 5), new LcnRange(25, 5)], Extents.Subtract(a, b));
    }

    [Fact]
    public void Bitmap_counts_and_runs()
    {
        var bm = new ClusterBitmap(200);
        bm.Set(10, 70, true);
        bm.Set(150, 3, true);
        Assert.Equal(73, bm.CountUsed(0, 200));
        Assert.Equal([new LcnRange(0, 10), new LcnRange(80, 70), new LcnRange(153, 47)], bm.FreeRuns().ToList());
        Assert.True(bm.IsFree(80, 70));
        Assert.False(bm.IsFree(79, 2));
    }
}

public class ClassifierTests
{
    [Theory]
    [InlineData(@"D:\VMs\*", @"D:\VMs\win.vhdx", true)]
    [InlineData(@"D:\VMs", @"D:\VMs\a\b.vhdx", true)]
    [InlineData(@"D:\VMs", @"D:\VMsX\b.vhdx", false)]
    [InlineData("*.vhdx", @"C:\x\y.VHDX", true)]
    [InlineData("*.vhdx", @"C:\x\y.vhd", false)]
    [InlineData("pagefile.sys", @"C:\pagefile.sys", true)]
    public void Exclusion_patterns(string pattern, string path, bool match) =>
        Assert.Equal(match, Classifier.ToRegex(pattern).IsMatch(path));
}
