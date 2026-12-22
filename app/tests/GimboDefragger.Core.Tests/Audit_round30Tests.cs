using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class Audit_round30Tests
{
    [Theory]
    [InlineData(JobKind.Optimize)]
    [InlineData(JobKind.Consolidate)]
    [InlineData(JobKind.Defragment)]
    public void Clusters_of_a_file_are_never_a_target_even_if_the_bitmap_says_free(JobKind job)
    {
        // nach einem Absturz führt $Bitmap die Cluster einer Datei als frei (chkdsk: „Volume Bitmap is incorrect“)
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 2500, Seed = 2, Fill = 0.6, Locked = 0 });
        var victim = sim.AllFiles.Where(x => (x.Template.Flags & (FileFlags.Metafile | FileFlags.Mft | FileFlags.Directory)) == 0 && x.Extents.Length == 1)
            .OrderBy(x => x.Extents[0].Lcn).Skip(50).First();
        var e = victim.Extents[0];
        sim.Bitmap.Set(e.Lcn, e.Length, false);
        var s = new AppSettings();
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(300);
        m.Files.First(f => f.Id == victim.Template.Id).Flags |= FileFlags.Excluded;
        new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(job, CancellationToken.None);
        // die (absichtlich falsche) Belegung bleibt falsch; es darf nur keine andere Datei darauf liegen
        Assert.Empty(sim.AllFiles.Where(x => x != victim && x.Extents.Any(o => !o.IsVirtual && o.Lcn < e.Lcn + e.Length && e.Lcn < o.Lcn + o.Length)).Select(x => x.Template.Name));
    }

    [Fact]
    public void A_volume_marked_for_checking_is_not_written()
    {
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 100_000, Files = 500, Seed = 1, Fill = 0.5 });
        var s = new AppSettings();
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        sim.IsDirty = true;
        var ex = Assert.Throws<IOException>(() => new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(JobKind.Optimize, CancellationToken.None));
        Assert.Equal(0, sim.ClustersMoved);
        // „Laufwerk prüfen“ liest nur und löscht das Kennzeichen nicht: auf die Reparatur verweisen
        Assert.Contains("chkdsk D: /spotfix", ex.Message);
    }

    [Fact]
    public void A_volume_marked_for_checking_during_the_run_stops_it()
    {
        // NTFS bemerkt den Fehler erst mitten im Lauf: danach darf höchstens der laufende Schritt zu Ende gehen
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 100_000, Files = 500, Seed = 1, Fill = 0.5 });
        var s = new AppSettings();
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(300);
        int moves = 0, after = 0;
        sim.BeforeMove = v => { if (v.IsDirty) after++; else if (++moves == 10) v.IsDirty = true; };
        var ex = Assert.Throws<IOException>(() => new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero, DirtyEvery = TimeSpan.Zero }.Run(JobKind.Optimize, CancellationToken.None));
        Assert.True(after <= 1, $"{after} Verschiebungen nach dem Kennzeichen");
        Assert.Contains("chkdsk", ex.Message);
    }

    private const long Total = 4_000_000;

    /// <summary>3000 gewöhnliche Dateien vorn, dazu eine große alte Datei (vm.vhdx) mit den angegebenen Stücken; cur: Ende der gewöhnlichen.</summary>
    private static (SimVolume Sim, VolumeModel Model, FileItem Vm) ColdVm(Func<long, Extent[]> vmExtents)
    {
        var info = new VolumeInfo { Root = @"D:\", Label = "x", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = Total, TotalBytes = Total * 4096, Media = MediaKind.Hdd, MftZoneStart = 100, MftZoneEnd = 200 };
        var sim = new SimVolume(info) { CheckpointEvery = 0 };
        sim.Reserve(0, 16);
        ulong id = 100;
        long cur = 1000;
        for (int i = 0; i < 3000; i++)
        {
            sim.AddFile(new FileItem { Id = id++, Name = "f" + i, Path = @"D:\d\f" + i, Size = 500 * 4096, Modified = DateTime.Now.AddDays(-1) }, [new Extent(0, cur, 500)]);
            cur += 500;
        }
        var ext = vmExtents(cur);
        sim.AddFile(new FileItem { Id = 5, Name = "vm.vhdx", Path = @"D:\vm.vhdx", Size = ext.Sum(e => e.Length) * 4096, Modified = DateTime.Now.AddDays(-100) }, ext);
        sim.FinishSetup();
        var m = Analyzer.Analyze(sim, new AppSettings { LargeFileMb = 64 }, null, CancellationToken.None);
        m.BuildMap(300);
        return (sim, m, m.Files.First(x => x.Id == 5));
    }

    private static void Optimize(SimVolume sim, VolumeModel m) =>
        new DefragEngine(sim, m, new AppSettings { LargeFileMb = 64 }) { BusyWait = TimeSpan.Zero }.Run(JobKind.Optimize, CancellationToken.None);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_large_old_file_at_the_end_is_not_rewritten_for_a_small_tail(bool tailFirst)
    {
        // VM-Datei: großes Stück hinten, kleiner Rest (0,8 MB) vorn, vor oder nach dem großen; „Große Dateien nach hinten“ schrieb sie ganz neu
        var (sim, m, vm) = ColdVm(cur => tailFirst
            ? [new Extent(0, cur + 5000, 200), new Extent(200, Total - 20_000, 18_000)]
            : [new Extent(0, Total - 20_000, 18_000), new Extent(18_000, cur + 5000, 200)]);
        Assert.True(m.LeftAsIs(vm));
        Optimize(sim, m);
        // das große Stück bleibt, wo es ist (höchstens der Rest kommt dazu)
        Assert.Contains(vm.Extents, e => e.Lcn <= Total - 20_000 && e.Lcn + e.Length >= Total - 2000);
    }

    [Fact]
    public void A_large_piece_in_front_still_goes_to_the_end()
    {
        // zwei große Stücke, das erste schon hinten: das vordere muss trotzdem nach hinten
        var (sim, m, vm) = ColdVm(cur => [new Extent(0, Total - 20_000, 18_000), new Extent(18_000, cur + 5000, 17_000)]);
        Assert.True(m.LeftAsIs(vm));
        Optimize(sim, m);
        Assert.All(vm.Extents, e => Assert.True(e.Lcn > Total / 2, $"Stück bei {e.Lcn}"));
    }

    /// <summary>Schreibfehler an einer Stelle des freien Platzes (z. B. defekte Sektoren): Verschieben dorthin scheitert dauerhaft.</summary>
    private sealed class BadSpotVolume(SimVolume inner, LcnRange bad) : IVolume
    {
        public int BadHits;
        public VolumeInfo Info => inner.Info;
        public bool IsFreeNow(long lcn, long count) => inner.IsFreeNow(lcn, count);
        public List<LcnRange>? UsedIn(long lcn, long count) => inner.UsedIn(lcn, count);
        public VolumeModel Scan(IProgress<ScanProgress>? progress, CancellationToken ct) => inner.Scan(progress, ct);
        public Extent[]? QueryExtents(FileItem file) => inner.QueryExtents(file);
        public MoveResult Move(FileItem file, long vcn, long lcn, long count)
        {
            if (bad.Overlaps(lcn, count) && inner.IsFreeNow(lcn, count)) { BadHits++; return MoveResult.Failed; }
            return inner.Move(file, vcn, lcn, count);
        }
        public void Dispose() { }
    }

    [Theory]
    [InlineData(JobKind.Defragment)]
    [InlineData(JobKind.Consolidate)]
    [InlineData(JobKind.Optimize)]
    public void A_bad_spot_in_free_space_does_not_lock_healthy_files(JobKind job)
    {
        var sim = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 2500, Seed = 2, Fill = 0.6, Locked = 0 });
        var s = new AppSettings();
        var m0 = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        var g = job == JobKind.Consolidate ? m0.Free.ToList().First(r => r.Length > 20) : m0.Free.ToList().First(r => r.Length > 2000);
        var vol = new BadSpotVolume(sim, new LcnRange(g.Lcn, 8));
        var m = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        m.BuildMap(300);
        new DefragEngine(vol, m, s) { BusyWait = TimeSpan.Zero }.Run(job, CancellationToken.None);
        Assert.True(vol.BadHits > 0);
        Assert.True(m.Files.Count(f => (f.Flags & FileFlags.Locked) != 0) <= 1, $"{m.Files.Count(f => (f.Flags & FileFlags.Locked) != 0)} Dateien als gesperrt");
    }

    [Fact]
    public void An_aborted_shutdown_is_recognised_by_the_uptime()
    {
        var at = new DateTime(2026, 12, 22, 23, 0, 0);
        // seit Tagen an, Herunterfahren um 23:00 aufgehalten, Gimbo am nächsten Morgen wieder gestartet
        Assert.True(GimboDefragger.App.Services.AfterRunLogic.ShutdownAborted(at, at.AddHours(9), TimeSpan.FromDays(3)));
        // heruntergefahren und am Morgen neu gestartet
        Assert.False(GimboDefragger.App.Services.AfterRunLogic.ShutdownAborted(at, at.AddHours(9), TimeSpan.FromMinutes(5)));
    }

    [Fact]
    public void The_uninstaller_entry_goes_through_the_starter()
    {
        const string unins = @"C:\Program Files\Gimbo Defragger\unins000.exe", start = @"C:\Program Files\Gimbo Defragger\Gimbo Defragger Start.exe";
        // so trägt Inno Setup ihn ein
        Assert.Equal($"\"{start}\" --uninstaller", GimboDefragger.Core.Automation.StarterLinks.UninstallCommand($"\"{unins}\"", unins, start, ""));
        Assert.Equal($"\"{start}\" --uninstaller /SILENT", GimboDefragger.Core.Automation.StarterLinks.UninstallCommand($"\"{unins}\" /SILENT", unins, start, " /SILENT"));
        // schon umgestellt, fremd oder leer: nichts ändern
        Assert.Null(GimboDefragger.Core.Automation.StarterLinks.UninstallCommand($"\"{start}\" --uninstaller", unins, start, ""));
        Assert.Null(GimboDefragger.Core.Automation.StarterLinks.UninstallCommand(@"""D:\Anders\unins000.exe""", unins, start, ""));
        Assert.Null(GimboDefragger.Core.Automation.StarterLinks.UninstallCommand(null, unins, start, ""));
    }

    [Fact]
    public void Uninstalling_removes_the_explorer_menu_of_another_account()
    {
        string fake = @"Software\GimboDefraggerTest-" + Guid.NewGuid().ToString("N");
        try
        {
            using var user = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(fake);
            using (user.CreateSubKey(@"Software\Classes\*\shell\GimboDefragger\command")) { }
            using (user.CreateSubKey(@"Software\Classes\Drive\shell\GimboDefragger")) { }
            using (user.CreateSubKey(@"Software\Classes\Drive\shell\Anderes")) { }
            GimboDefragger.Core.Automation.ExplorerMenu.Remove(user);
            Assert.Null(user.OpenSubKey(@"Software\Classes\*\shell\GimboDefragger"));
            Assert.Null(user.OpenSubKey(@"Software\Classes\Drive\shell\GimboDefragger"));
            Assert.NotNull(user.OpenSubKey(@"Software\Classes\Drive\shell\Anderes"));
        }
        finally { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(fake, false); }
    }

    [Fact]
    public void Syslinux_stays_put_in_any_folder()
    {
        Assert.True((WindowsVolume.TreeFlags("ldlinux.sys", FileAttributes.Hidden | FileAttributes.System, true, false, false) & FileFlags.Unmovable) != 0);
        Assert.True((WindowsVolume.TreeFlags("LDLINUX.C32", FileAttributes.Archive, true, false, false) & FileFlags.Unmovable) != 0);
        Assert.True(MftAssembler.IsBootLoader("ldlinux.sys", atRoot: false));
        // altes DOS nur im Stamm, sonst wäre jede io.sys in einem Ordner unverschiebbar
        Assert.False(MftAssembler.IsBootLoader("io.sys", atRoot: false));
        Assert.True(MftAssembler.IsBootLoader("io.sys", atRoot: true));
    }
}
