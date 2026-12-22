using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class Audit_round32Tests
{
    /// <summary>Gibt ein fertiges Modell zurück (für den Analyzer).</summary>
    private sealed class ModelVolume(VolumeModel m) : IVolume
    {
        public VolumeInfo Info => m.Info;
        public bool IsFreeNow(long lcn, long count) => true;
        public VolumeModel Scan(IProgress<ScanProgress>? progress, CancellationToken ct) => m;
        public Extent[]? QueryExtents(FileItem file) => file.Extents;
        public MoveResult Move(FileItem file, long vcn, long lcn, long count) => MoveResult.Failed;
        public void Dispose() { }
    }

    [Fact]
    public void Attribute_lists_outside_the_record_are_never_free()
    {
        // stark zersplitterte Datei: ihre Attributliste liegt in eigenen Clustern; die Belegung führt sie nach einem Absturz als frei
        var info = new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 10_000, TotalBytes = 10_000 * 4096L, Media = MediaKind.Hdd, MftZoneStart = -1, MftZoneEnd = -1 };
        var asm = new MftAssembler(info);
        asm.Add(new MftRecord
        {
            Index = 50, Sequence = 1, Name = "big.vhdx", NameSpace = 1, ParentRef = 5,
            HasAttributeList = true,
            AttributeListRuns = [new Extent(0, 7000, 2)],
            AttributeListSize = 6000,
            Streams = [new MftStream { Type = MftParser.AttrData, Name = "", StartVcn = 0, DataSize = 4096 * 10, Runs = [new Extent(0, 100, 5), new Extent(5, 300, 5)] }],
        });
        var bm = new ClusterBitmap(10_000);
        bm.Set(0, 16, true);
        bm.Set(100, 5, true);
        bm.Set(300, 5, true);
        var m = Analyzer.Analyze(new ModelVolume(asm.Build(bm, default)), new AppSettings(), null, CancellationToken.None);
        Assert.False(m.Free.IsFree(7000, 1));
        Assert.False(m.Free.IsFree(7001, 1));
    }
}
