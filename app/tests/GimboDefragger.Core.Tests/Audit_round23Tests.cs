using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Audit 2026-12-21: Funde dieser Runde.</summary>
public class Audit_round23Tests
{
    private static VolumeInfo Info(long total = 10_000) => new()
    {
        Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096L, Media = MediaKind.Hdd,
    };

    private static ulong _id = 5000;

    private static FileItem Item(string name, long clusters) =>
        new() { Id = Interlocked.Increment(ref _id), ParentId = VolumeModel.RootIndex, Name = name, Size = clusters * 4096, Modified = DateTime.Now };

    [Fact]
    public void Space_freed_by_another_program_does_not_lock_file_after_file()
    {
        // vorne lag ein Browser-Cache, den ein anderes Programm kurz vor dem Lauf gelöscht hat: NTFS lehnt die Stelle bis zum Prüfpunkt ab
        var vol = new SimVolume(Info()) { CheckpointEvery = 8, WindowsErrors = true };
        vol.Reserve(0, 16);
        var cache = vol.AddFile(Item("cache.bin", 200), [new Extent(0, 16, 200)]);
        var files = Enumerable.Range(0, 5)
            .Select(i => vol.AddFile(Item($"datei{i}.bin", 20), [new Extent(0, 3000 + i * 100, 10), new Extent(10, 6000 + i * 100, 10)]))
            .ToList();
        // sonst ist alles belegt: die einzige Lücke ist die des Caches
        long at = 216;
        foreach (var lcn in files.SelectMany(f => vol.TruthOf(f.Id)).Select(e => e.Lcn).Order())
        {
            vol.Reserve(at, lcn - at);
            at = lcn + 10;
        }
        vol.Reserve(at, 10_000 - at);
        vol.FinishSetup();
        vol.DeleteLikeOtherProgram(cache.Id);
        var (model, engine) = EngineTests.Prepare(vol);

        var report = engine.Run(JobKind.Defragment, CancellationToken.None);

        Assert.Null(vol.Verify());
        // die erste Ablehnung ist von einer gesperrten Datei nicht zu unterscheiden, danach darf das Ziel nicht weitere Dateien sperren
        Assert.True(report.FilesSkipped <= 1, $"übersprungen: {report.FilesSkipped}");
        Assert.True(files.Count(f => model.Files.Single(m => m.Id == f.Id).Fragments == 1) >= 4);
    }

    [Fact]
    public void Unmovable_files_do_not_each_wait_at_a_target_only_suspected_fresh()
    {
        // Dateien, die NTFS nie verschiebt (z. B. verschlüsselt ohne Zugriff), alle für dieselbe freie Lücke vorne geplant
        var vol = new SimVolume(Info()) { WindowsErrors = true };
        var files = Enumerable.Range(0, 6)
            .Select(i => vol.AddFile(Item($"efs{i}.bin", 20), [new Extent(0, 3000 + i * 100, 10), new Extent(10, 6000 + i * 100, 10)], locked: true))
            .ToList();
        // sonst ist alles belegt: die einzige passende Lücke liegt vorne
        long at = 20;
        foreach (var lcn in files.SelectMany(f => vol.TruthOf(f.Id)).Select(e => e.Lcn).Order())
        {
            vol.Reserve(at, lcn - at);
            at = lcn + 10;
        }
        vol.Reserve(at, 10_000 - at);
        vol.FinishSetup();
        var (_, engine) = EngineTests.Prepare(vol);

        var report = engine.Run(JobKind.Defragment, CancellationToken.None);

        Assert.Equal(6, report.FilesSkipped);
        // je Datei ein Versuch, an der vermuteten Stelle höchstens einmal das volle Warten (BusyRetries)
        long calls = files.Sum(f => vol.MoveCallsOf(f));
        Assert.True(calls <= files.Count + engine.BusyRetries + 2, $"Versuche: {calls}");
    }

    [Theory]
    // chosen, saved, stopped, filesOnly, quietKind (Leerlauf/Fortsetzen/Prüfen/TRIM), completed → erwartet
    [InlineData(null, AfterRunAction.Shutdown, false, false, false, 2, AfterRunAction.Shutdown)]
    [InlineData(null, AfterRunAction.Shutdown, false, false, true, 2, AfterRunAction.Nothing)]   // Leerlauf oder TRIM ohne eigene Wahl
    [InlineData(AfterRunAction.Sleep, AfterRunAction.Nothing, false, false, true, 1, AfterRunAction.Sleep)] // ausdrücklich gewählt
    [InlineData(AfterRunAction.Sleep, AfterRunAction.Shutdown, true, false, false, 3, AfterRunAction.Nothing)] // gestoppt
    [InlineData(AfterRunAction.Sleep, AfterRunAction.Shutdown, false, true, false, 3, AfterRunAction.Nothing)] // nur einzelne Dateien
    [InlineData(null, AfterRunAction.Hibernate, false, false, false, 0, AfterRunAction.Nothing)]   // nichts erledigt
    [InlineData(null, AfterRunAction.CloseApp, false, false, true, 1, AfterRunAction.Nothing)]
    public void After_run_action_follows_one_rule(AfterRunAction? chosen, AfterRunAction saved, bool stopped, bool filesOnly, bool quiet,
        int completed, AfterRunAction expected)
    {
        bool blocked = GimboDefragger.App.Services.AfterRunLogic.Blocked(chosen, stopped, filesOnly, quiet);
        Assert.Equal(expected, GimboDefragger.App.Services.AfterRunLogic.Decide(chosen, saved, blocked, completed));
    }

