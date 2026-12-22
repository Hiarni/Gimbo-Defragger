using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Schutzzweige beim Verschieben, die sonst kein Test bricht.</summary>
public class EngineGuardTests
{
    private static VolumeInfo Info(long total = 10_000) => new()
    {
        Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096L, Media = MediaKind.Hdd,
    };

    private static ulong _id = 5000;

    private static FileItem Item(string name, long clusters) =>
        new() { Id = Interlocked.Increment(ref _id), ParentId = VolumeModel.RootIndex, Name = name, Size = clusters * 4096, Modified = DateTime.Now };

    [Fact]
    public void A_file_another_program_deletes_while_it_is_moved_gives_its_clusters_back()
    {
        var vol = new SimVolume(Info()) { CheckpointEvery = 0 };
        vol.Reserve(0, 16);
        var tmp = vol.AddFile(Item("cache.tmp", 100), [new Extent(0, 2000, 50), new Extent(50, 4000, 50)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        long free = model.ComputeStats().FreeClusters;
        // mitten im Verschieben gelöscht: Windows meldet „nicht gefunden“, und die Abfrage danach scheitert ganz
        bool gone = false;
        vol.BeforeMove = v => { v.DeleteLikeOtherProgram(tmp.Id); gone = true; };
        vol.QueryFails = f => gone && f.Id == tmp.Id;
        engine.Run(JobKind.Defragment, CancellationToken.None);
        Assert.Equal(0, model.Files.Single(f => f.Id == tmp.Id).Clusters);
        Assert.Equal(free + 100, model.ComputeStats().FreeClusters);
        Assert.Equal(model.TotalClusters, model.Map!.Totals().Sum());
    }

    [Fact]
    public void Stopping_during_a_move_counts_as_stopped_not_as_skipped()
    {
        var vol = new SimVolume(Info()) { CheckpointEvery = 0 };
        vol.Reserve(0, 16);
        // zwei Dateien: beim ersten Verschieben gestoppt, die zweite bleibt liegen (sonst wäre die Arbeit trotz Stopp fertig)
        vol.AddFile(Item("a.dat", 100), [new Extent(0, 2000, 50), new Extent(50, 4000, 50)]);
        vol.AddFile(Item("b.dat", 100), [new Extent(0, 6000, 50), new Extent(50, 8000, 50)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        engine.ChunkClusters = 10; // in Schritten: der Stopp greift mitten in der Datei
        using var cts = new CancellationTokenSource();
        vol.BeforeMove = _ => cts.Cancel();
        var report = engine.Run(JobKind.Defragment, cts.Token);
        Assert.True(report.Cancelled);
        Assert.Equal(0, report.FilesSkipped);
        EngineTests.AssertConsistent(vol, model);
    }

    [Fact]
    public void A_refused_gap_is_not_waited_for_again_when_nothing_changed()
    {
        // a.dat zieht nach vorn; die Stelle, die sie frei macht, lehnt NTFS bis zum Prüfpunkt ab, b.dat will genau dorthin
        var vol = new SimVolume(Info()) { CheckpointEvery = 1_000_000 };
        vol.Reserve(0, 16);
        // a.dat (mehr Stücke, kommt zuerst) kann nicht am Ort zusammengefügt werden (dahinter nur 6 frei);
        // b.dat passt danach nur in a.dats alte Stelle samt diesen 6
        var a = vol.AddFile(Item("a.dat", 20), [new Extent(0, 200, 12), new Extent(12, 5000, 4), new Extent(16, 5500, 4)]);
        var b = vol.AddFile(Item("b.dat", 18), [new Extent(0, 100, 9), new Extent(9, 6000, 9)]);
        vol.Reserve(36, 100 - 36);
        vol.Reserve(109, 200 - 109);
        vol.Reserve(218, 5000 - 218);
        vol.Reserve(5004, 5500 - 5004);
        vol.Reserve(5504, 6000 - 5504);
        vol.Reserve(6009, 10_000 - 6009);
        vol.FinishSetup();
        var (_, engine) = EngineTests.Prepare(vol);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        Assert.Equal(1, Extents.CountFragments(vol.TruthOf(a.Id)));
        // ein Versuch samt Warten, kein zweiter und dritter an derselben Stelle
        Assert.True(vol.MoveCallsOf(b) <= engine.BusyRetries + 1, $"Versuche: {vol.MoveCallsOf(b)}");
    }

    [Fact]
    public void Stopping_while_the_mft_moves_leaves_no_note_about_it()
    {
        // beim Stopp mitten im MFT-Verschieben: kein „Windows erlaubt …“ oder „MFT hat sich geändert“ im Ergebnis
        var vol = EngineTests.Aged(seed: 29);
        vol.AllowMftMove = true;
        var (m0, _) = EngineTests.Prepare(vol);
        var mft = m0.Files.First(f => (f.Flags & FileFlags.Mft) != 0);
        var e = mft.Extents.Single();
        var runs = vol.ReadBitmap(CancellationToken.None).FreeRuns().Where(r => r.Length >= 32 && !vol.MftZone.Overlaps(r.Lcn, r.Length)).ToList();
        vol.Relocate(mft.Id, [e, new Extent(e.Length, runs[^1].Lcn, 32), new Extent(e.Length + 32, runs[^2].Lcn, 32)]);
        var (model, engine) = EngineTests.Prepare(vol);
        engine.ChunkClusters = 8;
        using var cts = new CancellationTokenSource();
        vol.BeforeMove = _ => cts.Cancel();
        var report = engine.Run(JobKind.MftOptimize, cts.Token);
        Assert.True(report.Cancelled);
        Assert.Empty(report.Notes);
        EngineTests.AssertConsistent(vol, model);
    }
}
