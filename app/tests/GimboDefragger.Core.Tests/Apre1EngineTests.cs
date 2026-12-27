using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Engine und SMART: Funde der Prüfung vom 2026-12-27.</summary>
public class Apre1EngineTests
{
    private static VolumeInfo Info(long total) => new()
    {
        Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096, Media = MediaKind.Hdd, MftZoneStart = -1, MftZoneEnd = -1,
    };

    private static SimVolume Sim(params Extent[] extents)
    {
        var sim = new SimVolume(Info(20_000)) { CheckpointEvery = 0 };
        sim.Reserve(0, 16);
        sim.AddFile(new FileItem { Id = 10, Name = "a", Path = @"T:\a", Size = extents.Sum(e => e.Length) * 4096, Modified = DateTime.Now }, extents);
        sim.FinishSetup();
        return sim;
    }

    [Fact]
    public void File_deleted_before_its_turn_is_not_reported_as_lacking_space()
    {
        var sim = Sim(new Extent(0, 2000, 50), new Extent(50, 4000, 50));
        var (_, engine) = EngineTests.Prepare(sim);
        sim.RemoveFile(10);
        Assert.Empty(engine.Run(JobKind.Defragment, CancellationToken.None).Notes);
    }

    [Fact]
    public void File_already_joined_by_its_program_stays_where_it_is()
    {
        var sim = Sim(new Extent(0, 2000, 50), new Extent(50, 4000, 50));
        var (model, engine) = EngineTests.Prepare(sim);
        sim.Relocate(10, [new Extent(0, 5000, 100)]);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        Assert.Equal(5000, sim.TruthOf(10)[0].Lcn);
        Assert.Equal(1, model.Files.Single(f => f.Id == 10).Fragments);
    }

    [Fact]
    public async Task File_system_error_noticed_during_a_pause_stops_before_the_next_move()
    {
        var sim = Sim(new Extent(0, 2000, 3000), new Extent(3000, 9000, 3000));
        var (_, engine) = EngineTests.Prepare(sim);
        engine.DirtyEvery = TimeSpan.Zero;
        using var paused = new ManualResetEventSlim();
        sim.BeforeMove = _ => { engine.Pause(); paused.Set(); };
        var run = Task.Run(() => engine.Run(JobKind.Defragment, CancellationToken.None));
        Assert.True(paused.Wait(TimeSpan.FromSeconds(20)));
        await Task.Delay(200);
        sim.IsDirty = true;
        engine.Resume();
        await Assert.ThrowsAsync<IOException>(() => run);
        Assert.Equal(1, sim.MoveCalls);
        Assert.True(engine.Status.BytesMoved > 0);
    }

    [Theory]
    [InlineData(JobKind.Consolidate)]
    [InlineData(JobKind.BootOptimize)]
    [InlineData(JobKind.Defragment)]
    public void Freshly_freed_gap_larger_than_a_step_does_not_lock_the_file(JobKind job)
    {
        const long size = 25_600, inTarget = 16 + 20_000;
        var sim = new SimVolume(Info(400_000)) { CheckpointEvery = 0, WindowsErrors = true };
        sim.Reserve(0, 16);
        sim.AddFile(new FileItem { Id = 10, Name = "film", Path = @"T:\film", Size = size * 4096, Modified = DateTime.Now, Flags = job == JobKind.BootOptimize ? FileFlags.Boot : 0 },
            job == JobKind.Defragment ? [new Extent(0, 100_000, size / 2), new Extent(size / 2, 200_000, size / 2)] : [new Extent(0, 100_000, size)]);
        sim.AddFile(new FileItem { Id = 11, Name = "alt", Path = @"T:\alt", Size = 4096 }, [new Extent(0, inTarget, 40_000)]);
        sim.FinishSetup();
        // von einem anderen Programm gelöscht: laut Belegung frei, NTFS gibt den Platz erst nach dem nächsten Prüfpunkt her
        sim.CheckpointEvery = 6;
        sim.DeleteLikeOtherProgram(11);
        var s = new AppSettings { HddLargeToEnd = false, HddBootFilesFront = false };
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(500);
        new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(job, CancellationToken.None);
        var f = m.Files.First(x => x.Id == 10);
        Assert.Equal(1, f.Fragments);
        Assert.Equal(0, (int)(f.Flags & FileFlags.Locked));
    }

    [Fact]
    public void A_large_file_is_named_in_one_note_only()
    {
        const long total = 400_000;
        var sim = new SimVolume(Info(total)) { CheckpointEvery = 0 };
        sim.Reserve(0, 16);
        var ext = new List<Extent>();
        long at = 16;
        ulong id = 50;
        void Lock(long l) { sim.AddFile(new FileItem { Id = id++, Name = "l" + id, Size = 1 }, [new Extent(0, at, l)], locked: true); at += l; }
        for (int i = 0; i < 20; i++) { ext.Add(new Extent(i * 5000L, at, 5000)); at += 5000; Lock(10); }
        for (int g = 0; g < 4; g++) { at += 26_000; Lock(10); }
        Lock(total - at);
        sim.AddFile(new FileItem { Id = 10, Name = "vm", Path = @"T:\vm", Size = 100_000 * 4096L, Modified = DateTime.Now }, ext.ToArray());
        sim.FinishSetup();
        var s = new AppSettings { HddLargeToEnd = false, HddBootFilesFront = false, HddConsolidate = false };
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(100);
        Assert.Single(new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(JobKind.Optimize, CancellationToken.None).Notes);
    }