    [Fact]
    public void Elevated_single_file_restarts_once_with_an_admin_only_extract_folder()
    {
        const string target = @"C:\ProgramData\GimboDefragger\Runtime";
        // ohne Vorgabe (%TEMP%\.net) oder mit fremdem Ort aus der Benutzerumgebung: einmal neu starten
        Assert.True(GimboDefragger.Core.Util.BundleGuard.NeedsRelaunch(true, true, null, target, false));
        Assert.True(GimboDefragger.Core.Util.BundleGuard.NeedsRelaunch(true, true, @"C:\Users\x\AppData\Local\Temp\evil", target, false));
        Assert.True(GimboDefragger.Core.Util.BundleGuard.NeedsRelaunch(true, true, "\0kaputt", target, false));
        // schon der eigene Ort (auch anders geschrieben), schon neu gestartet, ohne Adminrechte oder kein Einzel-EXE: nicht
        Assert.False(GimboDefragger.Core.Util.BundleGuard.NeedsRelaunch(true, true, @"c:\programdata\gimbodefragger\runtime\", target, false));
        Assert.False(GimboDefragger.Core.Util.BundleGuard.NeedsRelaunch(true, true, null, target, true));
        Assert.False(GimboDefragger.Core.Util.BundleGuard.NeedsRelaunch(true, false, null, target, false));
        Assert.False(GimboDefragger.Core.Util.BundleGuard.NeedsRelaunch(false, true, null, target, false));
    }

    [Fact]
    public void Explorer_drive_argument_with_trailing_quote_is_understood()
    {
        // Explorer startet „--optimize "D:\"“: Windows macht aus \" ein Anführungszeichen, an Gimbo kommt D:"
        var cmd = GimboDefragger.Core.Util.CommandLine.Parse(["--optimize", "D:\""]);
        Assert.Null(cmd.Error);
        Assert.Equal(["D:"], cmd.Drives);
    }

    [Fact]
    public void Volume_bitmap_must_be_covered_from_the_start_without_holes()
    {
        // 1000 Cluster brauchen 125 Bytes Belegung; Clustergröße 64 Bytes → 2 Cluster
        Assert.True(MftScanner.CoversFromStart([new Extent(0, 50, 1), new Extent(1, 90, 1)], 125, 64));
        Assert.False(MftScanner.CoversFromStart([new Extent(0, 50, 1)], 125, 64));                       // zu kurz
        Assert.False(MftScanner.CoversFromStart([new Extent(1, 90, 1), new Extent(2, 95, 1)], 125, 64)); // Anfang fehlt
        Assert.False(MftScanner.CoversFromStart([new Extent(0, 50, 1), new Extent(1, -1, 1)], 125, 64));  // Loch (sparse)
        Assert.True(MftScanner.CoversFromStart([new Extent(1, 90, 1), new Extent(0, 50, 1)], 125, 64));  // Reihenfolge egal
    }

    [Fact]
    public void Broken_extension_record_fails_the_bitmap_but_is_skipped_for_the_mft_layout()
    {
        var good = MftParserTests.BuildRecord(1, false, "x", 5, [new(0, 10, 3)], 3 * 4096);
        var streams = MftScanner.DataStreamsOf(good, 40, strict: true);
        Assert.Equal([new Extent(0, 10, 3)], Assert.Single(streams!).Runs);

        var bad = MftParserTests.BuildRecord(1, false, "x", 5, [new(0, 10, 3)], 3 * 4096);
        bad[510] ^= 0xFF;
        Assert.Throws<InvalidDataException>(() => MftScanner.DataStreamsOf((byte[])bad.Clone(), 40, strict: true));
        Assert.Null(MftScanner.DataStreamsOf(bad, 40, strict: false));
    }

    [Fact]
    public void Check_before_first_optimize_belongs_to_the_disk_not_the_letter()
    {
        var s = new GimboDefragger.Core.Settings.AppSettings();
        s.MarkChecked("E", 1_000);
        Assert.True(s.WasChecked("E", 1_000));
        Assert.False(s.WasChecked("E", 2_000)); // andere Platte mit demselben Buchstaben

        // Eintrag einer älteren Version: nur am Buchstaben, gilt bei passender gemerkter Größe
        var old = new GimboDefragger.Core.Settings.AppSettings();
        old.CheckedDrives["F"] = DateTime.Now;
        old.Known["F"] = new GimboDefragger.Core.Settings.KnownDrive(0.1, DateTime.Now, 3_000);
        Assert.True(old.WasChecked("F", 3_000));
        Assert.False(old.WasChecked("F", 4_000));
        old.MarkChecked("F", 4_000);
        Assert.False(old.CheckedDrives.ContainsKey("F"));
    }

    [Fact]
    public void Remap_of_joined_steps_equals_remap_step_by_step()
    {
        // die Engine rechnet nahtlos weiterlaufende Schritte erst am Stück um
        var rnd = new Random(7);
        var extents = new List<Extent>();
        long vcn = 0;
        for (int i = 0; i < 300; i++)
        {
            long len = rnd.Next(1, 9);
            extents.Add(new Extent(vcn, 50_000 + i * 20, len));
            vcn += len;
        }
        Extent[] stepwise = [.. extents];
        for (long v = 0; v < vcn; v += 3)
            stepwise = Extents.Remap(stepwise, v, Math.Min(3, vcn - v), 1000 + v)!;
        var joined = Extents.Remap([.. extents], 0, vcn, 1000)!;
        Assert.True(Extents.SameLayout(stepwise, joined));
        Assert.Equal(1, Extents.CountFragments(joined));
    }
}
