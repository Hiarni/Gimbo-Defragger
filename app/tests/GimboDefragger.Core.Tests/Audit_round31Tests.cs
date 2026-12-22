using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class Audit_round31Tests
{
    [Theory]
    [InlineData(JobKind.Optimize)]
    [InlineData(JobKind.Consolidate)]
    [InlineData(JobKind.Defragment)]
    public void Other_streams_are_never_targets_even_if_the_bitmap_says_free(JobKind job)
    {
        // benannter Datenstrom einer Datei; die Belegung führt ihn nach einem Absturz als frei
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 2500, Seed = 2, Fill = 0.6, Locked = 0 });
        long at = -1;
        for (long i = 5000; i < 300_000 - 200; i++)
            if (sim.Bitmap.IsFree(i, 200) && !sim.MftZone.Overlaps(i, 200)) { at = i; break; }
        Assert.True(at > 0);
        var host = sim.AllFiles.First(x => (x.Template.Flags & (FileFlags.Metafile | FileFlags.Mft | FileFlags.Directory)) == 0 && x.Extents.Length == 1);
        host.Template.OtherExtents = [new Extent(0, at, 200)];
        var s = new AppSettings();
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(300);
        new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(job, CancellationToken.None);
        Assert.Empty(sim.AllFiles.Where(x => x.Extents.Any(o => !o.IsVirtual && o.Lcn < at + 200 && at < o.Lcn + o.Length)).Select(x => x.Template.Name));
    }
    [Fact]
    public void Files_inside_the_mft_are_counted_on_the_real_scan_path()
    {
        // die schnelle Vorprüfung überspringt sie; gezählt werden müssen sie trotzdem
        var asm = new MftAssembler(new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 10_000, TotalBytes = 10_000 * 4096L, Media = MediaKind.Hdd, MftZoneStart = -1, MftZoneEnd = -1 });
        asm.AddRaw(MftParserTests.BuildRecord(1, false, "a.txt", 5, [], 20), 40);
        asm.AddRaw(MftParserTests.BuildRecord(1, false, "b.txt", 5, [], 20), 41);
        asm.AddRaw(MftParserTests.BuildRecord(1, false, "c.txt", 5, [new Extent(0, 100, 1)], 4096), 42);
        var unused = MftParserTests.BuildRecord(1, false, "alt.txt", 5, [], 20);
        unused[0x16] = 0;
        asm.AddRaw(unused, 43);
        Assert.Equal(3, asm.Build(new ClusterBitmap(10_000), default).ComputeStats().Files);
    }
}
