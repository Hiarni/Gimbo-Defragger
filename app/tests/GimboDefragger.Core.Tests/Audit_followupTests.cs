using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Nachlauf der Prüfung: Querverweise und Befunde der Gegenleser (Lücken suchen, Ablehnungen, Verläufe, Schätzung).</summary>
public class Audit_followupTests
{
    private static VolumeInfo Info(long total = 10_000, MediaKind media = MediaKind.Hdd) => new()
    {
        Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096L, Media = media,
    };

    private static ulong _id = 1000;

    private static FileItem Item(string name, long clusters = 0, DateTime? modified = null) =>
        new() { Id = Interlocked.Increment(ref _id), ParentId = VolumeModel.RootIndex, Name = name, Size = clusters * 4096, Modified = modified ?? DateTime.Now };

    private static FileItem Modeled(string name, params Extent[] extents)
    {
        var f = Item(name, extents.Sum(e => e.Length));
        f.Extents = extents;
        f.Update();
        return f;
    }

    // ---------------- Freie Lücken ----------------

    private static FreeSpace Gaps(params (long Lcn, long Len)[] gaps)
    {
        var fs = new FreeSpace();
        foreach (var (l, n) in gaps) fs.Release(l, n);
        return fs;
    }

    [Fact]
    public void Last_fit_below_a_limit_takes_the_part_before_it_or_an_earlier_gap()
    {
        var fs = Gaps((100, 50), (500, 20), (900, 100));
        Assert.Equal(920, fs.LastFit(30, 0, 950));  // hinterste Lücke ragt über die Grenze: ihr Teil davor
        Assert.Equal(120, fs.LastFit(30, 0, 910));  // davor zu klein, die 20er auch: weiter vorn
        Assert.Equal(900, fs.LastFit(10, 0, 910));
        Assert.Equal(500, fs.LastFit(20, 200, 910));
        Assert.Equal(-1, fs.LastFit(30, 130, 910)); // passt nur vor minLcn
        Assert.Equal(970, fs.LastFit(30, 0, long.MaxValue));
        Assert.Equal(fs.LastFit(30, 0), fs.LastFit(30, 0, long.MaxValue));
    }

    [Fact]
    public void Last_fit_and_largest_gaps_agree_with_a_plain_search()
    {
        var rng = new Random(11);
        var bm = new ClusterBitmap(20_000);
        bm.Set(0, 20_000, true);
        for (int i = 0; i < 400; i++)
        {
            long l = rng.Next(20_000), n = 1 + rng.Next(120);
            bm.Set(l, Math.Min(n, 20_000 - l), false);
        }
        var fs = FreeSpace.FromBitmap(bm);
        var all = fs.ToList();
        for (int i = 0; i < 300; i++)
        {
            long need = 1 + rng.Next(150), min = rng.Next(20_000), max = rng.Next(20_000) + 1;
            long expect = -1;
            foreach (var g in all)
            {
                long s = Math.Min(g.End, max) - need;
                if (s >= g.Lcn && s >= min) expect = Math.Max(expect, s);
            }
            Assert.Equal(expect, fs.LastFit(need, min, max));
        }
        foreach (int k in new[] { 1, 3, 10, all.Count + 5 })
        {
            var want = all.Select(g => g.Length).OrderByDescending(x => x).Take(k).ToList();
            var got = fs.LargestGaps(k);
            Assert.Equal(want, got.Select(g => g.Length).ToList());
            Assert.All(got, g => Assert.Contains(g, all));
        }
    }

    // ---------------- Ablehnungen durch NTFS ----------------

