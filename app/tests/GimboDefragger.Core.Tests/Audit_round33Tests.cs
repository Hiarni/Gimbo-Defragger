using GimboDefragger.App.Services;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Funde der Prüfrunde b700dbc.</summary>
public class Audit_round33Tests
{
    [Fact]
    public void Sleep_does_not_count_as_quiet_time()
    {
        var clock = new AwakeClock();
        long now = 1_000_000;
        // 90 s nach dem Start eines kurzen Laufs: ohne Schlaf zählt die Leerlaufzeit unverändert
        for (int s = 0; s <= 90; s++, now += 1000) Assert.Equal(TimeSpan.FromSeconds(s), clock.Quiet(TimeSpan.FromSeconds(s), now));
        // Notebook zu, 10 h später auf, noch keine Eingabe
        now += 36_000_000;
        var since = TimeSpan.FromHours(10);
        Assert.Equal(AfterRunLogic.PowerCheck.InUse, AfterRunLogic.Power(since, clock.Quiet(since, now)));
        // ein Lauf, der danach noch lange weitergeht, darf ausschalten
        for (int s = 0; s < 660; s++) clock.Quiet(since, now += 1000);
        Assert.Equal(AfterRunLogic.PowerCheck.Go, AfterRunLogic.Power(since, clock.Quiet(since, now)));
        // eine Eingabe nach dem Aufwachen zählt wie immer
        Assert.Equal(TimeSpan.FromSeconds(5), clock.Quiet(TimeSpan.FromSeconds(5), now + 1000));
    }

    private static List<SmartAttribute> Smart(params (int Id, int Cur, int Thr, long Raw)[] a) =>
        a.Select(x => SmartReader.Describe(x.Id, x.Cur, x.Cur, x.Thr, x.Raw)).ToList();

    [Fact]
    public void Used_up_ssd_stays_critical()
    {
        // Crucial: 202 zählt von 100 auf 0, 0 ist das Ende und nicht „kein Wert“
        Assert.Equal(SmartStatus.Bad, Smart((202, 1, 1, 99))[0].Status);
        Assert.Equal(SmartStatus.Bad, Smart((202, 0, 1, 100))[0].Status);
        Assert.Equal(100, HealthProbe.WearOf(Smart((202, 0, 1, 100))));
        Assert.Equal(99, HealthProbe.WearOf(Smart((202, 1, 1, 99))));
        // ohne Grenze oder Rohwert bleibt 0 „kein Wert“ (ältere Platten nutzen 202 und 231 anders)
        Assert.Equal(SmartStatus.Ok, Smart((202, 0, 0, 100))[0].Status);
        Assert.Equal(SmartStatus.Ok, Smart((202, 0, 1, 0))[0].Status);
        Assert.Null(HealthProbe.WearOf(Smart((231, 0, 0, 0))));
    }

    [Theory]
    [InlineData("CT1000MX500SSD1", 1, SmartStatus.Info)]
    [InlineData("CT1000MX500SSD1", 2, SmartStatus.Warn)]
    [InlineData("CT1000MX500SSD1", 0, SmartStatus.Ok)]
    [InlineData("ST2000DM008-2FR102", 1, SmartStatus.Warn)]
    public void Mx500_flips_one_pending_sector_without_a_defect(string model, long raw, SmartStatus expected) =>
        Assert.Equal(expected, SmartReader.Describe(197, 100, 100, 0, raw, model).Status);

    [Fact]
    public void Written_gigabytes_are_not_wear()
    {
        Assert.Null(HealthProbe.WearOf(Smart((233, 100, 0, 5231)))); // WD/SanDisk: geschriebene GiB, der Wert von Windows bleibt
        Assert.Equal(3, HealthProbe.WearOf(Smart((233, 97, 0, 0)))); // Intel: Verschleiß
        Assert.Equal(12, HealthProbe.WearOf(Smart((233, 100, 0, 5231), (177, 88, 0, 120))));
    }

