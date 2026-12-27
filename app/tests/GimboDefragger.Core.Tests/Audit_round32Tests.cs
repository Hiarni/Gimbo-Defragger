using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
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

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Remapping_all_steps_at_once_equals_one_by_one(int seed)
    {
        var rnd = new Random(seed);
        for (int round = 0; round < 300; round++)
        {
            // Datei aus Stücken (einige virtuell), dazu Schritte auf belegten Teilen
            var ext = new List<Extent>();
            long vcn = 0;
            int n = rnd.Next(1, 12);
            for (int i = 0; i < n; i++)
            {
                long len = rnd.Next(1, 20);
                ext.Add(new Extent(vcn, rnd.Next(10) == 0 ? -1 : 1000 + rnd.Next(5000), len));
                vcn += len;
            }
            var file = Extents.Compact(ext);
            var steps = new List<Extent>();
            long at = 0;
            while (at < vcn)
            {
                at += rnd.Next(0, 6);
                long len = rnd.Next(1, 15);
                if (at + len > vcn) break;
                steps.Add(new Extent(at, 100_000 + rnd.Next(100_000), len));
                at += len;
            }
            var one = steps.Aggregate(file, (x, s) => Extents.Remap(x, s.Vcn, s.Length, s.Lcn) ?? x);
            if (Extents.RemapAll(file, steps) is { } all) Assert.Equal(one, all);
            else Assert.Contains(steps, s => Extents.Remap(file, s.Vcn, s.Length, s.Lcn) == null);
        }
    }

    [Fact]
    public void Many_pieces_into_many_small_gaps_stay_fast()
    {
        // 40 000 Stücke, freier Platz nur in kleinen Lücken: vorher etwa 22 s (Remap je Zielwechsel, also quadratisch).
        // Unter Last zählt das Verhältnis zu einem Viertel der Größe: linear 4, quadratisch 16.
        ManyPieces(2_000);
        var quarter = ManyPieces(10_000);
        var full = ManyPieces(40_000);
        Assert.True(full < TimeSpan.FromSeconds(6) || full < 10 * quarter, $"{quarter} / {full}");
    }

    private static TimeSpan ManyPieces(int frags)
    {
        long total = 1000 + frags * 8L;
        var info = new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096, Media = MediaKind.Hdd, MftZoneStart = -1, MftZoneEnd = -1 };
        var sim = new SimVolume(info) { CheckpointEvery = 0 };
        sim.Reserve(0, 1000);
        var fe = new Extent[frags];
        var xe = new Extent[frags];
        for (int i = 0; i < frags; i++)
        {
            long b = 1000 + i * 8L;
            fe[i] = new Extent(i * 2L, b, 2);
            xe[i] = new Extent(i * 2L, b + 2, 2);
        }
        sim.AddFile(new FileItem { Id = 10, Name = "torrent.bin", Path = @"T:\torrent.bin", Size = frags * 2L * 4096 }, fe);
        sim.AddFile(new FileItem { Id = 11, Name = "locked.bin", Path = @"T:\locked.bin", Size = frags * 2L * 4096 }, xe, locked: true);
        sim.FinishSetup();
        // Probelauf: misst nur die Engine, nicht die Simulation
        var s = new AppSettings { DryRun = true };
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(1000);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(JobKind.Defragment, CancellationToken.None);
        return sw.Elapsed;
    }

    [Fact]
    public void A_failed_health_reading_keeps_a_known_warning()
    {
        var warn = new DriveHealth { State = HealthState.Warning, Pending = 8, Attributes = [new SmartAttribute(197, "Pending", 100, 100, 0, 8, "8", SmartStatus.Warn, "")] };
        // Platte antwortet nicht: ohne Werte, „unbekannt“ oder nur WMI „gesund“
        Assert.Same(warn, DriveHealth.Newer(warn, new DriveHealth { State = HealthState.Unknown }));
        Assert.Same(warn, DriveHealth.Newer(warn, new DriveHealth { State = HealthState.Good }));
        // echte neue Werte gelten, auch wenn sie besser sind
        var good = new DriveHealth { State = HealthState.Good, Attributes = [new SmartAttribute(197, "Pending", 100, 100, 0, 0, "0", SmartStatus.Ok, "")] };
        Assert.Same(good, DriveHealth.Newer(warn, good));
        // eine neue Warnung ohne Details (Vorhersage) gilt ebenfalls, und ohne alte Warnung bleibt alles wie gelesen
        var predicted = new DriveHealth { State = HealthState.Bad };
        Assert.Same(predicted, DriveHealth.Newer(warn, predicted));
        var none = new DriveHealth { State = HealthState.Unknown };
        Assert.Same(none, DriveHealth.Newer(good, none));
    }

    [Fact]
    public void A_kept_warning_takes_the_new_temperature_and_needs_real_values()
    {
        // nur WMI, nie Werte (USB-Gehäuse): eine alte Warnung bleibt nicht hängen
        var wmiWarn = new DriveHealth { State = HealthState.Warning };
        var wmiGood = new DriveHealth { State = HealthState.Good };
        Assert.Same(wmiGood, DriveHealth.Newer(wmiWarn, wmiGood));
        // bleibt die Warnung, zählt die neue Messung der Hitze (sonst schriebe die Automatik auf die heiße Platte)
        var warn = new DriveHealth { State = HealthState.Warning, Attributes = [new SmartAttribute(197, "Pending", 100, 100, 0, 8, "8", SmartStatus.Warn, "")] };
        var kept = DriveHealth.Newer(warn, new DriveHealth { State = HealthState.Warning, Hot = true, HeatOnly = true });
        Assert.True(kept.Hot);
        Assert.True(kept.WarnBeforeWriting);
    }

    [Theory]
    [InlineData(0.15, 0.15, 0.1502)]
    [InlineData(0.20, 0.19, 0.18)]
    public void Forecast_above_the_threshold_never_says_nothing_to_do(double a, double b, double c)
    {
        var t = new DateTime(2026, 9, 1);
        var f = FragHistory.Forecast([new(t, a), new(t.AddDays(3), b), new(t.AddDays(7), c)], 3)!;
        Assert.NotNull(f);
        Assert.True(f.Text.Contains("lohnt sich jetzt") || f.Text.Contains("pays off now"), f.Text);
    }

    [Fact]
    public void Without_redirection_guard_links_above_the_data_folder_count_too()
    {
        // USERPROFILE zeigt auf einen Ordner, dessen AppData eine selbst angelegte Junction ist (Windows 10 ohne RedirectionGuard)
        string root = Path.Combine(Path.GetTempPath(), $"gimbo-up-{Guid.NewGuid():N}");
        string real = Path.Combine(root, "real"), fake = Path.Combine(root, "fake"), link = Path.Combine(fake, "AppData");
        Directory.CreateDirectory(Path.Combine(real, "Roaming", "GimboDefragger"));
        Directory.CreateDirectory(fake);
        try
        {
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{real}\"") { CreateNoWindow = true, UseShellExecute = false }))
                p!.WaitForExit();
            Assert.True(Directory.Exists(link));
            string roaming = Path.Combine(link, "Roaming"), file = Path.Combine(roaming, "GimboDefragger", "settings.json");
            Assert.Null(AppSettings.LinkOnPath(file, [roaming], toRoot: false));
            Assert.Equal(link, AppSettings.LinkOnPath(file, [roaming], toRoot: true));
            // ohne Verknüpfung auf dem Weg bleibt es frei
            Assert.Null(AppSettings.LinkOnPath(Path.Combine(real, "Roaming", "GimboDefragger", "settings.json"), [Path.Combine(real, "Roaming")], toRoot: true));
        }
        finally
        {
            try { Directory.Delete(link); } catch { }
            try { Directory.Delete(root, true); } catch { }
        }
    }
}
