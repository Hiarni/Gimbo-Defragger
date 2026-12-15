using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Neuerungen 1.1: Befehlszeile, Regeln je Laufwerk, einzelne Dateien, schnelle Ordner, Verläufe, Prüfung.</summary>
public class FeatureTests
{
    // ---------------- Befehlszeile ----------------

    [Fact]
    public void Cli_reads_optimize_with_drives_and_exit()
    {
        var c = CommandLine.Parse(["--optimize", "d:", "E:\\", "--exit"]);
        Assert.Null(c.Error);
        Assert.Equal(CliAction.Run, c.Action);
        Assert.Equal(JobKind.Optimize, c.Job);
        Assert.Equal(["D:", "E:"], c.Drives);
        Assert.True(c.Exit);
    }

    [Fact]
    public void Cli_files_keep_paths_and_find_drives()
    {
        var c = CommandLine.Parse(["--files", "D:\\Spiele\\a b.bin", "\"E:\\Ordner\""]);
        Assert.Null(c.Error);
        Assert.Equal(JobKind.Files, c.Job);
        Assert.Equal(["D:\\Spiele\\a b.bin", "E:\\Ordner"], c.Paths);
        Assert.Equal(["D:", "E:"], c.Drives);
    }

    [Fact]
    public void Cli_ignores_program_switches_and_reports_mistakes()
    {
        Assert.Equal(CliAction.None, CommandLine.Parse(["--tray", "--lang", "de", "--screenshots", "x"]).Action);
        Assert.Null(CommandLine.Parse(["--demo", "--auto"]).Error);
        Assert.NotNull(CommandLine.Parse(["--optimize"]).Error);          // kein Laufwerk
        Assert.NotNull(CommandLine.Parse(["--optimize", "D:", "--trim", "C:"]).Error);
        Assert.NotNull(CommandLine.Parse(["--gibtsnicht"]).Error);
        Assert.Null(CommandLine.Parse(["--boot"]).Error);                 // Windows-Laufwerk von selbst
        Assert.Null(CommandLine.Parse(["--maintain"]).Error);
        Assert.Equal(CliAction.Help, CommandLine.Parse(["/?"]).Action);
        Assert.True(CommandLine.Parse(["--trim", "--all"]).AllDrives);
    }

    // ---------------- Regeln je Laufwerk ----------------

    [Fact]
    public void Drive_rules_override_general_settings()
    {
        var s = new AppSettings { HddConsolidate = true, HddLargeToEnd = true, Exclusions = ["*.vhdx"] };
        s.DriveRules["D:"] = new DriveRule { Consolidate = false, Exclusions = ["D:\\VMs"] };
        var d = s.ForDrive("D:");
        Assert.False(d.HddConsolidate);
        Assert.True(d.HddLargeToEnd);
        Assert.Equal(["*.vhdx", "D:\\VMs"], d.Exclusions);
        Assert.Equal(["*.vhdx"], s.Exclusions); // Original unverändert
        var e = s.ForDrive("E:");
        Assert.True(e.HddConsolidate);
        var gentle = s.ForDrive("E:", gentle: true);
        Assert.False(gentle.HddConsolidate);
        Assert.False(gentle.HddLargeToEnd);
        Assert.False(gentle.HddBootFilesFront);
        Assert.Empty(gentle.FastFolders);
    }

