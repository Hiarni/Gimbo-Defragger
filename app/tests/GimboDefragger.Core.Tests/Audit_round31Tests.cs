using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class Audit_round31Tests
{
    [Theory]
    [InlineData(JobKind.Optimize)]
    [InlineData(JobKind.Consolidate)]
    [InlineData(JobKind.Defragment)]
    public void Other_streams_are_never_targets_even_if_the_bitmap_says_free(JobKind job)
    {
        // benannter Datenstrom einer Datei; die Belegung führt ihn nach einem Absturz als frei
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 2500, Seed = 2, Fill = 0.6, Locked = 0 });
        long at = -1;
        for (long i = 5000; i < 300_000 - 200; i++)
            if (sim.Bitmap.IsFree(i, 200) && !sim.MftZone.Overlaps(i, 200)) { at = i; break; }
        Assert.True(at > 0);
        var host = sim.AllFiles.First(x => (x.Template.Flags & (FileFlags.Metafile | FileFlags.Mft | FileFlags.Directory)) == 0 && x.Extents.Length == 1);
        host.Template.OtherExtents = [new Extent(0, at, 200)];
        var s = new AppSettings();
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(300);
        new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(job, CancellationToken.None);
        Assert.Empty(sim.AllFiles.Where(x => x.Extents.Any(o => !o.IsVirtual && o.Lcn < at + 200 && at < o.Lcn + o.Length)).Select(x => x.Template.Name));
    }
    [Fact]
    public void Files_inside_the_mft_are_counted_on_the_real_scan_path()
    {
        // die schnelle Vorprüfung überspringt sie; gezählt werden müssen sie trotzdem
        var asm = new MftAssembler(new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 10_000, TotalBytes = 10_000 * 4096L, Media = MediaKind.Hdd, MftZoneStart = -1, MftZoneEnd = -1 });
        asm.AddRaw(MftParserTests.BuildRecord(1, false, "a.txt", 5, [], 20), 40);
        asm.AddRaw(MftParserTests.BuildRecord(1, false, "b.txt", 5, [], 20), 41);
        asm.AddRaw(MftParserTests.BuildRecord(1, false, "c.txt", 5, [new Extent(0, 100, 1)], 4096), 42);
        var unused = MftParserTests.BuildRecord(1, false, "alt.txt", 5, [], 20);
        unused[0x16] = 0;
        asm.AddRaw(unused, 43);
        Assert.Equal(3, asm.Build(new ClusterBitmap(10_000), default).ComputeStats().Files);
    }
    [Theory]
    [InlineData(3)]
    [InlineData(30)]
    public void Errors_noticed_mid_file_still_leave_the_model_true(int stop)
    {
        // der Fehler kommt mitten in einer Datei (kleine Schritte): Lage und freier Platz müssen trotzdem stimmen
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 400_000, Files = 2500, Seed = 1, Fill = 0.6, LargeShare = 0.05, Locked = 0 });
        var s = new AppSettings { LargeFileMb = 8 };
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(500);
        int n = 0;
        sim.BeforeMove = v => { if (++n == stop) v.IsDirty = true; };
        Assert.ThrowsAny<IOException>(() => new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 32, DirtyEvery = TimeSpan.Zero }.Run(JobKind.Optimize, CancellationToken.None));
        lock (m.Sync)
        {
            foreach (var f in m.Files)
                Assert.True(Extents.SameLayout(sim.AllFiles.FirstOrDefault(x => x.Template.Id == f.Id)?.Extents ?? [], f.Extents), f.Name);
            long modelFree = m.Free.TotalFree, realFree = 0;
            foreach (var r in sim.Bitmap.FreeRuns()) { var (b, _, a) = r.SplitAround(sim.MftZone); realFree += b.Length + a.Length; }
            Assert.Equal(realFree, modelFree);
        }
    }
    [Fact]
    public void Vendor_specific_smart_values_do_not_mark_healthy_ssds()
    {
        // 183 = SATA-Herabschaltungen bei allen Crucial-SSDs, 175 = Test des Stromausfallschutzes bei Intel
        Assert.Equal(SmartStatus.Info, SmartReader.Describe(183, 100, 100, 0, 3, "CT480BX500SSD1").Status);
        Assert.Equal(SmartStatus.Info, SmartReader.Describe(183, 100, 100, 0, 3, "CT240M500SSD1").Status);
        Assert.Equal(SmartStatus.Warn, SmartReader.Describe(183, 100, 100, 0, 3, "ST2000DM008-2FR102").Status);
        Assert.NotEqual(SmartStatus.Warn, SmartReader.Describe(175, 100, 100, 10, 624L | (4L << 16) | (4875L << 32), "INTEL SSDSC2BB480G4").Status);
        Assert.NotEqual(SmartStatus.Warn, SmartReader.Describe(175, 100, 100, 10, 2, "Samsung SSD 840 PRO").Status);
        Assert.Equal(SmartStatus.Warn, SmartReader.Describe(181, 100, 100, 10, 2, "Samsung SSD 840 PRO").Status);
    }

    [Fact]
    public void An_nvme_answer_of_only_zeros_is_no_reading()
    {
        Assert.True(SmartReader.Blank(new byte[512]));
        var real = new byte[512];
        real[3] = 100;
        Assert.False(SmartReader.Blank(real));
    }

    [Fact]
    public void The_automatic_threshold_stays_in_the_range_of_its_field()
    {
        var s = new AppSettings { AutoMinFragmentation = 80 };
        s.Normalize();
        Assert.Equal(50, s.AutoMinFragmentation);
        s.AutoMinFragmentation = double.NaN;
        s.Normalize();
        Assert.Equal(0, s.AutoMinFragmentation);
    }
    [Fact]
    public void A_catch_up_shortly_before_the_next_date_covers_it()
    {
        var d = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Daily, ScheduleTime = "19:00" };
        // gestern verpasst, heute um 18:45 nachgeholt: um 19:00 nicht gleich noch einmal
        Assert.False(ScheduleCheck.IsDue(d, new DateTime(2026, 12, 22, 19, 0, 0), new DateTime(2026, 12, 22, 18, 45, 0)));
        // morgens nachgeholt: der Abendtermin bleibt
        Assert.True(ScheduleCheck.IsDue(d, new DateTime(2026, 12, 22, 19, 0, 0), new DateTime(2026, 12, 22, 8, 0, 0)));
        var w = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Weekly, ScheduleDays = [0], ScheduleTime = "19:00" };
        Assert.False(ScheduleCheck.IsDue(w, new DateTime(2026, 12, 20, 19, 0, 0), new DateTime(2026, 12, 20, 18, 40, 0)));
    }

    [Fact]
    public void Idle_maintenance_does_not_run_again_right_after_midnight()
    {
        var s = new AppSettings { LastAutoRun = new DateTime(2026, 12, 21, 23, 50, 0) };
        Assert.False(ScheduleCheck.IdleDue(s, new DateTime(2026, 12, 22, 0, 30, 0)));
        Assert.True(ScheduleCheck.IdleDue(s, new DateTime(2026, 12, 22, 12, 0, 0)));
    }
    [Fact]
    public void The_scheduled_task_also_starts_on_battery_and_old_ones_are_renewed()
    {
        const string exe = @"C:\Tools\Gimbo Defragger.exe";
        var s = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Daily, ScheduleTime = "03:00" };
        string xml = WindowsTasks.ScheduleXml(s, exe);
        Assert.Contains("<DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>", xml);
        Assert.True(ScheduleCheck.Matches(xml, s, exe));
        string old = xml.Replace("<DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>", "<DisallowStartIfOnBatteries>true</DisallowStartIfOnBatteries>");
        Assert.False(ScheduleCheck.Matches(old, s, exe));
    }
    [Theory]
    [InlineData(7, 0.85)]
    [InlineData(7, 0.6)]
    [InlineData(2, 0.85)]
    public void Closing_gaps_progress_ignores_files_that_stay(int seed, double fill)
    {
        // große alte Dateien, die stehen bleiben, sind keine Arbeit: sonst stand der Balken beim letzten Verschieben bei 50 %
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 400_000, Files = 2500, Seed = seed, Fill = fill, LargeShare = 0.05, Locked = 3 });
        var s = new AppSettings { LargeFileMb = 8 };
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(500);
        var e = new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 };
        double last = 0;
        int moves = 0;
        e.AfterEachMove = _ => { last = e.Status.Overall; moves++; };
        e.Run(JobKind.Consolidate, CancellationToken.None);
        Assert.True(moves > 0);
        Assert.True(last > 0.85, $"Balken beim letzten Verschieben {last:P1}");
    }
    [Fact]
    public void Maintenance_postponed_for_heat_is_retried_for_six_hours()
    {
        var t0 = new DateTime(2026, 12, 20, 3, 0, 0);
        var first = AutoPlan.HeatRetry(t0, null);
        Assert.Equal((t0.AddMinutes(45), t0.AddHours(6)), first);
        // weiter warm: erneut, die Frist bleibt ab der ersten Verschiebung
        var again = AutoPlan.HeatRetry(t0.AddHours(5.5), first!.Value.Until);
        Assert.Equal((t0.AddHours(6), t0.AddHours(6)), again);
        // Frist vorbei: bis zum nächsten Termin aufgeben
        Assert.Null(AutoPlan.HeatRetry(t0.AddHours(6), first.Value.Until));
    }
}
