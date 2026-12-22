using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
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
    [Theory]
    [InlineData(3)]
    [InlineData(30)]
    public void Errors_noticed_mid_file_still_leave_the_model_true(int stop)
    {
        // der Fehler kommt mitten in einer Datei (kleine Schritte): Lage und freier Platz müssen trotzdem stimmen
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 400_000, Files = 2500, Seed = 1, Fill = 0.6, LargeShare = 0.05, Locked = 0 });
        var s = new AppSettings { LargeFileMb = 8 };
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(500);
        int n = 0;
        sim.BeforeMove = v => { if (++n == stop) v.IsDirty = true; };
        Assert.ThrowsAny<IOException>(() => new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 32, DirtyEvery = TimeSpan.Zero }.Run(JobKind.Optimize, CancellationToken.None));
        lock (m.Sync)
        {
            foreach (var f in m.Files)
                Assert.True(Extents.SameLayout(sim.AllFiles.FirstOrDefault(x => x.Template.Id == f.Id)?.Extents ?? [], f.Extents), f.Name);
            long modelFree = m.Free.TotalFree, realFree = 0;
            foreach (var r in sim.Bitmap.FreeRuns()) { var (b, _, a) = r.SplitAround(sim.MftZone); realFree += b.Length + a.Length; }
            Assert.Equal(realFree, modelFree);
        }
    }
    [Fact]
    public void Vendor_specific_smart_values_do_not_mark_healthy_ssds()
    {
        // 183 = SATA-Herabschaltungen bei allen Crucial-SSDs, 175 = Test des Stromausfallschutzes bei Intel
        Assert.Equal(SmartStatus.Info, SmartReader.Describe(183, 100, 100, 0, 3, "CT480BX500SSD1").Status);
        Assert.Equal(SmartStatus.Info, SmartReader.Describe(183, 100, 100, 0, 3, "CT240M500SSD1").Status);
        Assert.Equal(SmartStatus.Warn, SmartReader.Describe(183, 100, 100, 0, 3, "ST2000DM008-2FR102").Status);
        Assert.NotEqual(SmartStatus.Warn, SmartReader.Describe(175, 100, 100, 10, 624L | (4L << 16) | (4875L << 32), "INTEL SSDSC2BB480G4").Status);
        Assert.NotEqual(SmartStatus.Warn, SmartReader.Describe(175, 100, 100, 10, 2, "Samsung SSD 840 PRO").Status);
        Assert.Equal(SmartStatus.Warn, SmartReader.Describe(181, 100, 100, 10, 2, "Samsung SSD 840 PRO").Status);
    }

    [Fact]
    public void An_nvme_answer_of_only_zeros_is_no_reading()
    {
        Assert.True(SmartReader.Blank(new byte[512]));
        var real = new byte[512];
        real[3] = 100;
        Assert.False(SmartReader.Blank(real));
    }

    [Fact]
    public void The_automatic_threshold_stays_in_the_range_of_its_field()
    {
        var s = new AppSettings { AutoMinFragmentation = 80 };
        s.Normalize();
        Assert.Equal(50, s.AutoMinFragmentation);
        s.AutoMinFragmentation = double.NaN;
        s.Normalize();
        Assert.Equal(0, s.AutoMinFragmentation);
    }
}
