using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class Audit_round30Tests
{
    [Theory]
    [InlineData(JobKind.Optimize)]
    [InlineData(JobKind.Consolidate)]
    [InlineData(JobKind.Defragment)]
    public void Clusters_of_a_file_are_never_a_target_even_if_the_bitmap_says_free(JobKind job)
    {
        // nach einem Absturz führt $Bitmap die Cluster einer Datei als frei (chkdsk: „Volume Bitmap is incorrect“)
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 2500, Seed = 2, Fill = 0.6, Locked = 0 });
        var victim = sim.AllFiles.Where(x => (x.Template.Flags & (FileFlags.Metafile | FileFlags.Mft | FileFlags.Directory)) == 0 && x.Extents.Length == 1)
            .OrderBy(x => x.Extents[0].Lcn).Skip(50).First();
        var e = victim.Extents[0];
        sim.Bitmap.Set(e.Lcn, e.Length, false);
        var s = new AppSettings();
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(300);
        m.Files.First(f => f.Id == victim.Template.Id).Flags |= FileFlags.Excluded;
        new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(job, CancellationToken.None);
        // die (absichtlich falsche) Belegung bleibt falsch; es darf nur keine andere Datei darauf liegen
        Assert.Empty(sim.AllFiles.Where(x => x != victim && x.Extents.Any(o => !o.IsVirtual && o.Lcn < e.Lcn + e.Length && e.Lcn < o.Lcn + o.Length)).Select(x => x.Template.Name));
    }

    [Fact]
    public void A_volume_marked_for_checking_is_not_written()
    {
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 100_000, Files = 500, Seed = 1, Fill = 0.5 });
        var s = new AppSettings();
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        sim.IsDirty = true;
        Assert.Throws<IOException>(() => new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(JobKind.Optimize, CancellationToken.None));
        Assert.Equal(0, sim.ClustersMoved);
    }

    [Fact]
    public void A_large_old_file_at_the_end_is_not_rewritten_for_a_small_tail()
    {
        // VM-Datei: großes Stück hinten, kleiner Rest vorn; „Große Dateien nach hinten“ schrieb sie für 0,8 MB ganz neu
        long total = 4_000_000;
        var info = new VolumeInfo { Root = @"D:\", Label = "x", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096, Media = MediaKind.Hdd, MftZoneStart = 100, MftZoneEnd = 200 };
        var sim = new SimVolume(info) { CheckpointEvery = 0 };
        sim.Reserve(0, 16);
        ulong id = 100;
        long cur = 1000;
        for (int i = 0; i < 3000; i++)
        {
            sim.AddFile(new FileItem { Id = id++, Name = "f" + i, Path = @"D:\d\f" + i, Size = 500 * 4096, Modified = DateTime.Now.AddDays(-1) }, [new Extent(0, cur, 500)]);
            cur += 500;
        }
        sim.AddFile(new FileItem { Id = 5, Name = "vm.vhdx", Path = @"D:\vm.vhdx", Size = 18_200L * 4096, Modified = DateTime.Now.AddDays(-100) },
            [new Extent(0, total - 20_000, 18_000), new Extent(18_000, cur + 5000, 200)]);
        sim.FinishSetup();
        var s = new AppSettings { LargeFileMb = 64 };
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(300);
        var vm = m.Files.First(x => x.Id == 5);
        Assert.True(m.LeftAsIs(vm));
        var big = vm.Extents[0];
        new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(JobKind.Optimize, CancellationToken.None);
        // das große Stück bleibt, wo es ist (höchstens der Rest kommt dazu)
        Assert.Equal(big.Lcn, vm.Extents[0].Lcn);
    }
}
