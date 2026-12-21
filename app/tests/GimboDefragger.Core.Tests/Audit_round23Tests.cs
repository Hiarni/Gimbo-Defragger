using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Audit 2026-12-21: Funde dieser Runde.</summary>
public class Audit_round23Tests
{
    private static VolumeInfo Info(long total = 10_000) => new()
    {
        Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096L, Media = MediaKind.Hdd,
    };

    private static ulong _id = 5000;

    private static FileItem Item(string name, long clusters) =>
        new() { Id = Interlocked.Increment(ref _id), ParentId = VolumeModel.RootIndex, Name = name, Size = clusters * 4096, Modified = DateTime.Now };

    [Fact]
    public void Space_freed_by_another_program_does_not_lock_file_after_file()
    {
        // vorne lag ein Browser-Cache, den ein anderes Programm kurz vor dem Lauf gelöscht hat: NTFS lehnt die Stelle bis zum Prüfpunkt ab
        var vol = new SimVolume(Info()) { CheckpointEvery = 8, WindowsErrors = true };
        vol.Reserve(0, 16);
        var cache = vol.AddFile(Item("cache.bin", 200), [new Extent(0, 16, 200)]);
        var files = Enumerable.Range(0, 5)
            .Select(i => vol.AddFile(Item($"datei{i}.bin", 20), [new Extent(0, 3000 + i * 100, 10), new Extent(10, 6000 + i * 100, 10)]))
            .ToList();
        // sonst ist alles belegt: die einzige Lücke ist die des Caches
        long at = 216;
        foreach (var lcn in files.SelectMany(f => vol.TruthOf(f.Id)).Select(e => e.Lcn).Order())
        {
            vol.Reserve(at, lcn - at);
            at = lcn + 10;
        }
        vol.Reserve(at, 10_000 - at);
        vol.FinishSetup();
        vol.DeleteLikeOtherProgram(cache.Id);
        var (model, engine) = EngineTests.Prepare(vol);

        var report = engine.Run(JobKind.Defragment, CancellationToken.None);

        Assert.Null(vol.Verify());
        // die erste Ablehnung ist von einer gesperrten Datei nicht zu unterscheiden, danach darf das Ziel nicht weitere Dateien sperren
        Assert.True(report.FilesSkipped <= 1, $"übersprungen: {report.FilesSkipped}");
        Assert.True(files.Count(f => model.Files.Single(m => m.Id == f.Id).Fragments == 1) >= 4);
    }
}
