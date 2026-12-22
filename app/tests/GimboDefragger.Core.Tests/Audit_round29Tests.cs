using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class Audit_round29Tests
{
    private static (SimVolume Vol, VolumeModel Model) Disk(int seed, double fill, AppSettings s, double large = 0, long clusters = 400_000, int files = 3000, int map = 1000)
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = clusters, Files = files, Seed = seed, Fill = fill, LargeShare = large, Locked = 0 });
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        model.BuildMap(map);
        return (vol, model);
    }

    private static DefragEngine Engine(SimVolume vol, VolumeModel model, AppSettings s) =>
        new(vol, model, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 };

    [Theory]
    [InlineData(2, 0.85)]
    [InlineData(6, 0.75)]
    [InlineData(6, 0.85)]
    public void A_fast_folder_file_joined_near_the_end_comes_forward_in_the_same_run(int seed, double fill)
    {
        // „schnelle Ordner“ kommen nach vorn: eine dort zusammengefügte große Datei blieb hinten, erst der zweite Lauf holte sie
        var s = new AppSettings { FastFolders = [@"*\Video 01*.mkv", @"*\Video 02*.mkv"], LargeFileMb = 8 };
        var (vol, model) = Disk(seed, fill, s, large: 0.02);
        Engine(vol, model, s).Run(JobKind.Optimize, CancellationToken.None);
        long before = vol.ClustersMoved;
        Engine(vol, model, s).Run(JobKind.Optimize, CancellationToken.None);
        Assert.Equal(0, vol.ClustersMoved - before);
        EngineTests.AssertConsistent(vol, model);
    }

    [Theory]
    [InlineData(9, 0.6, false)]
    [InlineData(4, 0.6, false)]
    [InlineData(11, 0.9, false)]
    [InlineData(14, 0.4, false)]
    [InlineData(11, 0.6, true)]
    [InlineData(10, 0.9, true)]
    public void Boot_optimize_leaves_nothing_for_a_second_run(int seed, double fill, bool shuffle)
    {
        // eine zersplitterte Startdatei, nach hinten zusammengefügt, ließ vorn ein Loch: der nächste Lauf schob die ganze Kette nach
        var s = new AppSettings();
        var (vol, model) = Disk(seed, fill, s, clusters: 300_000, files: 2500, map: 500);
        var order = model.Files.Where(f => (f.Flags & FileFlags.Boot) != 0).Select(f => model.PathOf(f)).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
        var rng = new Random(seed);
        if (shuffle) order = order.OrderBy(_ => rng.Next()).ToList();
        new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, BootOrder = order }.Run(JobKind.BootOptimize, CancellationToken.None);
        long before = vol.ClustersMoved;
        new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, BootOrder = order }.Run(JobKind.BootOptimize, CancellationToken.None);
        Assert.Equal(0, vol.ClustersMoved - before);
        EngineTests.AssertConsistent(vol, model);
    }

    [Theory]
    [InlineData(1, 0.85, 6)]
    [InlineData(4, 0.85, 4)]
    [InlineData(5, 0.85, 6)]
    [InlineData(6, 0.85, 4)]
    public void Optimize_writes_no_large_old_file_twice(int seed, double fill, int mb)
    {
        // beim Platzmachen wichen große alte Dateien vor den Bereich am Ende aus, „Große Dateien nach hinten“ schrieb sie danach noch einmal
        var s = new AppSettings { LargeFileMb = mb };
        var (vol, model) = Disk(seed, fill, s, map: 2000);
        var e = Engine(vol, model, s);
        var layout = model.Files.ToDictionary(f => f, f => f.Extents);
        var writes = new Dictionary<FileItem, int>();
        double last = 0;
        e.AfterEachMove = f =>
        {
            last = Math.Max(last, e.Status.Overall);
            if (Extents.SameLayout(layout[f], f.Extents)) return;
            layout[f] = f.Extents;
            writes[f] = writes.GetValueOrDefault(f) + 1;
        };
        e.Run(JobKind.Optimize, CancellationToken.None);
        Assert.Empty(writes.Where(kv => kv.Value > 1 && Classifier.IsCold(kv.Key, s)).Select(kv => model.PathOf(kv.Key)));
        // was der zweite Durchgang „nach hinten“ nicht mehr braucht, gibt sein Gewicht ab: sonst stünde der Balken beim letzten Verschieben bei drei Vierteln
        Assert.True(last >= 0.9, $"letztes Verschieben bei {last:P0}");
        long before = vol.ClustersMoved;
        Engine(vol, model, s).Run(JobKind.Optimize, CancellationToken.None);
        Assert.Equal(0, vol.ClustersMoved - before);
        EngineTests.AssertConsistent(vol, model);
    }

    [Theory]
    [InlineData(9, 0.6)]
    [InlineData(4, 0.6)]
    [InlineData(11, 0.9)]
    public void Boot_optimize_progress_follows_the_work(int seed, double fill)
    {
        // zwei Schritte ohne Gewicht: waren kaum Startdateien zersplittert, sprang der Balken sofort auf 50 %
        var s = new AppSettings();
        var (vol, model) = Disk(seed, fill, s, clusters: 300_000, files: 2500, map: 500);
        var order = model.Files.Where(f => (f.Flags & FileFlags.Boot) != 0).Select(f => model.PathOf(f)).ToList();
        var e = new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, BootOrder = order, ChunkClusters = 1000 };
        var seen = new List<(double Overall, long Moved)>();
        e.AfterEachMove = _ => seen.Add((e.Status.Overall, vol.ClustersMoved));
        e.Run(JobKind.BootOptimize, CancellationToken.None);
        Assert.NotEmpty(seen);
        foreach (var (overall, moved) in seen)
            Assert.True((double)moved / vol.ClustersMoved >= overall - 0.15, $"bei {overall:P0} erst {100.0 * moved / vol.ClustersMoved:F0} % verschoben");
    }

    [Theory]
    [InlineData(1, 0.85, 6)]
    [InlineData(4, 0.85, 6)]
    [InlineData(5, 0.7, 4)]
    [InlineData(4, 0.85, 4)]
    public void Closing_gaps_alone_progress_reaches_the_end_with_the_last_move(int seed, double fill, int mb)
    {
        // der Bereich am Ende (große, alte Dateien) wird beim Lückenschließen allein nicht gefüllt: zählte er mit, sprang der Balken am Ende
        var s = new AppSettings { LargeFileMb = mb };
        var (vol, model) = Disk(seed, fill, s, map: 2000);
        var e = Engine(vol, model, s);
        double last = 0;
        e.AfterEachMove = _ => last = Math.Max(last, e.Status.Overall);
        e.Run(JobKind.Consolidate, CancellationToken.None);
        Assert.True(last >= 0.95, $"letztes Verschieben bei {last:P0}");
    }

    [Theory]
    [InlineData(1, 0.6)]
    [InlineData(5, 0.7)]
    public void Closing_gaps_progress_reaches_the_end_with_the_last_move(int seed, double fill)
    {
        // gemessen wurde nach Strecke samt freien Lücken: beim letzten Verschieben stand der Balken bei 80 % und sprang dann auf 100 %
        var s = new AppSettings { LargeFileMb = 256 };
        var (vol, model) = Disk(seed, fill, s, map: 2000);
        var e = Engine(vol, model, s);
        double last = 0;
        e.AfterEachMove = _ => last = Math.Max(last, e.Status.Overall);
        e.Run(JobKind.Optimize, CancellationToken.None);
        Assert.True(last >= 0.9, $"letztes Verschieben bei {last:P0}");
    }
}
