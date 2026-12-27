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

    [Fact]
    public void Closing_gaps_progress_counts_files_fetched_from_the_end()
    {
        // gewöhnliche Dateien aus dem Bereich am Ende zählten nicht: der Balken stand bei jedem dritten Schritt schon voll; was aus der
        // Strecke nach hinten auswich, fehlte am Ende
        double full = 0;
        int n = 0;
        for (int seed = 1; seed <= 12; seed++)
        {
            foreach (double fill in new[] { 0.5, 0.8 })
            {
                var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 200_000, Files = 1500, Seed = seed, Fill = fill, Root = @"T:\" });
                var s = new AppSettings { HddLargeToEnd = true, LargeFileMb = 2 };
                var m = Analyzer.Analyze(vol, s, null, CancellationToken.None);
                m.BuildMap(500);
                var e = new DefragEngine(vol, m, s) { BusyWait = TimeSpan.Zero };
                var seen = new List<double>();
                e.AfterEachMove = _ => { var st = e.Status; seen.Add((double)st.Done / st.Total); };
                e.Run(JobKind.Consolidate, CancellationToken.None);
                Assert.True(seen[^1] > 0.99, $"Seed {seed}, {fill:P0}: Balken beim letzten Verschieben {seen[^1]:P1}");
                full += seen.Count(x => x >= 0.995) / (double)seen.Count;
                n++;
            }
        }
        Assert.True(full / n < 0.22, $"im Mittel {full / n:P1} der Schritte bei vollem Balken");
    }
}
