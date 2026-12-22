using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class ConsolidateProgressTests
{
    [Theory]
    [InlineData(0.6)]
    public void Closing_gaps_progress_is_near_the_end_when_the_last_file_moves(double fill)
    {
        // die freie Strecke hinter den Daten kostet nichts: sonst stand der Balken beim letzten Verschieben bei 60 % und sprang auf 100 %
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 400_000, Files = 3000, Seed = 5, Fill = fill });
        var s = new AppSettings();
        var m = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        m.BuildMap(500);
        var e = new DefragEngine(vol, m, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 };
        double last = 0;
        e.AfterEachMove = _ => last = e.Status.Overall;
        e.Run(JobKind.Consolidate, CancellationToken.None);
        Assert.True(last > 0.9, $"Balken beim letzten Verschieben {last:P1}");
    }
}
