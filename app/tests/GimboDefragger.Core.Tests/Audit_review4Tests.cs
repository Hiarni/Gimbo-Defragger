using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class Audit_review4Tests
{
    [Fact]
    public void Moved_flag_belongs_to_the_latest_run_only()
    {
        var vol = EngineTests.Aged(seed: 13);
        var (model, engine) = EngineTests.Prepare(vol);
        Assert.True(engine.Run(JobKind.Defragment, CancellationToken.None).FilesMoved > 0);
        // zweiter Lauf ohne neue Analyse: zeigt die Karte nur, was dieser Lauf verschoben hat
        var again = new DefragEngine(vol, model, new AppSettings()) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 }.Run(JobKind.Defragment, CancellationToken.None);
        Assert.Equal(again.FilesMoved, model.Files.Count(f => (f.Flags & FileFlags.Moved) != 0));
    }

    [Fact]
    public void Admin_tasks_only_start_an_exe_under_program_files()
    {
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        Assert.Null(WindowsTasks.UnsafeLocation(Path.Combine(pf, "Gimbo Defragger", "Gimbo Defragger.exe")));
        // portable Version im Benutzerordner und ein Ordner, der nur so ähnlich heißt
        Assert.NotNull(WindowsTasks.UnsafeLocation(@"C:\Users\x\Tools\Gimbo\Gimbo Defragger.exe"));
        Assert.NotNull(WindowsTasks.UnsafeLocation(pf + @" Evil\Gimbo Defragger.exe"));
        // eine EXE ohne ihre DLLs daneben (portable, nach „Programme“ kopiert) lädt sie aus %TEMP%: auch dort nicht
        string single = Path.Combine(pf, "dotnet", "dotnet.exe");
        if (File.Exists(single)) Assert.NotNull(WindowsTasks.UnsafeLocation(single));
    }

    [Fact]
    public void Portable_copy_leaves_the_installed_copys_task_alone()
    {
        // eine Datei, die es unter „Programme“ wirklich gibt (die installierte EXE muss noch da sein)
        string installed = typeof(object).Assembly.Location, portable = @"C:\Users\x\Downloads\Gimbo Defragger.exe";
        // ausgeschaltet wird nur bei genau diesem Grund, nicht bei einem Aussetzer der Aufgabenplanung
        Assert.True(WindowsTasks.RefusedAsUnsafe(WindowsTasks.UnsafeLocation(portable), portable));
        Assert.False(WindowsTasks.RefusedAsUnsafe("Der RPC-Server ist nicht verfügbar.", portable));
        Assert.False(WindowsTasks.RefusedAsUnsafe(null, portable));
        if (WindowsTasks.UnsafeLocation(installed) != null) return; // .NET liegt hier nicht unter „Programme“
        // portable: nur die installierte aus HKLM (der Befehl einer vorhandenen Aufgabe zählt nicht: den Ordner dürfen alle beschreiben)
        Assert.Equal(WindowsTasks.InstalledExe(), WindowsTasks.SafeExe(portable));
        Assert.Equal(installed, WindowsTasks.SafeExe(installed));
    }

    [Fact]
    public void Optimize_does_not_split_a_file_again_that_already_lies_in_few_pieces()
    {
        var (vol, big) = EngineTests.NoGapForWholeFile();
        var (model, engine) = EngineTests.Prepare(vol);
        var report = engine.Run(JobKind.Optimize, CancellationToken.None);
        Assert.Null(vol.Verify());
        Assert.True(Extents.CountFragments(vol.TruthOf(big.Id)) <= 3);
        // die Nacharbeit versucht sie nur noch am Stück, zerlegt sie nicht ein zweites Mal (sonst zweiter Hinweis)
        Assert.Single(report.Notes, n => n.Contains("wenige große Stücke") || n.Contains("few large pieces"));
    }

    [Fact]
    public void File_changed_during_the_move_is_planned_again_not_locked()
    {
        var info = new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 10_000, TotalBytes = 10_000 * 4096L, Media = MediaKind.Hdd };
        var vol = new SimVolume(info) { CheckpointEvery = 0 };
        vol.Reserve(0, 16);
        var log = vol.AddFile(new FileItem { Id = 9001, ParentId = VolumeModel.RootIndex, Name = "app.log", Size = 100 * 4096L, Modified = DateTime.Now },
            [new Extent(0, 2000, 50), new Extent(50, 4000, 50)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        // ein anderes Programm kürzt die Datei, nachdem die Engine ihre Lage geprüft hat: der Schritt scheitert dauerhaft (Failed)
        bool once = false;
        vol.BeforeMove = v => { if (!once) { once = true; v.Relocate(log.Id, [new Extent(0, 2000, 30), new Extent(30, 4000, 30)]); } };
        engine.Run(JobKind.Defragment, CancellationToken.None);
        Assert.True(once);
        Assert.Equal(0, (int)(model.Files.Single(f => f.Id == log.Id).Flags & FileFlags.Locked));
        Assert.Equal(1, Extents.CountFragments(vol.TruthOf(log.Id)));
    }

    [Fact]
    public void Update_takes_the_zip_and_its_github_checksum()
    {
        const string json = """
            {"tag_name":"v2.3.5","draft":false,"prerelease":false,"assets":[
              {"name":"Gimbo-Defragger-Setup-2.3.5.exe","browser_download_url":"https://github.com/x/y/releases/download/v2.3.5/s.exe","digest":"sha256:1111"},
              {"name":"Gimbo-Defragger-2.3.5.zip","browser_download_url":"https://github.com/x/y/releases/download/v2.3.5/p.zip","digest":"sha256:ABCDEF"}]}
            """;
        var r = AppUpdate.ParseGitHub(json)!;
        Assert.Equal("2.3.5", r.Version.ToString(3));
        Assert.EndsWith("/p.zip", r.ZipUrl!.AbsolutePath);
        Assert.Equal("abcdef", r.Sha256); // ohne Prüfsumme entfiele die Prüfung des Downloads still
        Assert.False(r.Signed); // keine Signatur in den Notizen
        Assert.Null(AppUpdate.ParseGitHub(json.Replace("\"draft\":false", "\"draft\":true")));
        string pre = json.Replace("\"prerelease\":false", "\"prerelease\":true");
        Assert.Null(AppUpdate.ParseGitHub(pre));
        Assert.NotNull(AppUpdate.ParseGitHub(pre, allowPrerelease: true));
    }

    [Fact]
    public void Hand_edited_settings_get_finite_window_and_upper_drive_keys()
    {
        var s = new AppSettings { WindowWidth = double.PositiveInfinity, WindowLeft = double.NegativeInfinity, WindowTop = 10 };
        s.DriveRules["d:"] = new DriveRule { Exclusions = ["klein"] };
        s.DriveRules["D:"] = new DriveRule { Exclusions = ["gross"] };
        s.CheckedDrives["e:"] = DateTime.Today;
        s.Normalize();
        Assert.Equal(AppSettings.DefaultWindowWidth, s.WindowWidth);
        Assert.True(double.IsNaN(s.WindowLeft) && double.IsNaN(s.WindowTop));
        // der richtig geschriebene gewinnt, die Regel greift für "D:"
        Assert.Equal(["gross"], s.DriveRules.Single().Value.Exclusions);
        Assert.True(s.CheckedDrives.ContainsKey("E:"));
        var same = s.Known;
        s.Normalize();
        Assert.Same(same, s.Known); // nichts zu ändern: nicht ersetzen (Save läuft auch während eines Laufs)
    }

    [Fact]
    public void A_file_joined_by_a_later_step_does_not_count_as_skipped()
    {
        // 40 Plätze zu 30 Clustern mit je 29 frei dahinter, am Ende 50 frei: die zweiteilige Datei (60) passt erst nach „Lücken schließen“
        var vol = new SimVolume(new VolumeInfo
        {
            Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 39 * 59 + 30 + 50, TotalBytes = (39 * 59 + 30 + 50) * 4096L, Media = MediaKind.Hdd,
        });
        ulong id = 100;
        FileItem Item(string name, long clusters) => new() { Id = id++, ParentId = (ulong)VolumeModel.RootIndex, Name = name, Size = clusters * 4096, Modified = DateTime.Now };
        vol.AddFile(Item("teile.dat", 60), [new Extent(0, 5 * 59, 30), new Extent(30, 20 * 59, 30)]);
        for (int i = 0; i < 40; i++)
            if (i != 5 && i != 20) vol.AddFile(Item($"f{i}.dat", 30), [new Extent(0, i * 59, 30)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        var report = engine.Run(JobKind.Optimize, CancellationToken.None);
        Assert.Null(vol.Verify());
        Assert.Equal(1, model.Files.First(f => f.Name == "teile.dat").Fragments);
        Assert.Equal(0, report.FilesSkipped);
        Assert.DoesNotContain(report.Notes, n => n.Contains("keine zusammenhängende") || n.Contains("no contiguous"));
    }

    [Fact]
    public void Write_protected_drive_stops_before_trying_every_file()
    {
        var vol = new SimVolume(new VolumeInfo
        {
            Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 1000, TotalBytes = 1000 * 4096L, Media = MediaKind.Hdd, ReadOnly = true,
        });
        vol.AddFile(new FileItem { Id = 100, ParentId = (ulong)VolumeModel.RootIndex, Name = "a.dat", Size = 20 * 4096, Modified = DateTime.Now },
            [new Extent(0, 100, 10), new Extent(10, 500, 10)]);
        vol.FinishSetup();
        var (_, engine) = EngineTests.Prepare(vol);
        Assert.Throws<IOException>(() => engine.Run(JobKind.Optimize, CancellationToken.None));
        Assert.Equal(0, vol.MoveCalls);
    }

    [Fact]
    public void Backup_works_after_an_aborted_one_left_its_temp_file()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-export-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "settings.json"), "{}");
            string zip = Path.Combine(dir, "sicherung.zip");
            File.WriteAllText(zip + ".tmp", "Rest"); // vom abgebrochenen Sichern
            SettingsArchive.Export(zip, dir);
            Assert.True(File.Exists(zip));
            Assert.False(File.Exists(zip + ".tmp"));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void Limit_uses_the_fixable_share_like_the_automation()
    {
        // 10 % fragmentiert, behebbar nur 0,5 %: unter einer Grenze von 3 % wie bei AutoPlan
        var k = new KnownDrive(0.10, DateTime.Now, 1, 0.005);
        Assert.True(k.ForLimit * 100 < 3);
        Assert.Equal(0.10, new KnownDrive(0.10, DateTime.Now, 1).ForLimit); // ältere Einträge: Gesamtwert
        var now = DateTime.Now;
        var pts = new List<FragPoint> { new(now.AddDays(-10), 0.10, false, 0.001), new(now, 0.10, false, 0.005) };
        var f = FragHistory.Forecast(pts, 3);
        Assert.NotNull(f);
        Assert.DoesNotContain("über der Schwelle", f!.Text);
        Assert.DoesNotContain("above the", f.Text);
    }

    [Fact]
    public void Mft_extension_found_only_through_another_extension_is_still_read()
    {
        // MFT-Teil 0 (VCN 0–3) aus Datensatz 0; Erweiterung 2 liegt dort und beschreibt VCN 4–7, Erweiterung 20 liegt erst in VCN 5
        static MftStream S(long vcn, long lcn, long len) => new() { Type = 0x80, StartVcn = vcn, Runs = [new Extent(vcn, lcn, len)] };
        var read = new List<long>();
        var runs = MftScanner.JoinExtensions([S(0, 100, 4)], [20, 2], 1024, 4096, (seg, _) =>
        {
            read.Add(seg);
            return seg == 2 ? [S(4, 200, 4)] : [S(8, 300, 2)];
        });
        Assert.Equal([2L, 20L], read);
        Assert.Equal(3, runs.Count);
        Assert.Equal(10, runs.Sum(r => r.Length));
        // nie erreichbar: Fehler statt einer stillen, unvollständigen Lage
        Assert.Throws<InvalidDataException>(() => MftScanner.JoinExtensions([S(0, 100, 4)], [99], 1024, 4096, (_, _) => null));
    }

    [Fact]
    public void Only_real_links_block_moving_old_reports_and_copies_drop_read_only()
    {
        string root = Path.Combine(Path.GetTempPath(), $"gimbo-rep-{Guid.NewGuid():N}");
        string plain = Path.Combine(root, "plain"), link = Path.Combine(root, "link");
        Directory.CreateDirectory(plain);
        try
        {
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{plain}\"") { CreateNoWindow = true, UseShellExecute = false }))
                p!.WaitForExit();
            Assert.False(ReportFiles.IsLink(plain));
            Assert.True(ReportFiles.IsLink(link));
            Assert.False(ReportFiles.IsLink(Path.Combine(root, "fehlt")));

            string src = Path.Combine(plain, "a.json"), dest = Path.Combine(plain, "b.json");
            File.WriteAllText(src, "{}");
            File.SetAttributes(src, FileAttributes.ReadOnly);
            AppSettings.CopyFresh(src, dest);
            AppSettings.CopyFresh(src, dest); // ein zweites Mal: nichts Schreibgeschütztes im Weg
            Assert.False(File.GetAttributes(dest).HasFlag(FileAttributes.ReadOnly));
            Assert.False(File.Exists(dest + ".neu"));
            File.SetAttributes(src, FileAttributes.Normal);
        }
        finally
        {
            try { Directory.Delete(link); } catch { }
            try { Directory.Delete(root, true); } catch { }
        }
    }

    [Fact]
    public void A_hard_link_is_replaced_not_written_through()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-hard-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            string foreign = Path.Combine(dir, "fremd.txt"), bak = Path.Combine(dir, "settings.json.bak"), tmp = Path.Combine(dir, "settings.json.tmp");
            string src = Path.Combine(dir, "settings.json");
            File.WriteAllText(foreign, "fremd");
            File.WriteAllText(src, "{}");
            // harte Links (kein Analysepunkt) gehen ohne Adminrechte
            foreach (var link in new[] { bak, tmp })
                using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /H \"{link}\" \"{foreign}\"") { CreateNoWindow = true, UseShellExecute = false }))
                    p!.WaitForExit();
            Assert.True(File.Exists(bak) && File.Exists(tmp));

            AppSettings.CopyFresh(src, bak);
            using (var fs = AppSettings.CreateFresh(tmp)) fs.WriteByte((byte)'x');
            Assert.Equal("fremd", File.ReadAllText(foreign));
            Assert.Equal("{}", File.ReadAllText(bak));
            Assert.Equal("x", File.ReadAllText(tmp));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void Nothing_is_written_or_deleted_through_a_junction()
    {
        // unter %LOCALAPPDATA% selbst, nicht unter Temp: auf GitHub heißt Temp in Kurzform (RUNNER~1) und läge scheinbar daneben
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), $"gimbo-link-{Guid.NewGuid():N}");
        string target = Path.Combine(root, "ziel"), link = Path.Combine(root, "link");
        Directory.CreateDirectory(target);
        try
        {
            // Junctions gehen ohne Adminrechte (anders als Symlinks)
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"") { CreateNoWindow = true, UseShellExecute = false }))
                p!.WaitForExit();
            Assert.True(Directory.Exists(link));
            File.WriteAllText(Path.Combine(target, "history.json"), "[]");

            Assert.Equal(link, AppSettings.LinkOnPath(Path.Combine(link, "sub", "history.json")));
            Assert.Null(AppSettings.LinkOnPath(Path.Combine(target, "history.json")));
            Assert.Throws<IOException>(() => AppSettings.RealDir(Path.Combine(link, "reports")));
            Assert.False(Directory.Exists(Path.Combine(target, "reports"))); // auch nichts im Ziel angelegt
            Assert.Throws<IOException>(() => ReportFiles.Write(Path.Combine(link, "reports"), "x", "<p>"));

            SafeFile.Delete(Path.Combine(link, "history.json"));
            Assert.True(File.Exists(Path.Combine(target, "history.json"))); // Löschen durch die Verknüpfung: nichts passiert
            Assert.ThrowsAny<IOException>(() => SafeFile.Write(Path.Combine(link, "history.json"), "[1]"));
            Assert.Equal("[]", File.ReadAllText(Path.Combine(target, "history.json")));
            // außerhalb von %APPDATA%/%LOCALAPPDATA% (selbst gewählter Berichtsordner) wird nicht geprüft
            Assert.Null(AppSettings.LinkOnPath(@"Q:\Daten\Berichte\x.html"));
        }
        finally
        {
            try { Directory.Delete(link); } catch { }
            try { Directory.Delete(root, true); } catch { }
        }
    }

    [Fact]
    public void Forecast_does_not_mix_old_total_points_with_new_fixable_ones()
    {
        var t = new DateTime(2026, 12, 1);
        // drei alte Punkte (nur Gesamtwert), dann einer mit behebbarem Anteil: die Gerade darf nicht kippen
        var pts = new List<FragPoint> { new(t, 0.080), new(t.AddDays(2), 0.082), new(t.AddDays(4), 0.084), new(t.AddDays(6), 0.086, Actionable: 0.01) };
        var f = FragHistory.Forecast(pts, 20)!;
        Assert.True(f.PerWeek > 0);
        // gezählt ab dem behebbaren Anteil (1 %), nicht ab dem Gesamtwert (8,6 %): rund 190 statt 114 Tage
        Assert.True(f.DaysUntilThreshold > 150, $"{f.DaysUntilThreshold}");
    }

    [Fact]
    public void Idle_maintenance_does_not_run_twice_when_clocks_go_back()
    {
        var s = new AppSettings { LastAutoRun = new DateTime(2026, 10, 25, 2, 30, 0) };
        Assert.False(ScheduleCheck.IdleDue(s, new DateTime(2026, 10, 25, 2, 10, 0)));
        Assert.True(ScheduleCheck.IdleDue(s, new DateTime(2026, 10, 24, 20, 0, 0))); // deutlich zurückgestellt: wie bisher fällig
    }

    [Fact]
    public void Unsafe_reason_is_kept_when_deleting_the_task_also_fails()
    {
        string portable = @"C:\Users\x\Tools\Gimbo\Gimbo Defragger.exe";
        string why = WindowsTasks.UnsafeLocation(portable)!;
        Assert.True(WindowsTasks.RefusedAsUnsafe(why + "\nZugriff verweigert", portable));
        Assert.False(WindowsTasks.RefusedAsUnsafe("Zugriff verweigert\n" + why, portable));
    }

    [Fact]
    public void Old_gimbo_reports_are_deleted_foreign_files_stay()
    {
        string dir = Path.Combine(Path.GetTempPath(), "gimbo-reports-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string Head(ReportKind k) => "<html><head>" + ReportFiles.MetaTags(k, "C:") + "</head></html>";
            string oldOwn = Path.Combine(dir, "alt.html"), newOwn = Path.Combine(dir, "neu.html"), foreign = Path.Combine(dir, "fremd.html"),
                oldOverview = Path.Combine(dir, "uebersicht.html"), oldByHand = Path.Combine(dir, "vonhand.html");
            File.WriteAllText(oldOwn, ReportFiles.MarkAuto(Head(ReportKind.Drive)));
            File.WriteAllText(newOwn, ReportFiles.MarkAuto(Head(ReportKind.Drive)));
            File.WriteAllText(oldByHand, Head(ReportKind.Drive));
            File.WriteAllText(oldOverview, Head(ReportKind.Overall));
            File.WriteAllText(foreign, "<html></html>");
            var now = DateTime.Now;
            foreach (var f in new[] { oldOwn, foreign, oldOverview, oldByHand }) File.SetLastWriteTime(f, now.AddDays(-40));
            Assert.Empty(ReportFiles.OldDriveReports(dir, 0, now)); // 0 = nie
            Assert.Equal(ReportKind.Drive, ReportFiles.Read(oldOwn)!.Kind); // die Kennzeichnung stört das Lesen nicht
            // nur der alte, automatisch gespeicherte: von Hand gespeicherte, Übersicht, neuer Bericht und fremde Datei bleiben
            Assert.Equal([oldOwn], ReportFiles.OldDriveReports(dir, 30, now));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Update_counts_only_with_a_signature_over_this_package()
    {
        using var key = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        string pub = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        using var other = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        string sha = new string('a', 64);
        string Sign(System.Security.Cryptography.ECDsa k, string name, string h) =>
            Convert.ToBase64String(k.SignData(System.Text.Encoding.UTF8.GetBytes($"{name}\n{h}"), System.Security.Cryptography.HashAlgorithmName.SHA256));
        string Json(string tag, string name, string notes) => System.Text.Json.JsonSerializer.Serialize(new
        {
            tag_name = tag, draft = false, prerelease = false, body = notes,
            assets = new[] { new { name, browser_download_url = $"https://github.com/x/y/releases/download/{tag}/{name}", digest = "sha256:" + sha } },
        });
        const string zip = "Gimbo-Defragger-v3.0.1.zip";
        string Block(string line) => $"Text\n\n<!-- gimbo-signature\n{line}\n-->\n";

        Assert.True(AppUpdate.ParseGitHub(Json("v3.0.1", zip, Block($"{zip} {Sign(key, zip, sha)}")), publicKey: pub)!.Signed);
        Assert.False(AppUpdate.ParseGitHub(Json("v3.0.1", zip, "Text ohne Block"), publicKey: pub)!.Signed);
        Assert.False(AppUpdate.ParseGitHub(Json("v3.0.1", zip, Block($"{zip} {Sign(key, zip, new string('b', 64))}")), publicKey: pub)!.Signed);
        Assert.False(AppUpdate.ParseGitHub(Json("v3.0.1", zip, Block($"{zip} {Sign(other, zip, sha)}")), publicKey: pub)!.Signed);
        // altes, echt signiertes Paket unter neuem Tag
        const string old = "Gimbo-Defragger-v3.0.0.zip";
        Assert.False(AppUpdate.ParseGitHub(Json("v3.0.1", old, Block($"{old} {Sign(key, old, sha)}")), publicKey: pub)!.Signed);
        // echt signierte Vorabversion derselben Nummer unter dem fertigen Tag
        const string beta = "Gimbo-Defragger-v3.0.1-beta.zip";
        Assert.False(AppUpdate.ParseGitHub(Json("v3.0.1", beta, Block($"{beta} {Sign(key, beta, sha)}")), publicKey: pub)!.Signed);
        // der echte Schlüssel ist eingebaut und lesbar
        Assert.False(AppUpdate.ParseGitHub(Json("v3.0.1", zip, Block($"{zip} {Sign(key, zip, sha)}")))!.Signed);
    }

    [Fact]
    public async Task Unsigned_update_is_refused_before_download()
    {
        var r = new AppRelease(new Version(3, 0, 1), ZipUrl: new Uri("https://github.com/x/y/p.zip"), Sha256: new string('a', 64));
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(null, r, Path.Combine(Path.GetTempPath(), "nie.exe")));
        Assert.True(ex.Message.Contains("Signatur") || ex.Message.Contains("signature"), ex.Message);
    }

    [Fact]
    public void Without_the_link_protection_no_admin_tasks_are_created()
    {
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string installed = Path.Combine(pf, "Gimbo Defragger", "Gimbo Defragger.exe");
        try
        {
            // Windows 10: RedirectionGuard fehlt, untergeschobene Verknüpfungen im Profil wären nicht abgewehrt
            GimboDefragger.Core.Util.ProcessGuard.GuardMissing = true;
            string? why = WindowsTasks.UnsafeLocation(installed);
            Assert.NotNull(why);
            Assert.True(WindowsTasks.RefusedAsUnsafe(why, installed));
        }
        finally
        {
            GimboDefragger.Core.Util.ProcessGuard.GuardMissing = false;
        }
        Assert.Null(WindowsTasks.UnsafeLocation(installed));
    }
}
