using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class EngineTests
{
    private static SimVolume Aged(int seed = 7, long clusters = 400_000, int files = 2500, double fill = 0.6) =>
        SimDemo.Create(new SimDemo.Options { TotalClusters = clusters, Files = files, Seed = seed, Fill = fill });

    private static (VolumeModel Model, DefragEngine Engine) Prepare(SimVolume vol, AppSettings? s = null)
    {
        s ??= new AppSettings();
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        model.BuildMap(2000);
        var engine = new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 };
        return (model, engine);
    }

    /// <summary>Modell und Wirklichkeit müssen nach dem Lauf übereinstimmen.</summary>
    private static void AssertConsistent(SimVolume vol, VolumeModel model)
    {
        Assert.Null(vol.Verify());
        foreach (var f in model.Files)
        {
            var truth = vol.TruthOf(f.Id);
            Assert.True(Extents.SameLayout(truth, f.Extents), $"Lage von {f.Name} weicht ab");
        }
        var real = vol.ReadBitmap(CancellationToken.None);
        for (long i = 0; i < real.Length; i += 1)
            if (real[i] != model.Bitmap[i]) Assert.Fail($"Belegung weicht ab bei {i}");
        // Karte: Summe der Kategorien = Laufwerk
        Assert.Equal(model.TotalClusters, model.Map!.Totals().Sum());
    }

    [Fact]
    public void Map_stays_in_step_with_model()
    {
        var vol = Aged(seed: 11);
        var (model, engine) = Prepare(vol);
        int n = 0;
        engine.AfterEachMove = f =>
        {
            n++;
            var live = model.Map!.Totals();
            var fresh = ClusterMap.Build(model, model.Map.Cells).Totals();
            Assert.True(live.SequenceEqual(fresh), $"Karte weicht nach Schritt {n} ({f.Name}, {f.Kind}) ab: live [{string.Join(",", live)}] neu [{string.Join(",", fresh)}]");
        };
        engine.Run(JobKind.Optimize, CancellationToken.None);
    }

    [Fact]
    public void Demo_volume_is_aged_and_fragmented()
    {
        var vol = Aged();
        var (model, _) = Prepare(vol);
        var st = model.ComputeStats();
        Assert.True(st.FragmentedFiles > 50, $"nur {st.FragmentedFiles} fragmentierte Dateien von {st.Files}, Lücken {st.FreeGaps}");
        Assert.True(st.FreeGaps > 30, $"nur {st.FreeGaps} Lücken");
        Assert.Null(vol.Verify());
    }

    [Fact]
    public void Defragment_joins_all_fragmented_files()
    {
        var vol = Aged();
        var (model, engine) = Prepare(vol);
        var before = model.ComputeStats();
        var report = engine.Run(JobKind.Defragment, CancellationToken.None);
        var after = model.ComputeStats();
        AssertConsistent(vol, model);
        Assert.False(report.Cancelled);
        Assert.True(report.FilesMoved > 0);
        // übrig bleiben nur gesperrte Dateien
        Assert.All(model.Files.Where(f => f.Fragments > 1), f => Assert.False(f.Movable, $"{f.Name}: {f.Fragments} Fragmente, {f.Clusters} Cluster, größte Lücke {model.Free.Largest}, Hinweise: {string.Join(" | ", report.Notes)}"));
        Assert.True(after.FragmentedFiles < before.FragmentedFiles / 10 + 5, $"{before.FragmentedFiles} -> {after.FragmentedFiles}");
    }

    [Fact]
    public void Optimize_consolidates_free_space()
    {
        var vol = Aged(seed: 11);
        var (model, engine) = Prepare(vol);
        var before = model.ComputeStats();
        var report = engine.Run(JobKind.Optimize, CancellationToken.None);
        var after = model.ComputeStats();
        AssertConsistent(vol, model);
        Assert.True(after.FreeGaps < before.FreeGaps / 5, $"Lücken {before.FreeGaps} -> {after.FreeGaps}");
        Assert.True(after.LargestGap > before.LargestGap, "größte Lücke wächst");
        Assert.True(after.FragmentedFiles <= 5, $"noch {after.FragmentedFiles} fragmentiert");
        Assert.True(report.FilesMoved > 0);
    }

    [Fact]
    public void Optimize_puts_cold_large_files_behind_and_boot_files_in_front()
    {
        var vol = Aged(seed: 3);
        var s = new AppSettings { LargeFileMb = 8, ColdDays = 0 };
        var (model, engine) = Prepare(vol, s);
        engine.Run(JobKind.Optimize, CancellationToken.None);
        AssertConsistent(vol, model);
        var large = model.Files.Where(f => (f.Flags & FileFlags.Large) != 0 && f.Movable).ToList();
        var boot = model.Files.Where(f => (f.Flags & FileFlags.Boot) != 0 && f.Movable).ToList();
        if (large.Count > 0 && boot.Count > 0)
            Assert.True(boot.Average(f => (double)f.FirstLcn) < large.Average(f => (double)f.FirstLcn));
    }

    [Fact]
    public void Survives_checkpoint_delays_and_outside_changes()
    {
        var vol = Aged(seed: 5);
        vol.CheckpointEvery = 4;
        var (model, engine) = Prepare(vol);
        // Ein anderes Programm verlegt zwischendurch eine Datei, die die Engine kennt
        var victim = model.Files.First(f => f.Movable && f.Fragments > 1);
        int calls = 0;
        vol.BeforeMove = v =>
        {
            if (++calls != 3) return;
            var bm = v.ReadBitmap(CancellationToken.None);
            var run = bm.FreeRuns().Last(r => r.Length >= victim.Clusters && !v.MftZone.Overlaps(r.Lcn, r.Length));
            v.Relocate(victim.Id, [new Extent(0, run.Lcn, victim.Clusters)]);
        };
        engine.Run(JobKind.Optimize, CancellationToken.None);
        // Auf dem Laufwerk überschneidet sich nichts, und alle Dateien außer der fremd verlegten kennt das Modell richtig
        Assert.Null(vol.Verify());
        foreach (var f in model.Files.Where(f => f.Id != victim.Id))
            Assert.True(Extents.SameLayout(vol.TruthOf(f.Id), f.Extents), f.Name);
    }

    [Fact]
    public void Consolidate_only_closes_gaps()
    {
        var vol = Aged(seed: 17);
        var (model, engine) = Prepare(vol);
        var before = model.ComputeStats();
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        var after = model.ComputeStats();
        AssertConsistent(vol, model);
        Assert.True(after.FreeGaps < before.FreeGaps / 3, $"Lücken {before.FreeGaps} -> {after.FreeGaps}");
    }

    [Fact]
    public void Boot_optimize_moves_boot_files_forward_in_order()
    {
        var vol = Aged(seed: 19);
        var (model, engine) = Prepare(vol);
        var boot = model.Files.Where(f => (f.Flags & FileFlags.Boot) != 0 && f.Movable).ToList();
        Assert.NotEmpty(boot);
        engine.BootOrder = boot.Select(f => model.PathOf(f)).Reverse().ToList();
        double before = boot.Average(f => (double)f.FirstLcn);
        engine.Run(JobKind.BootOptimize, CancellationToken.None);
        AssertConsistent(vol, model);
        Assert.True(boot.Average(f => (double)f.FirstLcn) < before);
        Assert.All(boot.Where(f => f.Movable), f => Assert.True(f.Fragments <= 1, f.Name));
    }

    [Fact]
    public void Mft_optimize_reports_when_refused()
    {
        var vol = Aged(seed: 23);
        var (model, engine) = Prepare(vol);
        var report = engine.Run(JobKind.MftOptimize, CancellationToken.None);
        AssertConsistent(vol, model);
        Assert.NotEmpty(report.Notes);
    }

    [Fact]
    public void Mft_join_uses_the_reserve_right_behind_it()
    {
        var vol = Aged(seed: 29);
        vol.AllowMftMove = true;
        var (m0, _) = Prepare(vol);
        var mft = m0.Files.First(f => (f.Flags & FileFlags.Mft) != 0);
        var e = mft.Extents.Single();
        long tail = Math.Min(64, e.Length / 2);
        var gap = vol.ReadBitmap(CancellationToken.None).FreeRuns().Last(r => r.Length >= tail && !vol.MftZone.Overlaps(r.Lcn, r.Length));
        vol.Relocate(mft.Id, [new Extent(0, e.Lcn, e.Length - tail), new Extent(e.Length - tail, gap.End - tail, tail)]);

        var (model, engine) = Prepare(vol);
        Assert.Equal(2, model.Files.First(f => (f.Flags & FileFlags.Mft) != 0).Fragments);
        var report = engine.Run(JobKind.MftOptimize, CancellationToken.None);
        AssertConsistent(vol, model);
        var after = vol.TruthOf(mft.Id);
        Assert.Equal(1, Extents.CountFragments(after));
        Assert.Equal(e.Lcn, after[0].Lcn);
        Assert.Contains(report.Notes, n => n.Contains("ein Stück") || n.Contains("into one"));
    }

    [Fact]
    public void Dry_run_changes_nothing_on_disk()
    {
        var vol = Aged(seed: 9);
        var s = new AppSettings { DryRun = true };
        var (model, engine) = Prepare(vol, s);
        var truthBefore = model.Files.ToDictionary(f => f.Id, f => vol.TruthOf(f.Id));
        var report = engine.Run(JobKind.Optimize, CancellationToken.None);
        Assert.True(report.DryRun);
        Assert.True(report.FilesMoved > 0);
        Assert.Equal(0, vol.MoveCalls);
        foreach (var (id, ext) in truthBefore) Assert.Equal(ext, vol.TruthOf(id));
    }

    [Fact]
    public void Cancel_leaves_a_consistent_state()
    {
        var vol = Aged(seed: 13);
        var (model, engine) = Prepare(vol);
        using var cts = new CancellationTokenSource();
        int calls = 0;
        vol.BeforeMove = _ => { if (++calls == 40) cts.Cancel(); };
        var report = engine.Run(JobKind.Optimize, cts.Token);
        Assert.True(report.Cancelled);
        AssertConsistent(vol, model);
    }

    [Fact]
    public void Ssd_defrag_only_touches_heavily_fragmented_files()
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 2000, Media = MediaKind.Ssd, Seed = 2 });
        var s = new AppSettings { SsdMinFragments = 4 };
        var (model, engine) = Prepare(vol, s);
        var light = model.Files.Where(f => f.Movable && f.Fragments is > 1 and < 4).Select(f => (f.Id, f.Fragments)).ToList();
        engine.Run(JobKind.Defragment, CancellationToken.None);
        AssertConsistent(vol, model);
        foreach (var (id, frags) in light)
            Assert.Equal(frags, Extents.CountFragments(vol.TruthOf(id)));
        Assert.DoesNotContain(model.Files, f => f.Movable && f.Fragments >= 4);
    }
}
