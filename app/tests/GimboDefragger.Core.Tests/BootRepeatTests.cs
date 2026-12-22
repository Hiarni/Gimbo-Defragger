using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;
using Xunit.Abstractions;

namespace GimboDefragger.Core.Tests;

public class BootRepeatTests(ITestOutputHelper log)
{
    [Theory]
    [InlineData(2, 0.5)]
    [InlineData(4, 0.7)]
    public void A_second_boot_optimize_on_an_unchanged_drive_moves_nothing(int seed, double fill)
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 2500, Seed = seed, Fill = fill, Locked = 0 });
        var s = new AppSettings();
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        model.BuildMap(500);
        // Ladereihenfolge wie aus Layout.ini: alle Startdateien, nach Name
        var order = model.Files.Where(f => (f.Flags & FileFlags.Boot) != 0).Select(f => model.PathOf(f)).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
        new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, BootOrder = order }.Run(JobKind.BootOptimize, CancellationToken.None);
        int Inversions(VolumeModel m)
        {
            var lcns = order.Select(p => m.Files.First(f => m.PathOf(f) == p).FirstLcn).ToList();
            int inv = 0;
            for (int i = 1; i < lcns.Count; i++) if (lcns[i] < lcns[i - 1]) inv++;
            return inv;
        }
        long before = vol.ClustersMoved;
        var again = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        again.BuildMap(500);
        int inv1 = Inversions(again);
        var rep = new DefragEngine(vol, again, s) { BusyWait = TimeSpan.Zero, BootOrder = order }.Run(JobKind.BootOptimize, CancellationToken.None);
        long moved = vol.ClustersMoved - before;
        int inv2 = Inversions(again);
        log.WriteLine($"{order.Count} boot files; second run moved {rep.FilesMoved} files / {moved} clusters; out-of-order neighbours after run 1: {inv1}, after run 2: {inv2}");
        Assert.True(moved == 0, $"second boot optimize moved {rep.FilesMoved} of {order.Count} boot files ({moved} clusters); out-of-order neighbours {inv1} -> {inv2}");
    }
}
