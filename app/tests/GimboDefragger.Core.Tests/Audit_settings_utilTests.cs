using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

/// <summary>Laden und Speichern der Einstellungen, Befehlszeile, Zeitanzeige, Update-Austausch.</summary>
public class Audit_settings_utilTests
{
    private static string NewDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gimbo-audit-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void RemoveDir(string dir)
    {
        try
        {
            foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                File.SetAttributes(f, FileAttributes.Normal);
            Directory.Delete(dir, true);
        }
        catch
        {
        }
    }

    [Fact]
    public void The_pending_shutdown_survives_saving()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gimbo-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var file = Path.Combine(dir, "settings.json");
            var at = new DateTime(2026, 12, 22, 23, 0, 0);
            AppSettings.OverridePath = file;
            Assert.True(new AppSettings { ShutdownAt = at, ShutdownReports = 2 }.Save());
            var back = AppSettings.Load();
            Assert.Equal(at, back.ShutdownAt);
            Assert.Equal(2, back.ShutdownReports);
        }
        finally
        {
            AppSettings.OverridePath = null;
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Settings_behind_a_linked_data_folder_count_as_unreadable()
    {
        // der Prozess mit Adminrechten liest nicht durch die Verknüpfung: ohne Datei dahinter keine Standardwerte, die Autostart und Zeitplan abräumen
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), $"gimbo-link-{Guid.NewGuid():N}");
        string target = Path.Combine(root, "ziel"), link = Path.Combine(root, "link");
        Directory.CreateDirectory(target);
        try
        {
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"") { CreateNoWindow = true, UseShellExecute = false }))
                p!.WaitForExit();
            Assert.True(Directory.Exists(link));
            AppSettings.OverridePath = Path.Combine(link, "settings.json");
            Assert.True(AppSettings.Load().LoadFailed);
            AppSettings.OverridePath = Path.Combine(target, "settings.json");
            Assert.False(AppSettings.Load().LoadFailed);
        }
        finally
        {
            AppSettings.OverridePath = null;
            try { Directory.Delete(link); } catch { }
            RemoveDir(root);
        }
    }

    /// <summary>Lädt Einstellungen aus einem eigenen Ordner: settings.json und optional .bak mit dem angegebenen Inhalt.</summary>
    private static void WithSettings(string? target, string? bak, Action<string> test)
    {
        var dir = NewDir();
        var file = Path.Combine(dir, "settings.json");
        if (target != null) File.WriteAllText(file, target);
        if (bak != null) File.WriteAllText(file + ".bak", bak);
        AppSettings.OverridePath = file;
        try
        {
            test(file);
        }
        finally
        {
            AppSettings.OverridePath = null;
            RemoveDir(dir);
        }
    }

    [Fact]
    public void Unknown_enum_names_keep_the_other_settings()
    {
        const string json = """
            {
              "Theme": "Neon",
              "After": "Explode",
              "Language": 42,
              "ScheduleFrequency": "Hourly",
              "Exclusions": [ "D:\\VMs\\*" ],
              "DriveRules": { "D:": { "Consolidate": false, "Exclusions": [ "*.vhdx" ] } },
              "Pending": [
                { "Drive": "D:", "Job": "Teleport" },
                { "Drive": "E:", "Job": "Optimize" }
              ]
            }
            """;
        WithSettings(json, null, _ =>
        {
            var s = AppSettings.Load();
            Assert.False(s.LoadFailed);
            Assert.Equal(["D:\\VMs\\*"], s.Exclusions);
            Assert.Equal(["*.vhdx"], s.DriveRules["D:"].Exclusions);
            Assert.False(s.DriveRules["D:"].Consolidate);
            Assert.Equal(ThemeChoice.System, s.Theme);
            Assert.Equal(AfterRunAction.Nothing, s.After);
            Assert.Equal(UiLanguage.Auto, s.Language);
            Assert.Equal(ScheduleFrequency.Weekly, s.ScheduleFrequency);
            // der Lauf mit unbekanntem Auftrag wird verworfen, nicht als anderer Auftrag fortgesetzt
            var p = Assert.Single(s.Pending);
            Assert.Equal("E:", p.Drive);
            Assert.Equal(JobKind.Optimize, p.Job);
        });
    }

    [Fact]
    public void Null_collections_load_as_empty_and_ForDrive_works()
    {
        const string json = """
            {
              "Pending": null, "DriveRules": null, "FastFolders": null, "Exclusions": null, "AutoDrives": null,
              "Known": null, "CheckedDrives": null, "ScheduleDays": null, "ScheduleTime": null
            }
            """;
        WithSettings(json, null, _ =>
        {
            var s = AppSettings.Load();
            Assert.False(s.LoadFailed);
            Assert.Empty(s.Pending);
            Assert.Empty(s.DriveRules);
            Assert.Empty(s.FastFolders);
            Assert.Empty(s.Exclusions);
            Assert.Empty(s.AutoDrives);
            Assert.Empty(s.Known);
            Assert.Empty(s.CheckedDrives);
            Assert.Equal([0], s.ScheduleDays);
            Assert.Equal("03:00", s.ScheduleTime);
            Assert.NotNull(s.ForDrive("D:"));
        });
    }

    [Fact]
    public void Null_entries_inside_collections_are_removed()
    {
        const string json = """
            {
              "Exclusions": [ null, "*.iso" ],
              "DriveRules": { "D:": { "Exclusions": null }, "E:": null },
              "Known": { "F:": null },
              "Pending": [ null, { "Drive": "D:", "Job": "Defragment" } ]
            }
            """;
        WithSettings(json, null, _ =>
        {
            var s = AppSettings.Load();
            Assert.False(s.LoadFailed);
            Assert.Equal(["*.iso"], s.Exclusions);
            Assert.Empty(s.DriveRules["D:"].Exclusions);
            Assert.False(s.DriveRules.ContainsKey("E:"));
            Assert.Empty(s.Known);
            Assert.Single(s.Pending);
            Assert.Equal(["*.iso"], s.ForDrive("D:").Exclusions);
        });
    }

    [Fact]
    public void Trailing_commas_and_comments_are_readable()
    {
        const string json = """
            {
              // eigene Ausschlüsse
              "Exclusions": [ "*.vhdx", ],
              "LargeFileMb": 512,
            }
            """;
        WithSettings(json, null, _ =>
        {
            var s = AppSettings.Load();
            Assert.False(s.LoadFailed);
            Assert.Equal(["*.vhdx"], s.Exclusions);
            Assert.Equal(512, s.LargeFileMb);
        });
    }

    [Fact]
    public void Broken_settings_use_the_backup_and_keep_it_after_saving()
    {
        const string good = """{ "Exclusions": [ "D:\\VMs\\*" ], "ReportRunDays": 7 }""";
        WithSettings("{ kaputt", good, file =>
        {
            var s = AppSettings.Load();
            Assert.False(s.LoadFailed);
            Assert.True(s.RestoredFromBackup);
            Assert.Equal(["D:\\VMs\\*"], s.Exclusions);
            // die unlesbare Datei ist weggesichert
            Assert.NotNull(s.BrokenCopy);
            Assert.Equal("{ kaputt", File.ReadAllText(s.BrokenCopy!));

            s.Save();
            // die gute Sicherung wurde nicht mit der kaputten Datei überschrieben
            Assert.Contains("VMs", File.ReadAllText(file + ".bak"));
            s.Save();
            Assert.Contains("VMs", File.ReadAllText(file + ".bak"));

            var again = AppSettings.Load();
            Assert.False(again.RestoredFromBackup);
            Assert.Equal(["D:\\VMs\\*"], again.Exclusions);
            Assert.Equal(7, again.ReportRunDays);
            Assert.Null(again.BrokenCopy);
        });
    }

    [Fact]
    public void Unreadable_settings_and_backup_are_never_overwritten()
    {
        WithSettings("{ kaputt", "{ auch kaputt", file =>
        {
            var s = AppSettings.Load();
            Assert.True(s.LoadFailed);
            Assert.NotNull(s.BrokenCopy);
            // nochmal laden legt keine zweite Kopie mit gleichem Inhalt an (eine Sekunde später: der Name trägt die Uhrzeit)
            Thread.Sleep(1100);
            AppSettings.Load();
            var dir = Path.GetDirectoryName(file)!;
            Assert.Single(Directory.GetFiles(dir, "settings.json.defekt-*"));
            Assert.Single(Directory.GetFiles(dir, "settings.json.bak.defekt-*"));

            s.Save();
            // die alte Sicherung wird nicht mit der kaputten Datei überschrieben
            Assert.Equal("{ auch kaputt", File.ReadAllText(file + ".bak"));
            s.Save();
            // beide Originale liegen weiter als Kopie daneben
            Assert.Equal("{ kaputt", File.ReadAllText(Directory.GetFiles(dir, "settings.json.defekt-*")[0]));
            Assert.Equal("{ auch kaputt", File.ReadAllText(Directory.GetFiles(dir, "settings.json.bak.defekt-*")[0]));
            Assert.False(AppSettings.Load().LoadFailed);
        });
    }

    [Fact]
    public void A_failed_replace_still_keeps_the_last_good_settings_as_backup()
    {
        WithSettings("""{ "ReportRunDays": 9 }""", """{ "ReportRunDays": 7 }""", file =>
        {
            var s = AppSettings.Load();
            // schreibgeschützt: Ersetzen samt Sicherung scheitert, die Sicherung entsteht dann durch Kopieren
            File.SetAttributes(file, FileAttributes.ReadOnly);
            try { s.Save(); }
            finally { File.SetAttributes(file, FileAttributes.Normal); }
            Assert.Contains("9", File.ReadAllText(file + ".bak"));
        });
    }

    [Fact]
    public void A_backup_that_could_not_be_copied_aside_is_not_replaced()
    {
        WithSettings(null, "{ kaputt", file =>
        {
            AppSettings s;
            // Sicherung unlesbar und beim Laden gesperrt: ließ sich nicht wegsichern
            using (new FileStream(file + ".bak", FileMode.Open, FileAccess.Read, FileShare.None))
                s = AppSettings.Load();
            // inzwischen legt ein zweiter Prozess die Einstellungen an
            File.WriteAllText(file, "{}");
            s.Save();
            Assert.Equal("{ kaputt", File.ReadAllText(file + ".bak"));
        });
    }

    [Fact]
    public void Settings_locked_while_loading_are_copied_before_saving()
    {
        WithSettings("""{ "ReportRunDays": 9 }""", """{ "ReportRunDays": 7 }""", file =>
        {
            AppSettings s;
            // beim Laden länger gesperrt (Virenscanner, Synchronisierung): weder lesbar noch wegzusichern
            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
                s = AppSettings.Load();
            Assert.True(s.RestoredFromBackup);
            Assert.Null(s.BrokenCopy);
            s.Save();
            // die neuere Fassung liegt jetzt als Kopie daneben statt überschrieben zu sein
            Assert.NotNull(s.BrokenCopy);
            Assert.Contains("9", File.ReadAllText(s.BrokenCopy!));
        });
    }

    [Fact]
    public void Cli_files_with_bare_drive_means_the_whole_drive()
    {
        var c = CommandLine.Parse(["--files", "D:"]);
        Assert.Null(c.Error);
        Assert.Equal([@"D:\"], c.Paths);
        Assert.Equal(["D:"], c.Drives);
        Assert.Equal([@"E:\"], CommandLine.Parse(["--files", @"e:\"]).Paths);
        // „D:datei“ bleibt ein Pfad (relativ zum aktuellen Ordner auf D:)
        Assert.NotEqual(@"D:\", CommandLine.Parse(["--files", "D:datei"]).Paths.Single());
    }

    [Fact]
    public void Save_keeps_previous_version_as_backup()
    {
        WithSettings(null, null, file =>
        {
            var s = new AppSettings { LargeFileMb = 100 };
            s.Save();
            Assert.False(File.Exists(file + ".bak"));
            s.LargeFileMb = 200;
            s.Save();
            Assert.Contains("200", File.ReadAllText(file));
            Assert.Contains("\"LargeFileMb\": 100", File.ReadAllText(file + ".bak"));
            Assert.False(File.Exists(file + ".tmp"));
        });
    }

    /// <summary>„Warm“ steht hinten: als Zahl gespeicherte ältere Auswahlen behalten ihre Bedeutung.</summary>
    [Theory]
    [InlineData("1", ThemeChoice.Light)]
    [InlineData("2", ThemeChoice.Dark)]
    [InlineData("99", ThemeChoice.System)]
    [InlineData("\"Warm\"", ThemeChoice.Warm)]
    public void Theme_loads_older_numbers_and_warm(string stored, ThemeChoice expected)
    {
        WithSettings($$"""{"Theme":{{stored}}}""", null, file =>
        {
            var s = AppSettings.Load();
            Assert.Equal(expected, s.Theme);
            s.Save();
            Assert.Contains($"\"{expected}\"", File.ReadAllText(file));
            Assert.Equal(expected, AppSettings.Load().Theme);
        });
    }

    [Fact]
    public void Save_then_Load_gives_the_same_values()
    {
        WithSettings(null, null, _ =>
        {
            var s = new AppSettings
            {
                Language = UiLanguage.English,
                Theme = ThemeChoice.Dark,
                After = AfterRunAction.Hibernate,
                ScheduleFrequency = ScheduleFrequency.Monthly,
                ScheduleDays = [1, 3],
                ScheduleTime = "04:15",
                ReportRunDays = 0,
                HistoryKeepDays = 90,
                Exclusions = ["*.vhdx"],
                FastFolders = ["D:\\Spiele"],
                AutoDrives = ["D:"],
                DriveRules = { ["D:"] = new DriveRule { LargeToEnd = false, Exclusions = ["D:\\VMs\\*"] } },
                Known = { ["D:"] = new KnownDrive(0.25, new DateTime(2026, 1, 2, 3, 4, 5), 123456789) },
                CheckedDrives = { ["D:"] = new DateTime(2026, 2, 3) },
                Pending = [new PendingRun { Drive = "D:", Job = JobKind.Files, Started = new DateTime(2026, 3, 4), Paths = ["D:\\x.bin"] }],
            };
            s.Save();
            var t = AppSettings.Load();
            var opts = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
            Assert.Equal(JsonSerializer.Serialize(s, opts), JsonSerializer.Serialize(t, opts));
            Assert.Equal(0, t.ReportRunDays);
        });
    }

    [Fact]
    public void Report_all_runs_survives_normalize()
    {
        var s = new AppSettings { ReportRunDays = 0 };
        s.Normalize();
        Assert.Equal(0, s.ReportRunDays);
        s.ReportRunDays = -5;
        s.Normalize();
        Assert.Equal(0, s.ReportRunDays);
        s.ReportRunDays = 30;
        s.Normalize();
        Assert.Equal(30, s.ReportRunDays);
    }

    [Fact]
    public void Cli_files_resolve_relative_paths()
    {
        var c = CommandLine.Parse(["--files", "spiel.bin", ".\\Ordner", "D:\\Spiele\\a.bin"]);
        Assert.Null(c.Error);
        Assert.Equal([Path.GetFullPath("spiel.bin"), Path.GetFullPath("Ordner"), "D:\\Spiele\\a.bin"], c.Paths);
        Assert.All(c.Paths, p => Assert.True(Path.IsPathFullyQualified(p)));
        var cwdDrive = CommandLine.DriveOf(Path.GetFullPath("spiel.bin")[..2]);
        if (cwdDrive != null) Assert.Contains(cwdDrive, c.Drives);
        Assert.Contains("D:", c.Drives);
    }

    [Fact]
    public void Cli_files_forward_absolute_paths_to_running_instance()
    {
        string[] args = ["--files", "spiel.bin", "--exit"];
        var c = CommandLine.Parse(args);
        var fwd = CommandLine.ForwardArgs(c);
        Assert.Equal([CommandLine.DriveOf(Path.GetFullPath("spiel.bin")[..2])!, "--files", Path.GetFullPath("spiel.bin"), "--exit"], fwd);
        // so geparst wie beim Empfänger: dieselben Pfade
        Assert.Equal(c.Paths, CommandLine.Parse(fwd).Paths);

        string[] opt = ["--optimize", "D:"];
        Assert.Equal(opt, CommandLine.ForwardArgs(CommandLine.Parse(opt)));
        Assert.Equal(["--maintain", "--all", "--exit"], CommandLine.ForwardArgs(CommandLine.Parse(["--pflegen", "--alle", "--beenden"])));
        // interne Schalter aus einem untergeschobenen Auftrag gehen nicht weiter, unbekannte machen ihn ungültig
        Assert.Equal(opt, CommandLine.ForwardArgs(CommandLine.Parse(["--optimize", "D:", "--screenshots", @"C:\x", "--tray"])));
        Assert.NotNull(CommandLine.Parse(["--optimize", "D:", "--deinstallieren"]).Error);
        // Laufwerke vor --files kommen mit an
        var files = CommandLine.Parse(["D:", "--files", @"C:\x.bin"]);
        Assert.Equal(files.Drives, CommandLine.Parse(CommandLine.ForwardArgs(files)).Drives);
        Assert.Equal(files.Paths, CommandLine.Parse(CommandLine.ForwardArgs(files)).Paths);
    }

    [Fact]
    public void Cli_files_report_invalid_paths()
    {
        Assert.NotNull(CommandLine.Parse(["--files", "D:\\a\0b"]).Error);
        Assert.NotNull(CommandLine.Parse(["--files", "\"\""]).Error); // nichts übrig: mindestens eine Datei nötig
    }

    [Fact]
    public void Time_shows_days_beyond_100_hours()
    {
        Assert.Equal("01:01:01", Fmt.Time(3661));
        Assert.Equal("99:59:59", Fmt.Time(359999));
        var big = Fmt.Time(155 * 3600);
        Assert.NotEqual("--:--:--", big);
        Assert.StartsWith("6", big);      // 6 Tage
        Assert.Contains("11", big);       // 11 Stunden
        Assert.NotEqual("--:--:--", Fmt.Time(99 * 86400));
        Assert.Equal("--:--:--", Fmt.Time(double.NaN));
        Assert.Equal("--:--:--", Fmt.Time(-1));
    }

    [Fact]
    public void EndAt_names_the_day_when_needed()
    {
        var now = new DateTime(2026, 12, 7, 10, 0, 0);
        Assert.Equal("14:30", Fmt.EndAt(now, now.AddHours(4.5)));
        var tomorrow = Fmt.EndAt(now, now.AddDays(1));
        Assert.EndsWith("10:00", tomorrow);
        Assert.NotEqual("10:00", tomorrow);
        var far = Fmt.EndAt(now, new DateTime(2026, 12, 23, 9, 0, 0));
        Assert.Contains("23", far);      // mit Datum, nicht nur Wochentag
        Assert.EndsWith("09:00", far);
    }

    [Fact]
    public void Describe_turns_http_errors_into_own_texts()
    {
        var limit = new HttpRequestException("Response status code does not indicate success: 403 (rate limit exceeded).", null, HttpStatusCode.Forbidden);
        var many = new HttpRequestException("x", null, HttpStatusCode.TooManyRequests);
        var server = new HttpRequestException("y", null, HttpStatusCode.BadGateway);
        var offline = new HttpRequestException("No such host is known. (api.github.com:443)");
        Assert.NotEqual(limit.Message, AppUpdate.Describe(limit));
        Assert.Equal(AppUpdate.Describe(limit), AppUpdate.Describe(many));
        Assert.Contains("502", AppUpdate.Describe(server));
        Assert.NotEqual(offline.Message, AppUpdate.Describe(offline));
        var timeout = new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout");
        Assert.NotEqual(timeout.Message, AppUpdate.Describe(timeout));
        // vom Nutzer abgebrochen: keine Zeitüberschreitung melden
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.Equal(timeout.Message, AppUpdate.Describe(timeout, cts.Token));
        // eigene Meldungen sind schon zweisprachig
        var own = new InvalidOperationException("Eigene Meldung");
        Assert.Equal("Eigene Meldung", AppUpdate.Describe(own));
    }

    /// <summary>Eine echte, große Windows-DLL mit Versionsangabe ≥ 10 als „neue EXE“.</summary>
    private static string ValidExe => typeof(object).Assembly.Location;

    private static string Zip(string dir, string name, string? entryName)
    {
        var zip = Path.Combine(dir, name);
        using var z = ZipFile.Open(zip, ZipArchiveMode.Create);
        if (entryName != null) z.CreateEntryFromFile(ValidExe, entryName, CompressionLevel.NoCompression);
        else z.CreateEntry("liesmich.txt");
        return zip;
    }

    private static async Task WithUpdateDir(Func<string, string, string, Task> test)
    {
        var dir = NewDir();
        var src = Path.Combine(dir, "quelle");
        Directory.CreateDirectory(src);
        var exe = Path.Combine(dir, AppUpdate.ExeName);
        File.WriteAllText(exe, "ALT");
        try
        {
            await test(dir, src, exe);
        }
        finally
        {
            RemoveDir(dir);
        }
    }

    [Fact]
    public Task Prepare_with_wrong_checksum_throws_and_leaves_nothing() => WithUpdateDir(async (_, src, exe) =>
    {
        var zip = Zip(src, "Gimbo-Defragger-1.0.0.zip", AppUpdate.ExeName);
        var release = new AppRelease(new Version(1, 0, 0), LocalFile: zip, Sha256: new string('0', 64));
        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(null, release, exe));
        Assert.False(File.Exists(exe + ".new"));
        Assert.Equal("ALT", File.ReadAllText(exe));
    });

    [Fact]
    public Task Prepare_without_program_in_zip_throws() => WithUpdateDir(async (_, src, exe) =>
    {
        var zip = Zip(src, "Gimbo-Defragger-1.0.0.zip", null);
        var release = new AppRelease(new Version(1, 0, 0), LocalFile: zip);
        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(null, release, exe));
        Assert.False(File.Exists(exe + ".new"));
    });

    [Fact]
    public Task Prepare_from_good_zip_with_checksum_works() => WithUpdateDir(async (_, src, exe) =>
    {
        var zip = Zip(src, "Gimbo-Defragger-1.0.0.zip", AppUpdate.ExeName);
        string hash;
        using (var fs = File.OpenRead(zip)) hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(fs)).ToLowerInvariant();
        var release = new AppRelease(new Version(1, 0, 0), LocalFile: zip, Sha256: hash);
        var newExe = await AppUpdate.PrepareAsync(null, release, exe);
        Assert.Equal(new FileInfo(ValidExe).Length, new FileInfo(newExe).Length);
    });

    [Fact]
    public Task Prepare_with_too_low_version_deletes_new_exe() => WithUpdateDir(async (_, src, exe) =>
    {
        var zip = Zip(src, "Gimbo-Defragger-999.0.0.zip", AppUpdate.ExeName);
        var release = new AppRelease(new Version(999, 0, 0), LocalFile: zip);
        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(null, release, exe));
        Assert.False(File.Exists(exe + ".new"));
    });

    [Fact]
    public Task Swap_with_locked_new_exe_keeps_old_program() => WithUpdateDir((_, _, exe) =>
    {
        var newExe = exe + ".new";
        File.WriteAllText(newExe, "NEU");
        using (new FileStream(newExe, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.ThrowsAny<Exception>(() => AppUpdate.Swap(exe, newExe));
        Assert.Equal("ALT", File.ReadAllText(exe));
        Assert.False(File.Exists(exe + ".old"));
        Assert.Equal("NEU", File.ReadAllText(newExe));
        return Task.CompletedTask;
    });

    [Fact]
    public Task Swap_puts_new_program_in_place() => WithUpdateDir((_, _, exe) =>
    {
        var newExe = exe + ".new";
        File.WriteAllText(newExe, "NEU");
        File.WriteAllText(exe + ".old", "SEHR ALT");
        File.SetAttributes(exe + ".old", FileAttributes.ReadOnly);
        AppUpdate.Swap(exe, newExe);
        Assert.Equal("NEU", File.ReadAllText(exe));
        Assert.Equal("ALT", File.ReadAllText(exe + ".old"));
        Assert.False(File.Exists(newExe));
        return Task.CompletedTask;
    });

    [Fact]
    public Task CleanupOld_removes_leftovers() => WithUpdateDir((dir, _, exe) =>
    {
        File.WriteAllText(exe + ".old", "a");
        File.WriteAllText(exe + ".new", "b");
        File.SetAttributes(exe + ".new", FileAttributes.ReadOnly);
        var part = Path.Combine(dir, ".gimbo-update-abc123.zip");
        File.WriteAllText(part, "c");
        AppUpdate.CleanupOld(exe);
        Assert.False(File.Exists(exe + ".old"));
        Assert.False(File.Exists(exe + ".new"));
        Assert.False(File.Exists(part));
        Assert.Equal("ALT", File.ReadAllText(exe));
        return Task.CompletedTask;
    });

    [Fact]
    public void Idle_after_one_minute_is_raised_to_two()
    {
        // ab 1 Minute hielte sich die Leerlauf-Pflege sofort selbst an, „PC wird benutzt“ gilt bis 2 Minuten
        var s = new AppSettings { IdleMinutes = 1 };
        s.Normalize();
        Assert.Equal(2, s.IdleMinutes);
    }

    [Fact]
    public void A_report_folder_that_hangs_is_given_up_after_the_timeout()
    {
        // schlafendes Netzlaufwerk: der Zugriff hängt, das Fenster darf nicht so lange einfrieren
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Assert.False(GimboDefragger.Core.Automation.ReportFiles.Responds(() => { Thread.Sleep(3000); return true; }, TimeSpan.FromMilliseconds(200)));
        Assert.True(sw.ElapsedMilliseconds < 2000);
        Assert.True(GimboDefragger.Core.Automation.ReportFiles.Responds(() => false, TimeSpan.FromSeconds(2))); // fehlt nur: antwortet trotzdem
        Assert.True(GimboDefragger.Core.Automation.ReportFiles.Responds(Path.GetTempPath(), GimboDefragger.Core.Automation.ReportFiles.ProbeTimeout));
    }
}
