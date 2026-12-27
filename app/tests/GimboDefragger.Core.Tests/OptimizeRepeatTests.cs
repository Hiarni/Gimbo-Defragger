using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class OptimizeRepeatTests
{
    // Kleine Restlücken: jeder Lauf ließ die Dateien dahinter bis zur Obergrenze ausweichen und holte sie zurück
    [Theory]
    [InlineData(5, 0.45)]
    [InlineData(7, 0.6)]
    [InlineData(11, 0.7)]
    // Fast voll: was erst die Nacharbeit zusammenfügte, hinterließ Löcher, die der nächste Lauf mit der Kette dahinter füllte
    [InlineData(5, 0.95)]
    [InlineData(11, 0.95)]
    // Überwiegend große alte Dateien: der zweite Lauf tauschte noch zwei neuere Videos
    [InlineData(1, 0.5, 0.6)]
    public void Optimizing_again_moves_nothing_with_default_settings(int seed, double fill, double large = 0)
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 400_000, Files = 3000, Seed = seed, Fill = fill, LargeShare = large, Root = @"T:\" });
        var s = new AppSettings();
        long Optimize()
        {
            long before = vol.ClustersMoved;
            var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
            model.BuildMap(500);
            new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero }.Run(JobKind.Optimize, CancellationToken.None);
            EngineTests.AssertConsistent(vol, model);
            return vol.ClustersMoved - before;
        }
        Assert.True(Optimize() > 0);
        Assert.Equal((0L, 0L), (Optimize(), Optimize()));
    }
}