    [Fact]
    public void Freshly_freed_target_waits_for_the_checkpoint_instead_of_locking_the_file()
    {
        // vorn eine Lücke für a; danach wird a's alte Stelle mit der Lücke dahinter frei, und b passt genau hinein
        var vol = new SimVolume(Info()) { CheckpointEvery = 3, WindowsErrors = true };
        vol.Reserve(0, 16);
        var a = vol.AddFile(Item("a.bin", 50), [new Extent(0, 66, 50)]);
        var b = vol.AddFile(Item("b.bin", 100), [new Extent(0, 166, 100)]);
        vol.AddFile(Item("rest.bin", 30), [new Extent(0, 400, 30)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        var report = engine.Run(JobKind.Consolidate, CancellationToken.None);
        Assert.Null(vol.Verify());
        var mb = model.Files.Single(f => f.Id == b.Id);
        Assert.Equal(0, (int)(mb.Flags & FileFlags.Locked));
        Assert.Equal(66, vol.TruthOf(b.Id)[0].Lcn);
        Assert.Equal(16, vol.TruthOf(a.Id)[0].Lcn);
        Assert.Equal(0, report.FilesSkipped);
        Assert.Equal(196, model.Free.GapAtOrAfter(0)!.Value.Lcn); // vorn lückenlos: a, b, rest
        Assert.True(vol.MoveCalls > 3, "b hätte auf den Prüfpunkt warten müssen");
    }

    [Fact]
    public void Free_target_refused_outside_fresh_space_still_means_a_locked_file()
    {
        var vol = new SimVolume(Info()) { CheckpointEvery = 3, WindowsErrors = true };
        vol.Reserve(0, 16);
        var locked = vol.AddFile(Item("offen.bin", 100), [new Extent(0, 1000, 50), new Extent(50, 3000, 50)], locked: true);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        long free = model.ComputeStats().FreeClusters;
        long calls = vol.MoveCalls;
        var report = engine.Run(JobKind.Defragment, CancellationToken.None);
        var m = model.Files.Single(f => f.Id == locked.Id);
        Assert.NotEqual(0, (int)(m.Flags & FileFlags.Locked));
        Assert.Equal(1, report.FilesSkipped);
        Assert.Equal(free, model.ComputeStats().FreeClusters); // kein Ziel als belegt gebucht
        Assert.Equal(1, vol.MoveCalls - calls);                // nicht gewartet und wiederholt
    }

    [Fact]
    public void Without_bitmap_a_refusing_file_costs_one_step_and_then_counts_as_locked()
    {
        var vol = new SimVolume(Info(20_000)) { CheckpointEvery = 3, BitmapBlocked = true };
        vol.Reserve(0, 16);
        var bad = vol.AddFile(Item("efs.bin", 400), [new Extent(0, 1000, 200), new Extent(200, 5000, 200)], locked: true);
        var good = vol.AddFile(Item("spiel.pak", 400), [new Extent(0, 7000, 200), new Extent(200, 9000, 200)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        long free = model.ComputeStats().FreeClusters;
        engine.Run(JobKind.Optimize, CancellationToken.None);
        Assert.Null(vol.Verify());
        Assert.NotEqual(0, (int)(model.Files.Single(f => f.Id == bad.Id).Flags & FileFlags.Locked));
        Assert.Equal(1, model.Files.Single(f => f.Id == good.Id).Fragments);
        // höchstens ein abgelehnter Schritt (ChunkClusters = 1000) gilt als fremd belegt, nicht je Phase eine Lücke
        long lost = free - model.ComputeStats().FreeClusters;
        Assert.True(lost <= 200, $"{lost} Cluster als belegt verbucht");
    }

    [Fact]
    public void File_deleted_during_the_run_is_released_not_locked()
    {
        var vol = new SimVolume(Info()) { CheckpointEvery = 0 };
        vol.Reserve(0, 16);
        var tmp = vol.AddFile(Item("cache.tmp", 100), [new Extent(0, 2000, 50), new Extent(50, 4000, 50)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        long free = model.ComputeStats().FreeClusters;
        // ein anderes Programm löscht die Datei, nachdem die Engine ihre Lage geprüft hat
        vol.BeforeMove = v => v.RemoveFile(tmp.Id);
        var report = engine.Run(JobKind.Defragment, CancellationToken.None);
        var m = model.Files.Single(f => f.Id == tmp.Id);
        Assert.Equal(0, (int)(m.Flags & FileFlags.Locked));
        Assert.Equal(0, m.Clusters);
        Assert.Equal(free + 100, model.ComputeStats().FreeClusters);
        Assert.Equal(0, report.FilesSkipped);
        Assert.Equal(model.TotalClusters, model.Map!.Totals().Sum());
    }

    [Fact]
    public void File_deleted_between_analysis_and_run_is_released_not_locked()
    {
        var vol = new SimVolume(Info()) { CheckpointEvery = 0 };
        vol.Reserve(0, 16);
        var tmp = vol.AddFile(Item("cache.tmp", 100), [new Extent(0, 2000, 50), new Extent(50, 4000, 50)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        long free = model.ComputeStats().FreeClusters;
        vol.RemoveFile(tmp.Id); // Papierkorb geleert, bevor der Lauf beginnt
        var report = engine.Run(JobKind.Defragment, CancellationToken.None);
        var m = model.Files.Single(f => f.Id == tmp.Id);
        Assert.Equal(0, (int)(m.Flags & FileFlags.Locked));
        Assert.Equal(0, m.Clusters);
        Assert.Equal(free + 100, model.ComputeStats().FreeClusters);
        Assert.Equal(0, report.FilesSkipped);
    }

    [Fact]
    public void Move_errors_leave_the_reason_open_when_ntfs_refuses_a_free_target()
    {
        const int denied = 5, other = 1117;
        Assert.Equal(MoveResult.Refused, WindowsVolume.MapMoveError(denied, true, () => throw new InvalidOperationException()));
        Assert.Equal(MoveResult.Refused, WindowsVolume.MapMoveError(denied, false, () => true));
        Assert.Equal(MoveResult.TargetBusy, WindowsVolume.MapMoveError(denied, false, () => false));
        Assert.Equal(MoveResult.Failed, WindowsVolume.MapMoveError(other, true, () => true));
    }

    // ---------------- Schätzung, Automatik, Einordnung ----------------

    [Fact]
    public void Growth_estimate_on_ssd_matches_what_optimize_really_does()
    {
        var two = Modeled("zwei.bin", new Extent(0, 1000, 50), new Extent(50, 2000, 50));
        var many = Modeled("viele.bin", Enumerable.Range(0, 30).Select(i => new Extent(i * 10, 3000 + i * 20, 10)).ToArray());
        var bm = new ClusterBitmap(10_000);
        foreach (var f in new[] { two, many })
            foreach (var e in f.Extents) bm.Set(e.Lcn, e.Length, true);
        var m = new VolumeModel(Info(media: MediaKind.Ssd), bm, [two, many], default);
        var s = new AppSettings { SsdMinFragments = 20, HddConsolidate = true, HddLargeToEnd = true };
        var o = ShadowCopies.Estimate(m, s, JobKind.Optimize);
        Assert.Equal(GrowthBound.About, o.Bound); // auf SSDs wird nichts umsortiert
        Assert.Equal(300 * 4096L, o.Bytes);       // nur die stark zersplitterte Datei
        Assert.Equal(o, ShadowCopies.Estimate(m, s, JobKind.Defragment));
    }

    [Fact]
    public void Automation_ignores_fragmentation_it_cannot_fix()
    {
        var info = Info() with { FileSystem = "NTFS" };
        var s = new AppSettings { AutoMinFragmentation = 3, HddConsolidate = false };
        var stuck = new VolumeStats { FileClusters = 1000, FragmentedClusters = 300, MovableFragmentedClusters = 0 };
        Assert.Null(AutoPlan.Choose(info, stuck, s));
        Assert.Equal(JobKind.Optimize, AutoPlan.Choose(info, stuck with { MovableFragmentedClusters = 100 }, s));
    }

    [Fact]
    public void Raising_the_large_file_limit_removes_the_large_mark()
    {
        var big = Modeled("film.mkv", new Extent(0, 1000, 768)); // 3 MB
        big.Size = 768 * 4096L;
        var bm = new ClusterBitmap(10_000);
        bm.Set(1000, 768, true);
        var m = new VolumeModel(Info(), bm, [big], default);
        m.BuildMap(100);
        Classifier.ApplyLarge(m, new AppSettings { LargeFileMb = 2 });
        Assert.NotEqual(0, (int)(big.Flags & FileFlags.Large));
        Assert.Equal(768, m.Map!.Totals()[(int)ClusterKind.Large]);
        Classifier.ApplyLarge(m, new AppSettings { LargeFileMb = 100 });
        Assert.Equal(0, (int)(big.Flags & FileFlags.Large));
        Assert.Equal(0, m.Map.Totals()[(int)ClusterKind.Large]);
        Assert.True(m.Map.Totals().SequenceEqual(ClusterMap.Build(m, m.Map.Cells).Totals()));
    }

    // ---------------- Verläufe ----------------

    [Fact]
    public void Pruned_entries_also_leave_the_backup_and_clearing_removes_damaged_copies()
    {
        string dir = Path.Combine(Path.GetTempPath(), "gimbo-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string file = Path.Combine(dir, "history.json");
            SafeFile.Write(file, "alt");
            SafeFile.Write(file, "alt und neu");
            Assert.Equal("alt", File.ReadAllText(SafeFile.BackupOf(file)));
            SafeFile.Write(file, "neu", dropOld: true);
            Assert.Equal("neu", File.ReadAllText(SafeFile.BackupOf(file)));

            SafeFile.KeepDamaged(file);
            File.WriteAllText(Path.Combine(dir, "anderes.json.defekt-1"), "bleibt");
            Assert.NotEmpty(Directory.GetFiles(dir, "history.json*.defekt-*"));
            SafeFile.Delete(file);
            Assert.Empty(Directory.GetFiles(dir, "history.json*"));
            Assert.True(File.Exists(Path.Combine(dir, "anderes.json.defekt-1")));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void After_an_eviction_the_next_file_waits_long_enough_for_the_freed_space()
    {
        // vorn eine kleine Lücke, dahinter x; nichts passt hinein, also weicht x nach hinten aus. y ragt dann in die gerade frei
        // gewordenen Cluster von x; NTFS gibt sie erst nach dem nächsten Prüfpunkt her (hier nach 10 Verschiebe-Aufrufen).
        // Früher gab Gimbo nach 7 Versuchen auf und ließ y für den ganzen Durchgang liegen
        var vol = new SimVolume(Info()) { CheckpointEvery = 10, WindowsErrors = true };
        vol.Reserve(0, 16);
        var x = vol.AddFile(Item("x.bin", 50), [new Extent(0, 26, 50)]);
        var y = vol.AddFile(Item("y.bin", 55), [new Extent(0, 2000, 55)]);
        vol.FinishSetup();
        var (_, engine) = EngineTests.Prepare(vol);
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        Assert.Null(vol.Verify());
        Assert.True(vol.TruthOf(y.Id)[0].Lcn < 2000, $"y bei {vol.TruthOf(y.Id)[0].Lcn}, x bei {vol.TruthOf(x.Id)[0].Lcn}, Aufrufe {vol.MoveCalls}");
    }

    [Fact]
    public void A_file_windows_refuses_for_its_own_reason_gets_only_one_second_chance_per_pass()
    {
        // Blöcke aus kleiner Lücke, ausweichender Datei und gesperrtem Trenner: jede Lücke wächst in gerade frei gewordene
        // Cluster, und die gesperrte große Datei passt jedes Mal am besten. Windows lehnt sie immer ab (Zugriff verweigert);
        // ohne Grenze kostete jede Lücke die volle Wartezeit (13 Versuche)
        var vol = new SimVolume(Info()) { CheckpointEvery = 0, WindowsErrors = true };
        vol.Reserve(0, 16);
        long at = 16;
        for (int i = 0; i < 6; i++)
        {
            at += 10;
            vol.AddFile(Item($"weicht{i}.bin", 50), [new Extent(0, at, 50)]);
            at += 50;
            vol.AddFile(Item($"trenner{i}.bin", 2), [new Extent(0, at, 2)], locked: true);
            at += 2;
        }
        var stur = vol.AddFile(Item("stur.bin", 55), [new Extent(0, 6000, 55)], locked: true);
        vol.FinishSetup();
        var (_, engine) = EngineTests.Prepare(vol);
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        Assert.Null(vol.Verify());
        int tries = engine.BusyRetries + 1;
        Assert.True(vol.MoveCallsOf(stur) <= 2 * tries, $"{vol.MoveCallsOf(stur)} Versuche für stur.bin");
    }
}
