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
