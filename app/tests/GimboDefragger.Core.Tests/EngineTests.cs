using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class EngineTests
{
    internal static SimVolume Aged(int seed = 7, long clusters = 400_000, int files = 2500, double fill = 0.6) =>
        SimDemo.Create(new SimDemo.Options { TotalClusters = clusters, Files = files, Seed = seed, Fill = fill });

    // Clusterzahl je Datei vor dem Lauf: danach muss jede Datei noch gleich groß sein (Modell und Simulation rechnen beide
    // mit Extents.Remap, ein Fehler dort fiele beim reinen Lagevergleich nicht auf)
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<VolumeModel, Dictionary<ulong, long>> SizeBefore = new();

    internal static (VolumeModel Model, DefragEngine Engine) Prepare(SimVolume vol, AppSettings? s = null)
    {
        s ??= new AppSettings();
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        model.BuildMap(2000);
        SizeBefore.AddOrUpdate(model, model.Files.ToDictionary(f => f.Id, f => Extents.CountClusters(vol.TruthOf(f.Id))));
        var engine = new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 };
        return (model, engine);
    }

    /// <summary>Lückenlose Dateireihenfolge: erstes Stück ab VCN 0, jedes weitere schließt an.</summary>
    internal static void AssertVcnsComplete(Extent[] ext, string name)
    {
        if (ext.Length == 0) return;
        Assert.True(ext[0].Vcn == 0, $"{name}: beginnt bei VCN {ext[0].Vcn}");
        for (int i = 1; i < ext.Length; i++)
            Assert.True(ext[i - 1].Vcn + ext[i - 1].Length == ext[i].Vcn, $"{name}: Lücke oder Überlappung bei VCN {ext[i].Vcn}");
    }

    /// <summary>Modell und Wirklichkeit müssen nach dem Lauf übereinstimmen.</summary>
    internal static void AssertConsistent(SimVolume vol, VolumeModel model)
    {
        Assert.Null(vol.Verify());
        SizeBefore.TryGetValue(model, out var sizes);
        foreach (var f in model.Files)
        {
            var truth = vol.TruthOf(f.Id);
            Assert.True(Extents.SameLayout(truth, f.Extents), $"Lage von {f.Name} weicht ab");
            AssertVcnsComplete(truth, f.Name);
            AssertVcnsComplete(f.Extents, f.Name);
            if (sizes != null && sizes.TryGetValue(f.Id, out long n))
                Assert.True(n == Extents.CountClusters(truth), $"{f.Name}: {n} Cluster vorher, {Extents.CountClusters(truth)} danach");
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
        Assert.True(n > 0, "nichts verschoben, die Karte wurde nie geprüft");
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
        Assert.NotEmpty(large);
        Assert.NotEmpty(boot);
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
        Assert.True(calls >= 3, "die fremde Verlegung fand nie statt");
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
        var (m0, _) = Prepare(vol);
        var mft = m0.Files.First(f => (f.Flags & FileFlags.Mft) != 0);
        var e = mft.Extents.Single();
        // MFT in drei Teilen: das erste bleibt (dahinter die Reserve), zwei kleine Stücke liegen in Lücken weiter hinten
        var runs = vol.ReadBitmap(CancellationToken.None).FreeRuns().Where(r => r.Length >= 32 && !vol.MftZone.Overlaps(r.Lcn, r.Length)).ToList();
        vol.Relocate(mft.Id, [e, new Extent(e.Length, runs[^1].Lcn, 32), new Extent(e.Length + 32, runs[^2].Lcn, 32)]);
        var before = vol.TruthOf(mft.Id);

        var (model, engine) = Prepare(vol); // AllowMftMove ist aus: Windows verweigert das Verschieben
        Assert.Equal(3, model.Files.First(f => (f.Flags & FileFlags.Mft) != 0).Fragments);
        var report = engine.Run(JobKind.MftOptimize, CancellationToken.None);
        AssertConsistent(vol, model);
        Assert.True(Extents.SameLayout(vol.TruthOf(mft.Id), before));
        Assert.Contains(report.Notes, n => n.Contains("nicht") || n.Contains("does not allow"));
        // die für den Versuch geliehene MFT-Reserve ist danach wieder tabu
        Assert.Equal(-1, model.Free.FirstFit(1, vol.MftZone.Lcn, vol.MftZone.End));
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

    /// <summary>Kleines Laufwerk von Hand: eine Datei in 8 Stücken, keine Lücke groß genug für das Ganze.</summary>
    internal static (SimVolume Vol, FileItem Big) NoGapForWholeFile()
    {
        var vol = new SimVolume(new VolumeInfo
        {
            Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 10_000, TotalBytes = 10_000 * 4096L, Media = MediaKind.Hdd,
        });
        ulong id = 100;
        FileItem Item(string name) => new() { Id = id++, ParentId = VolumeModel.RootIndex, Name = name, Modified = DateTime.Now };
        var big = Item("gross.bin");
        // 8 Stücke à 250 Cluster, dazwischen jeweils eine Fülldatei
        vol.AddFile(big, Enumerable.Range(0, 8).Select(i => new Extent(i * 250, i * 500, 250)).ToArray());
        for (int i = 0; i < 8; i++) vol.AddFile(Item($"fuell{i}.dat"), [new Extent(0, i * 500 + 250, 250)]);
        // Rest füllen bis auf drei Lücken (800, 700, 600): zusammen genug, einzeln zu klein für 2000 Cluster
        long[] gapStart = [5000, 6000, 7000];
        long[] gapLen = [800, 700, 600];
        long lcn = 4000;
        for (int g = 0; g <= 3; g++)
        {
            long end = g < 3 ? gapStart[g] : 10_000;
            if (end > lcn) vol.AddFile(Item($"block{g}.dat"), [new Extent(0, lcn, end - lcn)]);
            if (g < 3) lcn = gapStart[g] + gapLen[g];
        }
        vol.FinishSetup();
        return (vol, big);
    }

    [Fact]
    public void Defragment_joins_into_few_large_pieces_when_no_gap_fits()
    {
        var (vol, big) = NoGapForWholeFile();
        var (model, engine) = Prepare(vol);
        Assert.Equal(8, model.Files.First(f => f.Id == big.Id).Fragments);
        var report = engine.Run(JobKind.Defragment, CancellationToken.None);
        AssertConsistent(vol, model);
        int after = Extents.CountFragments(vol.TruthOf(big.Id));
        Assert.True(after <= 3, $"noch {after} Stücke");
        Assert.Contains(report.Notes, n => n.Contains("wenige große Stücke") || n.Contains("few large pieces"));
    }

    [Fact]
    public void Consolidate_scales_to_many_files()
    {
        var vol = Aged(seed: 41, clusters: 3_000_000, files: 60_000, fill: 0.55);
        var (model, engine) = Prepare(vol);
        long gapsBefore = model.ComputeStats().FreeGaps;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var report = engine.Run(JobKind.Consolidate, CancellationToken.None);
        sw.Stop();
        AssertConsistent(vol, model);
        long gapsAfter = model.ComputeStats().FreeGaps;
        Assert.True(gapsBefore > 1000, $"nur {gapsBefore} Lücken vorher");
        Assert.True(gapsAfter < gapsBefore / 4, $"Lücken {gapsBefore} -> {gapsAfter}");
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(60), $"Lücken schließen dauerte {sw.Elapsed}");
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
        FileItem? last = null;
        engine.AfterEachMove = f => last = f;
        var report = engine.Run(JobKind.Optimize, cts.Token);
        Assert.True(report.Cancelled);
        AssertConsistent(vol, model);
        // die Datei, bei der abgebrochen wurde, gilt nicht als gesperrt (außer sie ist es in der Simulation wirklich)
        Assert.NotNull(last);
        var stopped = last!;
        Assert.True(stopped.Movable || vol.AllFiles.First(x => x.Template.Id == stopped.Id).Locked, $"{stopped.Name} nach Abbruch gesperrt");

        // Weitermachen wie in der App nach Stoppen und Starten: derselbe Stand wie ohne Unterbrechung
        vol.BeforeMove = null;
        var again = new DefragEngine(vol, model, new AppSettings()) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 }.Run(JobKind.Optimize, CancellationToken.None);
        Assert.False(again.Cancelled);
        AssertConsistent(vol, model);
        var plainVol = Aged(seed: 13);
        var (plain, plainEngine) = Prepare(plainVol);
        plainEngine.Run(JobKind.Optimize, CancellationToken.None);
        long expected = plain.ComputeStats().FragmentedFiles;
        long got = model.ComputeStats().FragmentedFiles;
        Assert.True(got <= expected + 3, $"nach Fortsetzen {got} zersplittert, ohne Unterbrechung {expected}");
    }

    [Fact]
    public void Ssd_defrag_only_touches_heavily_fragmented_files()
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 2000, Media = MediaKind.Ssd, Seed = 2 });
        var s = new AppSettings { SsdMinFragments = 4 };
        var (model, engine) = Prepare(vol, s);
        var light = model.Files.Where(f => f.Movable && f.Fragments is > 1 and < 4).Select(f => (f.Id, f.Fragments)).ToList();
        // sonst prüft der Test nichts
        Assert.NotEmpty(light);
        Assert.Contains(model.Files, f => f.Movable && f.Fragments >= 4);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        AssertConsistent(vol, model);
        foreach (var (id, frags) in light)
            Assert.Equal(frags, Extents.CountFragments(vol.TruthOf(id)));
        Assert.DoesNotContain(model.Files, f => f.Movable && f.Fragments >= 4);
    }
}