    [Fact]
    public void Gentle_run_only_moves_what_the_estimate_counts()
    {
        var vol = Aged(seed: 7);
        // ein echter Ordner aus dem Modell, mit Laufwerksbuchstaben (sonst gälte er für kein Laufwerk)
        var probe = Analyzer.Analyze(vol, new AppSettings(), null, CancellationToken.None);
        string folder = probe.Files.Where(f => !f.IsDirectory && f.Movable)
            .GroupBy(f => Path.GetDirectoryName(probe.PathOf(f)) ?? "")
            .Where(g => g.Key.Length > 3 && g.Count(f => f.Fragments == 1) >= 3).First().Key;
        var s = new AppSettings { HddConsolidate = true, HddLargeToEnd = true, HddBootFilesFront = true, FastFolders = [folder] };
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        var fast = model.Files.Where(f => (f.Flags & FileFlags.Fast) != 0 && !f.IsDirectory && f.Fragments == 1).ToList();
        Assert.NotEmpty(fast);
        var fastBefore = fast.ToDictionary(f => f, f => f.Extents);
        var gentle = s.ForDrive(model.Info.Letter, gentle: true);
        var (bytes, bound) = ShadowCopies.Estimate(model, gentle, JobKind.Optimize);
        bool atLeast = bound == GrowthBound.AtLeast;
        Assert.False(atLeast);
        Assert.True(bytes > 0);
        Assert.Equal(GrowthBound.AtLeast, ShadowCopies.Estimate(model, s, JobKind.Optimize).Bound);
        model.BuildMap(1000);
        var engine = new DefragEngine(vol, model, gentle) { BusyWait = TimeSpan.Zero };
        var report = engine.Run(JobKind.Optimize, CancellationToken.None);
        Assert.True(report.BytesMoved > 0);
        Assert.True(report.BytesMoved <= bytes, $"verschoben {report.BytesMoved}, geschätzt {bytes}");
        // schonend: schnelle Ordner kommen nicht nach vorn, ihre Dateien am Stück bleiben liegen
        Assert.All(fast, f => Assert.True(Extents.SameLayout(fastBefore[f], f.Extents), $"{f.Name} wurde verschoben"));
    }

    [Fact]
    public void Restore_point_room_and_growth()
    {
        var before = new ShadowInfo(3, 4L << 30, 10L << 30, null);
        Assert.Equal(6L << 30, before.Room);
        Assert.Null(new ShadowInfo(3, 4L << 30, long.MaxValue, null).Room); // ohne Grenze
        Assert.Null(new ShadowInfo(3, 4L << 30, 0, null).Room);
        var after = before with { Count = 2, UsedBytes = 7L << 30 };
        string text = after.GrowthSince(before)!;
        Assert.Contains("+3", text);
        Assert.Contains(L.T("1 älteren Punkt", "1 older point"), text);
        Assert.Null(after.GrowthSince(null));
    }

    // ---------------- Einzelne Dateien und schnelle Ordner ----------------