    /// <summary>100-MB-Datei am Stück, davor eine Lücke; verschoben wird in 64-MB-Schritten, der zweite wird abgelehnt.</summary>
    [Theory]
    [InlineData(JobKind.Consolidate, false)]
    [InlineData(JobKind.BootOptimize, false)]
    [InlineData(JobKind.Optimize, false)]
    [InlineData(JobKind.Consolidate, true)]
    [InlineData(JobKind.Optimize, true)]
    public void File_split_by_a_refused_step_is_joined_again(JobKind job, bool justFreed)
    {
        const long total = 400_000, size = 25_600, inTarget = 16 + 20_000;
        var info = new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096, Media = MediaKind.Hdd, MftZoneStart = -1, MftZoneEnd = -1 };
        var sim = new SimVolume(info) { CheckpointEvery = 0, WindowsErrors = true };
        sim.Reserve(0, 16);
        sim.AddFile(new FileItem { Id = 10, Name = "film.mkv", Path = @"T:\film.mkv", Size = size * 4096, Modified = DateTime.Now, Flags = job == JobKind.BootOptimize ? FileFlags.Boot : 0 }, [new Extent(0, 60_000, size)]);
        if (justFreed) sim.AddFile(new FileItem { Id = 11, Name = "alt", Path = @"T:\alt", Size = 4096 }, [new Extent(0, inTarget, 1)]);
        sim.FinishSetup();
        if (justFreed)
        {
            // gerade von einem anderen Programm gelöscht: laut Belegung frei, NTFS gibt es erst nach dem nächsten Prüfpunkt her
            sim.CheckpointEvery = 1000;
            sim.DeleteLikeOtherProgram(11);
        }
        else
        {
            // ein anderes Programm legt zwischen den Schritten etwas ins restliche Ziel
            int n = 0;
            sim.BeforeMove = v => { if (++n == 2) v.AddFile(new FileItem { Id = 99, Name = "log" }, [new Extent(0, inTarget, 1)]); };
        }
        var s = new AppSettings { HddLargeToEnd = false, HddBootFilesFront = false };
        var m = Analyzer.Analyze(sim, s, null, default);
        m.BuildMap(500);
        new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(job, default);
        var f = m.Files.First(x => x.Id == 10);
        Assert.Equal(1, f.Fragments);
        Assert.True(f.Movable);
        // ein gemiedenes Ziel ist am Ende wieder als Lücke geführt
        Assert.Equal(FreeSpace.FromBitmap(m.Bitmap, m.MftZone).ToList(), m.Free.ToList());
    }

    [Theory]
    [InlineData(JobKind.Consolidate)]
    [InlineData(JobKind.BootOptimize)]
    [InlineData(JobKind.Optimize)]
    public void Huge_file_split_near_its_end_is_not_written_again(JobKind job)
    {
        const long total = 2_000_000, size = 400_000;
        var info = new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096, Media = MediaKind.Hdd, MftZoneStart = -1, MftZoneEnd = -1 };
        var sim = new SimVolume(info) { CheckpointEvery = 0, WindowsErrors = true };
        sim.Reserve(0, 16);
        sim.AddFile(new FileItem { Id = 10, Name = "film", Path = @"T:\film", Size = size * 4096, Modified = DateTime.Now, Flags = job == JobKind.BootOptimize ? FileFlags.Boot : 0 }, [new Extent(0, 500_000, size)]);
        sim.AddFile(new FileItem { Id = 11, Name = "alt", Path = @"T:\alt", Size = 4096 }, [new Extent(0, 390_016, 1)]);
        sim.FinishSetup();
        sim.CheckpointEvery = 1000;
        sim.DeleteLikeOtherProgram(11);
        var s = new AppSettings { HddLargeToEnd = false, HddBootFilesFront = false };
        var m = Analyzer.Analyze(sim, s, null, default);
        m.BuildMap(500);
        new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(job, default);
        Assert.InRange(sim.ClustersMoved, 1, size);
        Assert.Equal(2, m.Files.First(x => x.Id == 10).Fragments);
    }

    [Fact]
    public void Mft_moved_in_part_says_so()
    {
        const long total = 400_000;
        var info = new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096, Media = MediaKind.Hdd, MftZoneStart = -1, MftZoneEnd = -1 };
        var sim = new SimVolume(info) { CheckpointEvery = 0, WindowsErrors = true, AllowMftMove = true };
        sim.Reserve(0, 16);
        sim.AddFile(new FileItem { Id = 1, Name = "$MFT", Path = @"T:\$MFT", Flags = FileFlags.Mft }, [new Extent(0, 1000, 4000), new Extent(4000, 10_000, 25_600), new Extent(29_600, 40_000, 100)]);
        sim.AddFile(new FileItem { Id = 12, Name = "x", Path = @"T:\x", Size = 4096 }, [new Extent(0, 5000, 5000)], locked: true);
        sim.AddFile(new FileItem { Id = 11, Name = "alt", Path = @"T:\alt", Size = 4096 }, [new Extent(0, 60_100, 1)]);
        sim.FinishSetup();
        sim.CheckpointEvery = 1000;
        sim.DeleteLikeOtherProgram(11);
        var s = new AppSettings();
        var m = Analyzer.Analyze(sim, s, null, default);
        m.BuildMap(500);
        var report = new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(JobKind.MftOptimize, default);
        Assert.Contains(report.Notes, n => n.Contains("4 Teile") || n.Contains("4 pieces"));
    }

    [Fact]
    public void Active_windows_sessions_are_read_with_user_name()
    {
        // auf einem Server ohne angemeldete Sitzung (Workflow) ist die Liste leer; hier zählt, dass die Struktur richtig gelesen wird
        using var self = System.Diagnostics.Process.GetCurrentProcess();
        foreach (var s in OtherSessions.Active().Where(s => s.Id == self.SessionId))
            Assert.Equal(Environment.UserName, s.User, ignoreCase: true);
        OtherSessions.InUse();
    }

    [Theory]
    [InlineData(AfterRunAction.Shutdown, AfterRunAction.Nothing, true, false, AfterRunAction.Shutdown)] // Zeitplan-Pflege, dahinter wartet das Herunterfahren
    [InlineData(AfterRunAction.Shutdown, AfterRunAction.Shutdown, true, true, AfterRunAction.Shutdown)]
    [InlineData(AfterRunAction.Shutdown, AfterRunAction.Sleep, true, false, AfterRunAction.Sleep)] // die eigene Aktion ersetzt sie
    [InlineData(AfterRunAction.Shutdown, AfterRunAction.CloseApp, false, false, AfterRunAction.Shutdown)] // wartet auf Abkühlung
    [InlineData(null, AfterRunAction.Sleep, false, false, AfterRunAction.Sleep)]
    [InlineData(null, AfterRunAction.Sleep, true, true, AfterRunAction.Nothing)]
    public void A_waiting_after_run_action_is_shown(AfterRunAction? held, AfterRunAction saved, bool running, bool quietKind, AfterRunAction expected) =>
        Assert.Equal(expected, AfterRunLogic.Shown(held, saved, running, quietKind));
}