    [Fact]
    public void Chosen_files_that_cannot_be_joined_are_named_honestly()
    {
        var sim = Sim(new Extent(0, 2000, 50));
        var (_, none) = EngineTests.Prepare(sim);
        none.Only = _ => false; // so kommt eine Datei an, die ganz in der MFT liegt
        Assert.Contains("MFT", Assert.Single(none.Run(JobKind.Files, CancellationToken.None).Notes));

        var (model, packed) = EngineTests.Prepare(sim);
        var f = model.Files.Single(x => x.Id == 10);
        f.Extents = [new Extent(0, -1, 100)];
        f.OtherExtents = [new Extent(0, 2000, 20), new Extent(20, 4000, 20)];
        f.Update();
        packed.Only = _ => true;
        string note = Assert.Single(packed.Run(JobKind.Files, CancellationToken.None).Notes);
        Assert.True(note.Contains("komprimiert") || note.Contains("compressed"), note);
    }

    [Fact]
    public void Boot_file_estimate_is_an_upper_bound()
    {
        var sim = new SimVolume(Info(20_000)) { CheckpointEvery = 0 };
        sim.Reserve(0, 100);
        sim.Reserve(1100, 3900);
        sim.AddFile(new FileItem { Id = 10, Name = "boot.dll", Path = @"T:\boot.dll", Size = 1000 * 4096, Modified = DateTime.Now, Flags = FileFlags.Boot }, [new Extent(0, 5000, 600), new Extent(600, 7000, 400)]);
        sim.FinishSetup();
        var s = new AppSettings();
        var m = Analyzer.Analyze(sim, s, null, CancellationToken.None);
        m.BuildMap(100);
        var (bytes, bound) = ShadowCopies.Estimate(m, s, JobKind.BootOptimize);
        var report = new DefragEngine(sim, m, s) { BusyWait = TimeSpan.Zero }.Run(JobKind.BootOptimize, CancellationToken.None);
        Assert.Equal(GrowthBound.AtMost, bound);
        Assert.True(bytes >= report.BytesMoved, $"{bytes / 4096} < {report.BytesMoved / 4096}");
    }

    [Fact]
    public void Broken_time_stamp_counts_as_no_date() =>
        Assert.Equal(default, MftAssembler.SafeTime(() => DateTime.FromFileTime(long.MaxValue)));

    [Fact]
    public void Parser_keeps_further_long_names_but_not_dos_names()
    {
        var rec = MftParserTests.BuildRecord(1, false, "eins.bin", 30, [new Extent(0, 100, 10)], 40_960, ("EINS~1.BIN", 30, 2), ("zwei.bin", 31, 1));
        Assert.True(MftParser.ApplyFixup(rec));
        var r = MftParser.Parse(rec, 40)!;
        Assert.Equal("eins.bin", r.Name);
        Assert.Equal((31L | 1L << 48, "zwei.bin"), Assert.Single(r.MoreNames!));
    }