    private static SimVolume Aged(int seed = 5) =>
        SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 1800, Seed = seed, Fill = 0.6 });

    [Fact]
    public void Files_job_only_touches_chosen_files()
    {
        var vol = Aged();
        var s = new AppSettings();
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        model.BuildMap(1000);
        var target = model.Files.Where(f => f.Fragments > 2 && f.Movable && !f.IsDirectory).OrderByDescending(f => f.Fragments).First();
        string path = model.PathOf(target);
        var before = model.Files.ToDictionary(f => f.Id, f => f.Extents);
        var engine = new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000, Only = Classifier.Matcher(model, [path]) };
        var report = engine.Run(JobKind.Files, CancellationToken.None);
        Assert.False(report.Cancelled);
        Assert.Equal(1, target.Fragments);
        foreach (var f in model.Files.Where(f => f != target))
            Assert.True(Extents.SameLayout(before[f.Id], f.Extents), $"{f.Name} wurde verschoben");
        Assert.Null(vol.Verify());
    }

    [Fact]
    public void Matcher_takes_folders_with_everything_below()
    {
        var vol = Aged();
        var model = Analyzer.Analyze(vol, new AppSettings(), null, CancellationToken.None);
        var some = model.Files.First(f => !f.IsDirectory && model.PathOf(f).Count(ch => ch == '\\') >= 2);
        string folder = Path.GetDirectoryName(model.PathOf(some))!;
        var m = Classifier.Matcher(model, [folder + "\\"]);
        Assert.True(m(some));
        Assert.All(model.Files.Where(m), f =>
        {
            string p = model.PathOf(f);
            if (!p.Equals(folder, StringComparison.OrdinalIgnoreCase)) Assert.StartsWith(folder + "\\", p, StringComparison.OrdinalIgnoreCase);
        });
        // Geschwisterordner, dessen Name mit dem gewählten beginnt, gehört nicht dazu
        Assert.False(m(new FileItem { Name = "x.bin", Path = folder + "2\\x.bin" }));
        Assert.True(m(new FileItem { Name = "x.bin", Path = folder + "\\tief\\x.bin" }));
    }

    [Fact]
    public void Fast_folders_move_to_the_front_and_never_count_as_cold()
    {
        var vol = Aged(seed: 9);
        var probe = Analyzer.Analyze(vol, new AppSettings(), null, CancellationToken.None);
        // der Ordner, dessen Dateien im Mittel am weitesten hinten liegen
        string folder = probe.Files.Where(f => !f.IsDirectory && f.Movable)
            .GroupBy(f => Path.GetDirectoryName(probe.PathOf(f)) ?? "")
            .Where(g => g.Key.Length > 3 && g.Count() >= 5)
            .OrderByDescending(g => g.Average(f => (double)f.FirstLcn)).First().Key;
        var s = new AppSettings { FastFolders = [folder], HddBootFilesFront = false, HddLargeToEnd = true, HddConsolidate = false };
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        model.BuildMap(1000);
        var fast = model.Files.Where(f => (f.Flags & FileFlags.Fast) != 0 && !f.IsDirectory).ToList();
        Assert.NotEmpty(fast);
        Assert.All(fast, f => Assert.False(Classifier.IsCold(f, s)));
        double before = fast.Average(f => (double)f.FirstLcn);
        new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 }.Run(JobKind.Optimize, CancellationToken.None);
        double after = fast.Average(f => (double)f.FirstLcn);
        Assert.True(after < before, $"schnelle Dateien nicht nach vorn: {before:N0} → {after:N0}");
        Assert.Null(vol.Verify());
    }

    // ---------------- Verläufe ----------------

    [Fact]
    public void Health_compare_reports_only_increases()
    {
        var a = new HealthSample { Reallocated = 0, Pending = 2, WarnTempMinutes = 10, CritTempMinutes = 0 };
        var b = new HealthSample { Reallocated = 8, Pending = 1, WarnTempMinutes = 25, CritTempMinutes = 0 };
        var c = HealthHistory.Compare(a, b);
        Assert.Equal(2, c.Count);
        Assert.Contains(c, x => x is { Critical: true, Before: 0, After: 8 });
        Assert.Contains(c, x => x is { Heat: true, Before: 10, After: 25 });
    }

    [Fact]
    public void Health_record_warns_once_per_increase()
    {
        string file = Path.Combine(Path.GetTempPath(), $"gimbo-hh-{Guid.NewGuid():N}.json");
        HealthHistory.OverridePath = file;
        try
        {
            var day = new DateTime(2026, 11, 1, 10, 0, 0);
            Assert.Empty(HealthHistory.Record("k", new DriveHealth { Reallocated = 0 }, day));
            Assert.Single(HealthHistory.Record("k", new DriveHealth { Reallocated = 4 }, day.AddDays(1)));
            Assert.Empty(HealthHistory.Record("k", new DriveHealth { Reallocated = 4 }, day.AddDays(1).AddHours(3)));
            var trend = HealthHistory.Trend(HealthHistory.Load("k"))!;
            Assert.Equal(2, trend.Samples); // ein Punkt je Tag
            Assert.True(trend.Worse);
        }
        finally
        {
            HealthHistory.OverridePath = null;
            SafeFile.Delete(file);
        }
    }

    [Fact]
    public void Forecast_uses_growth_since_last_run()
    {
        var t = new DateTime(2026, 10, 1);
        var pts = new List<FragPoint>
        {
            new(t, 0.10), new(t.AddDays(10), 0.002, true),
            new(t.AddDays(17), 0.012), new(t.AddDays(24), 0.022), new(t.AddDays(31), 0.032),
        };
        var f = FragHistory.Forecast(pts, 5)!;
        Assert.InRange(f.PerWeek, 0.9, 1.1);                 // 1 Prozentpunkt pro Woche
        Assert.InRange(f.DaysUntilThreshold!.Value, 10, 16); // von 3,2 % auf 5 % ≈ 13 Tage
        Assert.Null(FragHistory.Forecast([new(t, 0.01)], 5));
    }

    // ---------------- Laufwerk prüfen ----------------

    [Fact]
    public void Check_output_is_interpreted()
    {
        Assert.True(DiskCheck.Interpret(0, "Phase 1 …\nWindows hat das Dateisystem überprüft und keine Probleme festgestellt.\nKeine weiteren Aktionen erforderlich.").Ok);
        Assert.True(DiskCheck.Interpret(0, "Windows has scanned the file system and found no problems.").Ok);
        var bad = DiskCheck.Interpret(3, "Windows hat Probleme im Dateisystem gefunden.\nFühren Sie \"chkdsk /spotfix\" aus, um die Probleme zu beheben.");
        Assert.False(bad.Ok);
        Assert.True(bad.Problems);
        var denied = DiskCheck.Interpret(3, "Zugriff verweigert, da Sie keine ausreichenden Berechtigungen haben.");
        Assert.False(denied.Ok);
        Assert.False(denied.Problems);
        Assert.Equal("D: /scan", DiskCheck.Arguments("D:", ntfs: true));
        Assert.Equal("E:", DiskCheck.Arguments("E:\\", ntfs: false));
    }

    /// <summary>Viel Fortschritt auf der Fehlerausgabe darf das Programm nicht blockieren (so hing „Laufwerk prüfen“ in 1.1.0).</summary>
    [Fact]
    public async Task Check_reads_both_outputs_without_blocking()
    {
        string bat = Path.Combine(Path.GetTempPath(), $"gimbo-chk-{Guid.NewGuid():N}.cmd");
        File.WriteAllText(bat, "@echo off\r\necho Stage 1: Examining basic file system structure ...\r\n" +
            "for /L %%i in (1,1,4000) do echo Progress: %%i of 4000 done; Stage:  5%%; Total:  7%%; ETA:   0:00:10 .. 1>&2\r\n" +
            "echo Stage 2: Examining file name linkage ...\r\necho Progress: 9 of 9 done; Stage: 100%%; Total: 100%%\r\n" +
            "echo Windows has scanned the file system and found no problems.\r\n");
        try
        {
            var stages = new List<int>();
            double last = 0;
            var run = DiskCheck.RunToolAsync("cmd.exe", $"/c \"{bat}\"", new SyncProgress<double>(p => last = p), CancellationToken.None, new SyncProgress<int>(stages.Add));
            // großzügig: ein Hänger bliebe ewig stehen, unter Last (parallele Tests, voller PC) dauert cmd aber auch mal über 30 s
            Assert.Same(run, await Task.WhenAny(run, Task.Delay(TimeSpan.FromSeconds(120))));
            var r = await run;
            Assert.True(r.Ok, r.Summary);
            Assert.Equal(1.0, last);
            Assert.Equal([1, 2], stages);
        }
        finally
        {
            File.Delete(bat);
        }
    }

    [Fact]
    public async Task Check_stops_at_once_when_cancelled()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            DiskCheck.RunToolAsync("cmd.exe", "/c ping -n 30 127.0.0.1", null, cts.Token));
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(5), $"Abbrechen dauerte {sw.Elapsed}");
    }

    [Fact]
    public async Task Pause_stops_moving_and_the_clock()
    {
        var vol = Aged(seed: 3);
        var s = new AppSettings();
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        model.BuildMap(1000);
        var engine = new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 64 };
        int moves = 0;
        engine.AfterEachMove = _ => { Interlocked.Increment(ref moves); Thread.Sleep(2); };
        var run = Task.Run(() => engine.Run(JobKind.Optimize, CancellationToken.None));
        for (int i = 0; i < 500 && Volatile.Read(ref moves) < 3; i++) await Task.Delay(5);
        engine.Pause();
        // laufender Schritt endet noch: warten, bis der Zähler steht (feste Zeit reicht nicht, wenn schwere Tests parallel laufen)
        int atPause;
        do { atPause = Volatile.Read(ref moves); await Task.Delay(150); } while (Volatile.Read(ref moves) != atPause);
        var clock = engine.Status.Elapsed;
        await Task.Delay(400);
        Assert.Equal(atPause, Volatile.Read(ref moves));
        Assert.True(engine.Status.Elapsed - clock < TimeSpan.FromMilliseconds(50), "Uhr lief in der Pause weiter");
        Assert.True(engine.Status.Paused);
        engine.Resume();
        var report = await run;
        Assert.False(report.Cancelled);
        Assert.True(moves > atPause);
        Assert.Null(vol.Verify());
    }

    [Fact]
    public void Helper_program_can_be_paused()
    {
        using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c ping -n 30 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true })!;
        try
        {
            Assert.True(ProcessPause.Suspend(p));
            Assert.True(ProcessPause.Resume(p));
        }
        finally
        {
            p.Kill(true);
        }
    }

    private sealed class SyncProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

    [Fact]
    public void Resume_task_xml_is_valid()
    {
        var xml = WindowsTasks.LogonXml(@"C:\x\Gimbo Defragger.exe", "--resume --tray");
        Assert.Contains("--resume --tray", xml);
        System.Xml.Linq.XDocument.Parse(xml);
    }
}
