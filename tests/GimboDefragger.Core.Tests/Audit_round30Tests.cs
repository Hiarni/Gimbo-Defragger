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
}