    /// <summary>Datei unter D:\Daten mit hartem Link unter D:\Sicherung und (im Erweiterungsdatensatz) unter D:\Dritte.</summary>
    [Fact]
    public void Every_name_of_a_hard_linked_file_counts()
    {
        static MftRecord Dir(long index, string name) => new() { Index = index, Sequence = 1, IsDirectory = true, Name = name, NameSpace = 3, ParentRef = 5 };
        VolumeModel Build()
        {
            var a = new MftAssembler(Info(20_000));
            a.Add(Dir(30, "Daten"));
            a.Add(Dir(31, "Sicherung"));
            a.Add(Dir(32, "Dritte"));
            a.Add(new MftRecord { Index = 41, IsExtension = true, BaseIndex = 40, BaseSeq = 1, Name = "drei.bin", NameSpace = 1, ParentRef = 32, MoreNames = [(31, "vier.bin")] });
            a.Add(new MftRecord
            {
                Index = 40, Sequence = 1, Name = "eins.bin", NameSpace = 1, ParentRef = 30, MoreNames = [(31, "zwei.bin")], HasAttributeList = true,
                Streams = [new MftStream { Type = MftParser.AttrData, DataSize = 40_960, Runs = [new Extent(0, 100, 10)] }],
            });
            return a.Build(new ClusterBitmap(20_000), default);
        }
        foreach (string path in new[] { @"T:\Daten\eins.bin", @"T:\Sicherung\zwei.bin", @"T:\Dritte\drei.bin", @"T:\Sicherung\vier.bin" })
        {
            var m = Build();
            var f = Assert.Single(m.Files, x => !x.IsDirectory);
            Assert.True(Classifier.Matcher(m, [path])(f), path);
            Assert.True(Classifier.Matcher(m, [Path.GetDirectoryName(path)!])(f), path);
            Classifier.Apply(m, new AppSettings { Exclusions = [Path.GetDirectoryName(path)!] }, [path]);
            Assert.True((f.Flags & (FileFlags.Excluded | FileFlags.Boot)) == (FileFlags.Excluded | FileFlags.Boot), path);
        }
        var other = Build();
        Assert.False(Classifier.Matcher(other, [@"T:\Sicherung\eins.bin"])(other.Files.Single(x => !x.IsDirectory)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Names_of_an_outdated_extension_record_do_not_count(bool newerExtension)
    {
        var a = new MftAssembler(Info(20_000));
        a.Add(new MftRecord { Index = 30, Sequence = 1, IsDirectory = true, Name = "Daten", NameSpace = 3, ParentRef = 5 });
        a.Add(new MftRecord { Index = 41, IsExtension = true, BaseIndex = 40, BaseSeq = 4, Name = "fremd.bin", NameSpace = 1, ParentRef = 30, Streams = [new MftStream { Type = MftParser.AttrData, StartVcn = 10, Runs = [new Extent(10, 300, 5)] }] });
        if (newerExtension) a.Add(new MftRecord { Index = 42, IsExtension = true, BaseIndex = 40, BaseSeq = 5, Name = "zwei.bin", NameSpace = 1, ParentRef = 30 });
        a.Add(new MftRecord
        {
            Index = 40, Sequence = 5, Name = "eins.bin", NameSpace = 1, ParentRef = 30, HasAttributeList = true,
            Streams = [new MftStream { Type = MftParser.AttrData, DataSize = 40_960, Runs = [new Extent(0, 100, 10)] }],
        });
        var m = a.Build(new ClusterBitmap(20_000), default);
        var f = Assert.Single(m.Files, x => !x.IsDirectory);
        Assert.False(Classifier.Matcher(m, [@"T:\Daten\fremd.bin"])(f));
        Assert.Equal(newerExtension, Classifier.Matcher(m, [@"T:\Daten\zwei.bin"])(f));
    }

    [Fact]
    public void Boot_order_finds_a_file_by_its_second_name()
    {
        var sim = new SimVolume(Info(20_000)) { CheckpointEvery = 0 };
        sim.Reserve(0, 16);
        void Add(ulong id, string name, long lcn, params (ulong, string)[] other) =>
            sim.AddFile(new FileItem { Id = id, Name = name, Path = @"T:\" + name, Size = 40_960, Flags = FileFlags.Boot, OtherNames = other.Length > 0 ? other : null }, [new Extent(0, lcn, 10)]);
        Add(10, "a", 5000);
        Add(11, "b", 7000, (5, "link"));
        Add(12, "c", 9000);
        sim.FinishSetup();
        var (m, engine) = EngineTests.Prepare(sim);
        engine.BootOrder = [@"T:\link", @"T:\c", @"T:\a"];
        engine.Run(JobKind.BootOptimize, CancellationToken.None);
        Assert.Equal(["b", "c", "a"], m.Files.Where(f => (f.Flags & FileFlags.Boot) != 0).OrderBy(f => f.FirstLcn).Select(f => f.Name));
    }

    [Theory]
    [InlineData(183, "ST2000LM015-2E8174", false)]
    [InlineData(183, "ST2000DM008-2FR102", true)]
    [InlineData(181, "SK hynix SC311 SATA 512GB", false)]
    [InlineData(183, "HFS256G32TNF-N3A0A", false)]
    [InlineData(181, "HFS256G39TND-N210A", false)]
    [InlineData(181, "HFS480G32FEH-BA10A", true)]
    [InlineData(171, "OCZ-VERTEX460A", false)]
    [InlineData(198, "OCZ-ARC100", false)]
    [InlineData(198, "ST2000LM015-2E8174", true)]
    public void Vendor_counters_are_no_defects(int id, string model, bool defect) =>
        Assert.Equal(defect, SmartReader.Describe(id, 100, 100, 0, 7, model).Status == SmartStatus.Warn);

    [Fact]
    public void Wear_ignores_the_exception_counter_of_Samsung()
    {
        List<SmartAttribute> a = [SmartReader.Describe(202, 100, 100, 10, 0), SmartReader.Describe(177, 88, 88, 0, 120)];
        Assert.Equal(12, HealthProbe.WearOf(a, "SAMSUNG MZ7L3960HCJR-00A07"));
        Assert.Equal(12, HealthProbe.WearOf(a, "MZ7LH480HAHQ"));
        Assert.Equal(0, HealthProbe.WearOf(a, "CT500MX500SSD1"));
    }

    [Fact]
    public void Nvme_state_names_its_reason()
    {
        var log = new byte[512];
        log[3] = 100; log[4] = 10;
        Assert.Empty(SmartReader.NvmeNotes(log));
        log[0] = 0x02; // nur Temperatur: nennt AddHeat
        Assert.Empty(SmartReader.NvmeNotes(log));
        log[160] = 5;
        Assert.Contains("5", Assert.Single(SmartReader.NvmeNotes(log)));
        log[0] = 0x04;
        log[3] = 5;
        Assert.Equal(3, SmartReader.NvmeNotes(log).Count);
    }
}
