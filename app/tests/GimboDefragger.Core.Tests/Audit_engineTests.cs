using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Engine: Verschieben, Einordnen, Fortschritt, Ergebnistexte.</summary>
public class Audit_engineTests
{
    private static SimVolume Small(long total = 10_000) => new(new VolumeInfo
    {
        Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096L, Media = MediaKind.Hdd,
    });

    private sealed class Ids
    {
        private ulong _next = 100;

        public FileItem Item(string name, long clusters = 0, DateTime? modified = null, FileFlags flags = FileFlags.None, ulong parent = (ulong)VolumeModel.RootIndex) =>
            new() { Id = _next++, ParentId = parent, Name = name, Size = clusters * 4096, Modified = modified ?? DateTime.Now, Flags = flags };
    }

    private static DefragEngine Engine(IVolume vol, VolumeModel model, AppSettings s) =>
        new(vol, model, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 };

    private static VolumeModel Analyze(IVolume vol, AppSettings s)
    {
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        model.BuildMap(1000);
        return model;
    }

    /// <summary>Laufwerk-Hülle um die Simulation: zählt verschobene Cluster je Datei und kann „abgezogen“ werden.</summary>
    private sealed class Probe(SimVolume sim) : IVolume
    {
        public Dictionary<ulong, long> Moved { get; } = new();

        public int MoveCalls { get; private set; }

        /// <summary>Nach so vielen Verschiebungen ist das Laufwerk weg (-1 = nie).</summary>
        public int GoneAfterMoves { get; set; } = -1;

        public bool IsGone { get; private set; }

        public VolumeInfo Info => sim.Info;

        public bool IsFreeNow(long lcn, long count) => !IsGone && sim.IsFreeNow(lcn, count);

        public VolumeModel Scan(IProgress<ScanProgress>? progress, CancellationToken ct) => sim.Scan(progress, ct);

        public Extent[]? QueryExtents(FileItem file) => IsGone ? null : sim.QueryExtents(file);

        public MoveResult Move(FileItem file, long vcn, long lcn, long count)
        {
            if (!IsGone && GoneAfterMoves >= 0 && MoveCalls >= GoneAfterMoves) IsGone = true;
            if (IsGone) return MoveResult.Locked; // Öffnen schlägt fehl wie bei einer gesperrten Datei
            MoveCalls++;
            var r = sim.Move(file, vcn, lcn, count);
            if (r == MoveResult.Ok) Moved[file.Id] = Moved.GetValueOrDefault(file.Id) + count;
            return r;
        }

        public bool IsAlive() => !IsGone;

        public void Dispose()
        {
        }
    }

    private sealed class Collect : IProgress<double>
    {
        public List<double> Values { get; } = new();

        public void Report(double value) => Values.Add(value);
    }

    [Theory]
    [InlineData(@"D:\VMs\", @"D:\VMs\win.vhdx", true)]
    [InlineData(@"D:\VMs\", @"D:\VMs", true)]
    [InlineData(@"D:\VMs\", @"D:\VMsX\a", false)]
    [InlineData("D:/VMs/", @"D:\VMs\a", true)]
    [InlineData(@"D:\", @"D:\a.bin", true)]
    [InlineData(@"D:\", @"E:\a.bin", false)]
    [InlineData("\"D:\\VMs\\\"", @"D:\VMs\a", true)]
    [InlineData(@"\", @"D:\a.bin", false)]
    [InlineData(@"C:\Users\*\AppData\Local\Temp", @"C:\Users\bob\AppData\Local\Temp\x.tmp", true)]
    [InlineData(@"D:\Games\*\", @"D:\Games\Foo\a.pak", true)]
    [InlineData(@"Steam\steamapps", @"E:\Programme\Steam\steamapps\common\x.pak", true)]
    [InlineData(@"Steam\steamapps", @"E:\Steam\steamappsX\a", false)]
    [InlineData(@"\Temp", @"C:\Temp\a", true)]
    [InlineData(@"\Temp", @"C:\x\Temp\a", false)]
    [InlineData("*.bak", @"D:\Projekt.bak\f.txt", false)]
    [InlineData("*.bak", @"D:\Projekt\f.bak", true)]
    [InlineData("?", @"C:\a\b.txt", false)]
    [InlineData(@"D:\VMs\*", @"D:\VMs\win.vhdx", true)]
    public void Folder_patterns_with_trailing_backslash_match_below(string pattern, string path, bool match)
    {
        Assert.Equal(match, Classifier.ToRegex(pattern).IsMatch(path));
        Assert.Equal(match, Classifier.ToRegex(pattern, compiled: true).IsMatch(path));
    }

    /// <summary>Kleines Laufwerk mit Ordnern ohne fertige Pfade (wie beim Einlesen über die MFT).</summary>
    private static (VolumeModel Model, List<FileItem> Files) Tree()
    {
        var vol = Small();
        var ids = new Ids();
        long lcn = 0;
        var files = new List<FileItem>();
        FileItem Add(FileItem f, long clusters)
        {
            vol.AddFile(f, clusters > 0 ? [new Extent(0, lcn, clusters)] : []);
            lcn += clusters;
            files.Add(f);
            return f;
        }
        var a = Add(ids.Item("A", flags: FileFlags.Directory), 1);
        var b = Add(ids.Item("B", flags: FileFlags.Directory, parent: a.Id), 1);
        var ab = Add(ids.Item("AB", flags: FileFlags.Directory), 1);
        Add(ids.Item("root.bin", 10), 10);
        Add(ids.Item("f1.bin", 10, parent: a.Id), 10);
        Add(ids.Item("f2.bin", 10, parent: a.Id), 10);
        Add(ids.Item("f3.bin", 10, parent: b.Id), 10);
        Add(ids.Item("f4.bin", 10, parent: ab.Id), 10);
        Add(ids.Item("f5.bin", 10, parent: ab.Id), 10);
        vol.FinishSetup();
        var model = vol.Scan(null, CancellationToken.None);
        model.AddDirectoryName((long)a.Id, VolumeModel.RootIndex, "A");
        model.AddDirectoryName((long)b.Id, (long)a.Id, "B");
        model.AddDirectoryName((long)ab.Id, VolumeModel.RootIndex, "AB");
        return (model, model.Files);
    }

    [Fact]
    public void Fast_folders_and_exclusions_without_drive_letter_work_on_every_drive()
    {
        var (model, files) = Tree();
        Classifier.Apply(model, new AppSettings { FastFolders = [@"*\B"], Exclusions = [@"A\B"] });
        var f3 = files.First(f => f.Name == "f3.bin");
        Assert.True((f3.Flags & FileFlags.Fast) != 0);
        Assert.True((f3.Flags & FileFlags.Excluded) != 0);
        Assert.All(files.Where(f => f.Name is "f1.bin" or "f4.bin"), f => Assert.True((f.Flags & (FileFlags.Fast | FileFlags.Excluded)) == 0, f.Name));
    }

    /// <summary>Abgleich ohne Zwischenspeicher als Maßstab.</summary>
    private static bool Naive(VolumeModel model, IEnumerable<string> paths, FileItem f)
    {
        var exact = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var prefixes = new List<string>();
        foreach (var raw in paths)
        {
            string p = raw.Trim().Trim('"').Replace('/', '\\').TrimEnd('\\');
            if (p.Length == 0) continue;
            if (p.Length == 2 && p[1] == ':') { prefixes.Add(p + "\\"); continue; }
            exact.Add(p);
            prefixes.Add(p + "\\");
        }
        string path = model.PathOf(f);
        return exact.Contains(path) || prefixes.Any(pre => path.StartsWith(pre, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Path_cache_and_matcher_agree_with_full_paths()
    {
        var (model, files) = Tree();
        var dirs = new Dictionary<ulong, string>();
        foreach (var f in files) Assert.Equal(model.PathOf(f), Classifier.PathOf(model, f, dirs));
        foreach (var f in files) Assert.Equal(model.PathOf(f), Classifier.PathOf(model, f, dirs)); // aus dem Zwischenspeicher

        string[][] choices =
        [
            [@"T:\A"], [@"T:\A\"], [@"T:\A\B\f3.bin"], [@"T:\"], ["T:/AB/f4.bin"], [@"T:\root.bin", @"T:\AB"], [@"T:\A\f2.bin", @"T:\A\B"],
        ];
        foreach (var choice in choices)
        {
            var m = Classifier.Matcher(model, choice);
            // zweimal: einmal beim Füllen des Zwischenspeichers, einmal daraus
            for (int round = 0; round < 2; round++)
                foreach (var f in files)
                    Assert.True(Naive(model, choice, f) == m(f), $"{string.Join(";", choice)}: {model.PathOf(f)} (Runde {round})");
        }

        // Ausschluss mit abschließendem Backslash trifft alles darunter, aber nicht den Geschwisterordner „AB“
        Classifier.Apply(model, new AppSettings { Exclusions = [@"T:\A\"] });
        foreach (var f in files)
        {
            string p = model.PathOf(f);
            bool below = p.Equals(@"T:\A", StringComparison.OrdinalIgnoreCase) || p.StartsWith(@"T:\A\", StringComparison.OrdinalIgnoreCase);
            Assert.True(below == ((f.Flags & FileFlags.Excluded) != 0), p);
        }
    }

    [Fact]
    public void Matcher_with_many_chosen_paths_stays_fast()
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 20_000, Seed = 3 });
        var (model, _) = EngineTests.Prepare(vol);
        var chosen = Enumerable.Range(0, 20_000).Select(i => $@"T:\Ordner{i % 50}\gewaehlt{i}.bin").ToList();
        chosen.Add(model.Files.First(f => f.Path != null && !f.IsDirectory).Path!);
        var m = Classifier.Matcher(model, chosen);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int hits = model.Files.Count(m);
        sw.Stop();
        Assert.True(hits >= 1);
        // vorher jeder Pfad gegen jede Wahl: 20.000 × 20.000 Vergleiche, mehrere Sekunden
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(1), $"{sw.Elapsed.TotalMilliseconds:0} ms");
    }

    [Fact]
    public void Optimize_on_ssd_only_joins_heavily_split_files()
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 300_000, Files = 2000, Media = MediaKind.Ssd, Seed = 2 });
        var s = new AppSettings { SsdMinFragments = 4 };
        var (model, engine) = EngineTests.Prepare(vol, s);
        var keep = model.Files.Where(f => f.Clusters > 0 && f.Fragments < 4).ToDictionary(f => f.Id, f => f.Extents);
        Assert.Contains(model.Files, f => f.Movable && f.Fragments is > 1 and < 4);
        Assert.Contains(model.Files, f => f.Movable && f.Fragments >= 4);
        var report = engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // nichts umsortiert: wenig zersplitterte und zusammenhängende Dateien bleiben, wo sie sind
        foreach (var (id, ext) in keep)
            Assert.True(Extents.SameLayout(ext, vol.TruthOf(id)), $"Datei {id} wurde auf der SSD verschoben");
        Assert.DoesNotContain(model.Files, f => f.Movable && f.Fragments >= 4);
        Assert.Contains(report.Notes, n => n.Contains("SSD"));
    }

    [Fact]
    public void Chosen_compressed_file_is_reported_as_compressed()
    {
        var vol = Small();
        var ids = new Ids();
        var packed = ids.Item("gepackt.dat", 30, flags: FileFlags.Compressed);
        vol.AddFile(packed, [new Extent(0, 100, 10), new Extent(10, 300, 10), new Extent(20, 500, 10)]);
        vol.FinishSetup();
        var s = new AppSettings();
        var model = Analyze(vol, s);
        var engine = Engine(vol, model, s);
        engine.Only = Classifier.Matcher(model, [@"T:\gepackt.dat"]);
        var report = engine.Run(JobKind.Files, CancellationToken.None);
        Assert.Equal(0, report.FilesMoved);
        Assert.Contains(report.Notes, n => n.Contains("komprimiert") || n.Contains("compressed"));
        Assert.DoesNotContain(report.Notes, n => n.Contains("ausgeschlossen") || n.Contains("excluded"));
        Assert.Equal(0, vol.MoveCalls);
    }

    [Fact]
    public void Join_moves_only_the_small_piece_in_front_of_the_large_one()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("vorn.dat", 1000), [new Extent(0, 0, 1000)]);
        var big = ids.Item("vhdx.bin", 1010);
        // Stück 1 (VCN 0) ist klein und liegt weit hinten, Stück 2 ist groß; direkt davor sind 10 Cluster frei
        vol.AddFile(big, [new Extent(0, 5000, 10), new Extent(10, 1010, 1000)]);
        vol.AddFile(ids.Item("mitte.dat", 2990), [new Extent(0, 2010, 2990)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(10, vol.ClustersMoved);
        var after = vol.TruthOf(big.Id);
        Assert.Equal(1, Extents.CountFragments(after));
        Assert.Equal(1000, after[0].Lcn);
    }

    [Fact]
    public void Join_moves_small_pieces_before_and_behind_the_large_one()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("vorn.dat", 1000), [new Extent(0, 0, 1000)]);
        var big = ids.Item("db.bin", 1030);
        // klein – groß – klein; vor dem großen Stück 10, dahinter 20 Cluster frei
        vol.AddFile(big, [new Extent(0, 6000, 10), new Extent(10, 1010, 1000), new Extent(1010, 7000, 20)]);
        vol.AddFile(ids.Item("mitte.dat", 2970), [new Extent(0, 2030, 2970)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(30, vol.ClustersMoved);
        var after = vol.TruthOf(big.Id);
        Assert.Equal(1, Extents.CountFragments(after));
        Assert.Equal(1000, after[0].Lcn);
    }

    [Fact]
    public void Many_fragments_move_in_one_call_per_run()
    {
        var vol = Small();
        var ids = new Ids();
        var many = ids.Item("log.db", 500);
        // 50 Stücke à 10 Cluster, dazwischen je eine Fülldatei
        vol.AddFile(many, Enumerable.Range(0, 50).Select(i => new Extent(i * 10, i * 20, 10)).ToArray());
        for (int i = 0; i < 50; i++) vol.AddFile(ids.Item($"fuell{i}.dat", 10), [new Extent(0, i * 20 + 10, 10)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(1, Extents.CountFragments(vol.TruthOf(many.Id)));
        Assert.Equal(500, Extents.CountClusters(vol.TruthOf(many.Id)));
        Assert.Equal(1, vol.MoveCalls);
    }

    [Fact]
    public void Sparse_gap_still_splits_the_move()
    {
        var vol = Small();
        var ids = new Ids();
        var sparse = ids.Item("sparse.img", 30);
        vol.AddFile(sparse, [new Extent(0, 0, 10), new Extent(10, -1, 10), new Extent(20, 20, 10)]);
        vol.AddFile(ids.Item("fuell.dat", 10), [new Extent(0, 10, 10)]);
        vol.AddFile(ids.Item("dahinter.dat", 10), [new Extent(0, 30, 10)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        Assert.Equal(2, model.Files.First(f => f.Id == sparse.Id).Fragments);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        var after = vol.TruthOf(sparse.Id);
        Assert.Equal(1, Extents.CountFragments(after));
        Assert.Contains(after, e => e.IsVirtual);
        Assert.Equal(2, vol.MoveCalls);
    }

    [Fact]
    public void Moved_files_count_once_and_match_the_moved_flags()
    {
        var vol = EngineTests.Aged(seed: 11);
        var (model, engine) = EngineTests.Prepare(vol);
        var report = engine.Run(JobKind.Optimize, CancellationToken.None);
        Assert.True(report.FilesMoved > 0);
        Assert.Equal(model.Files.Count(f => (f.Flags & FileFlags.Moved) != 0), report.FilesMoved);
    }

    /// <summary>Eine zersplitterte Datei, die sich in der Simulation nicht verschieben lässt.</summary>
    private static (SimVolume Vol, FileItem File) LockedSplitFile()
    {
        var vol = Small();
        var ids = new Ids();
        var f = ids.Item("outlook.pst", 20);
        vol.AddFile(f, [new Extent(0, 0, 10), new Extent(10, 20, 10)], locked: true);
        vol.AddFile(ids.Item("fuell.dat", 10), [new Extent(0, 10, 10)]);
        vol.AddFile(ids.Item("dahinter.dat", 10), [new Extent(0, 30, 10)]);
        vol.FinishSetup();
        return (vol, f);
    }

    [Fact]
    public void Locked_file_counts_once_as_skipped()
    {
        var (vol, _) = LockedSplitFile();
        var (model, engine) = EngineTests.Prepare(vol);
        var report = engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(1, report.FilesSkipped);
        Assert.True(report.Summary.Contains("übersprungen") || report.Summary.Contains("skipped"), report.Summary);
    }

    [Fact]
    public void Lock_from_a_run_does_not_stick_to_the_reused_model()
    {
        var (vol, file) = LockedSplitFile();
        var (model, engine) = EngineTests.Prepare(vol);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        var item = model.Files.First(f => f.Id == file.Id);
        Assert.Equal(2, item.Fragments);
        // die Datei war nur kurz in Benutzung: der nächste Lauf auf demselben Modell versucht sie wieder
        vol.AllFiles.First(x => x.Template.Id == file.Id).Locked = false;
        Engine(vol, model, new AppSettings()).Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(1, item.Fragments);
    }

    [Fact]
    public void Cold_split_file_is_written_once_straight_to_the_end()
    {
        var sim = Small();
        var ids = new Ids();
        for (int i = 0; i < 40; i++) sim.AddFile(ids.Item($"klein{i}.dat", 50), [new Extent(0, i * 50, 50)]);
        var cold = ids.Item("alt.iso", 600, modified: new DateTime(2000, 1, 1));
        sim.AddFile(cold, [new Extent(0, 2500, 200), new Extent(200, 4500, 200), new Extent(400, 6500, 200)]);
        sim.FinishSetup();
        var probe = new Probe(sim);
        var s = new AppSettings { LargeFileMb = 1, ColdDays = 30, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = false };
        var model = Analyze(probe, s);
        Assert.True(Classifier.IsCold(model.Files.First(f => f.Id == cold.Id), s));
        Engine(probe, model, s).Run(JobKind.Optimize, CancellationToken.None);
        Assert.Null(sim.Verify());
        var after = sim.TruthOf(cold.Id);
        Assert.Equal(1, Extents.CountFragments(after));
        Assert.Equal(600, probe.Moved[cold.Id]); // einmal geschrieben, nicht erst nach vorn und dann nach hinten
        Assert.True(after[0].Lcn >= 9000, $"liegt bei {after[0].Lcn}");
    }

    [Fact]
    public void Closing_gaps_still_evicts_after_large_files_went_to_the_end()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("x.dat", 100), [new Extent(0, 0, 100)]);
        // Lücke von 3 Clustern bei 100, in die keine Datei passt
        vol.AddFile(ids.Item("b.dat", 200), [new Extent(0, 103, 200)]);
        vol.AddFile(ids.Item("c.dat", 300), [new Extent(0, 303, 300)]);
        vol.AddFile(ids.Item("film.mkv", 1000, modified: new DateTime(2000, 1, 1)), [new Extent(0, 603, 1000)]);
        vol.AddFile(ids.Item("neu.bin", 2000), [new Extent(0, 1603, 2000)]);
        vol.FinishSetup();
        var s = new AppSettings { LargeFileMb = 2, ColdDays = 30, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = false };
        var (model, engine) = EngineTests.Prepare(vol, s);
        engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // vorn keine Lücke mehr: die Daten liegen am Stück, der freie Platz dahinter
        var first = model.Free.GapAtOrAfter(0);
        Assert.NotNull(first);
        Assert.True(first.Value.Lcn >= 2600, $"erste Lücke bei {first.Value.Lcn}");
    }

    [Fact]
    public void Closing_gaps_does_not_rewrite_a_big_file_for_a_tiny_gap()
    {
        var vol = Small(20_000);
        var ids = new Ids();
        vol.AddFile(ids.Item("x.dat", 100), [new Extent(0, 0, 100)]);
        var tiny = ids.Item("klein.tmp", 4);
        vol.AddFile(tiny, [new Extent(0, 100, 4)]);
        var big = ids.Item("gross.dat", 6000);
        vol.AddFile(big, [new Extent(0, 104, 6000)]);
        vol.FinishSetup();
        // eine Kleinigkeit vorn gelöscht: 16 KB Lücke vor 23 MB
        vol.RemoveFile(tiny.Id);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(104, vol.TruthOf(big.Id)[0].Lcn);
        Assert.Equal(0, vol.MoveCalls);
    }

    [Fact]
    public void Closing_gaps_takes_the_rearmost_of_equal_files()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("x.dat", 100), [new Extent(0, 0, 100)]);
        var near = ids.Item("nah.dat", 10);
        vol.AddFile(near, [new Extent(0, 110, 10)]);
        vol.AddFile(ids.Item("block.dat", 4880), [new Extent(0, 120, 4880)]);
        var far = ids.Item("fern.dat", 10);
        vol.AddFile(far, [new Extent(0, 9000, 10)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(1, vol.MoveCalls);
        Assert.Equal(110, vol.TruthOf(near.Id)[0].Lcn);
        Assert.Equal(100, vol.TruthOf(far.Id)[0].Lcn);
    }

    [Fact]
    public void Mft_with_three_pieces_and_no_room_behind_ends_in_two()
    {
        var vol = EngineTests.Aged(seed: 29);
        vol.AllowMftMove = true;
        var (m0, _) = EngineTests.Prepare(vol);
        var mft = m0.Files.First(f => (f.Flags & FileFlags.Mft) != 0);
        var e = mft.Extents.Single();
        // direkt hinter der MFT belegt
        vol.AddFile(new FileItem { Id = 9_000_000, ParentId = VolumeModel.RootIndex, Name = "block.dat", Modified = DateTime.Now }, [new Extent(0, e.End, 64)]);
        var runs = vol.ReadBitmap(CancellationToken.None).FreeRuns().Where(r => r.Length >= 32 && !vol.MftZone.Overlaps(r.Lcn, r.Length)).ToList();
        vol.Relocate(mft.Id, [e, new Extent(e.Length, runs[^1].Lcn, 32), new Extent(e.Length + 32, runs[^2].Lcn, 32)]);

        var (model, engine) = EngineTests.Prepare(vol);
        Assert.Equal(3, model.Files.First(f => (f.Flags & FileFlags.Mft) != 0).Fragments);
        var report = engine.Run(JobKind.MftOptimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(2, Extents.CountFragments(vol.TruthOf(mft.Id)));
        Assert.Contains(report.Notes, n => n.Contains("verringert") || n.Contains("reduced"));
    }

    [Fact]
    public void Drive_gone_mid_run_fails_instead_of_locking_every_file()
    {
        var sim = EngineTests.Aged(seed: 13);
        var probe = new Probe(sim) { GoneAfterMoves = 5 };
        var s = new AppSettings();
        var model = Analyze(probe, s);
        var engine = Engine(probe, model, s);
        Assert.Throws<VolumeLostException>(() => engine.Run(JobKind.Optimize, CancellationToken.None));
        // höchstens die in der Simulation wirklich gesperrten Dateien sind als gesperrt markiert
        int reallyLocked = sim.AllFiles.Count(x => x.Locked);
        Assert.True(model.Files.Count(f => (f.Flags & FileFlags.Locked) != 0) <= reallyLocked);
        Assert.False(engine.Status.Running);
    }

    [Fact]
    public void Foreign_write_in_the_target_only_blocks_what_is_really_used()
    {
        var vol = Small();
        var ids = new Ids();
        var split = ids.Item("teile.dat", 1000);
        vol.AddFile(split, Enumerable.Range(0, 4).Select(i => new Extent(i * 250, i * 500, 250)).ToArray());
        for (int i = 0; i < 3; i++) vol.AddFile(ids.Item($"fuell{i}.dat", 250), [new Extent(0, i * 500 + 250, 250)]);
        vol.AddFile(ids.Item("block.dat", 3250), [new Extent(0, 1750, 3250)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        long freeBefore = model.ComputeStats().FreeClusters;
        // Windows schreibt nach der Analyse einen Cluster mitten in die große Lücke
        vol.Reserve(5500, 1);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        Assert.Null(vol.Verify());
        long lost = freeBefore - model.ComputeStats().FreeClusters;
        Assert.True(lost is > 0 and <= 256, $"{lost} Cluster als belegt verbucht");
    }

    [Fact]
    public void Overall_progress_follows_phase_weights_and_part_done()
    {
        var w = new EngineStatus { PhaseCount = 3, PhaseWeights = [0.8, 0.1, 0.1], PhaseIndex = 0, Done = 50, Total = 100 };
        Assert.Equal(0.4, w.Overall, 6);
        Assert.Equal(0.8, (w with { PhaseIndex = 1, Done = 0 }).Overall, 6);
        Assert.Equal(0.4, (w with { Done = 0, PartDone = 50 }).Overall, 6);
        Assert.Equal(0.8, (w with { Done = 90, PartDone = 50 }).Overall, 6); // nie über das Ende des Schritts
        var plain = new EngineStatus { PhaseCount = 2, PhaseIndex = 1, Done = 50, Total = 100 };
        Assert.Equal(0.75, plain.Overall, 6);
    }

    [Fact]
    public void Summary_uses_singular_and_shows_work_done_before_stop()
    {
        string one = new RunReport { FilesMoved = 1, BytesMoved = 4096, Duration = TimeSpan.FromSeconds(3) }.Summary;
        Assert.True(one.Contains("1 Datei verschoben") || one.Contains("1 file moved"), one);
        string many = new RunReport { FilesMoved = 3, BytesMoved = 4096 }.Summary;
        Assert.True(many.Contains("3 Dateien verschoben") || many.Contains("3 files moved"), many);
        string stopped = new RunReport { Cancelled = true, FilesMoved = 12, BytesMoved = 1 << 20 }.Summary;
        Assert.True(stopped.Contains("Abgebrochen nach 12 Dateien") || stopped.Contains("Stopped after 12 files"), stopped);
        string nothing = new RunReport { Cancelled = true }.Summary;
        Assert.True(nothing is "Abgebrochen" or "Cancelled", nothing);
        string dry = new RunReport { DryRun = true, FilesMoved = 1 }.Summary;
        Assert.True(dry.Contains("1 Datei würde verschoben") || dry.Contains("1 file would be moved"), dry);
    }

    [Fact]
    public void Windows_progress_is_read_per_line_without_report_values()
    {
        var p = new Collect();
        Retrim.ReportLines("Wird ausgeführt:\r\n\tRetrim:  43% abgeschlossen...\r\n\tFragmentierter Speicherplatz insgesamt = 7%\r\n", p);
        Assert.Equal(new[] { 0.43 }, p.Values);
        p.Values.Clear();
        Retrim.ReportLines("Defragmentierung: 10% … 12% abgeschlossen\rDefragmentierung: 3% abgeschlossen", p);
        Assert.Equal(new[] { 0.12, 0.03 }, p.Values);
        p.Values.Clear();
        Retrim.ReportLines("Birleştirme: %43 tamamlandı", p); // türkisch: Zeichen vor der Zahl
        Assert.Equal(new[] { 0.43 }, p.Values);
    }

    [Theory]
    [InlineData("\tFragmentierter Speicherplatz insgesamt = 7%\n\tMFT-Nutzung = 100%", 0.07)]
    [InlineData("\tTotal fragmented space      = 2%\n\tMFT usage = 100%", 0.02)]
    [InlineData("\tMFT usage = 100%\n\tSpazio frammentato totale = 12%", 0.12)]
    [InlineData("\tToplam parçalanmış alan = %43", 0.43)]
    [InlineData("\tEspace fragmenté total = 5\u00a0%", 0.05)]
    [InlineData("\tFree space = 49%\n\tunbekannte Sprache = 3%", null)]
    public void Windows_analysis_is_read_in_several_languages(string output, double? expected) =>
        Assert.Equal(expected, Retrim.FragmentedShare(output));

    [Fact]
    public async Task Pause_before_the_run_then_stop_moves_nothing()
    {
        var vol = EngineTests.Aged(seed: 13);
        var (model, engine) = EngineTests.Prepare(vol);
        using var cts = new CancellationTokenSource();
        engine.Pause();
        var run = Task.Run(() => engine.Run(JobKind.Optimize, cts.Token));
        await Task.Delay(200);
        Assert.False(run.IsCompleted);
        cts.Cancel();
        var report = await run.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.True(report.Cancelled);
        Assert.Equal(0, vol.MoveCalls);
        Assert.Equal(TimeSpan.Zero, report.Duration); // pausiert: die Laufzeit stand still
        EngineTests.AssertConsistent(vol, model);
    }

    [Fact]
    public void Remap_matches_a_cluster_by_cluster_reference()
    {
        var rng = new Random(4711);
        for (int round = 0; round < 2000; round++)
        {
            // zufällige Datei: Stücke mit und ohne Speicher, VCNs lückenlos
            var ext = new List<Extent>();
            long vcn = 0, lcn = 1000;
            int pieces = rng.Next(1, 8);
            for (int i = 0; i < pieces; i++)
            {
                long len = rng.Next(1, 20);
                bool virt = rng.Next(5) == 0;
                ext.Add(new Extent(vcn, virt ? -1 : lcn, len));
                vcn += len;
                lcn += len + rng.Next(0, 3) * 7;
            }
            long total = vcn;
            var arr = Expand(ext.ToArray(), total);
            long from = rng.Next(0, (int)total + 3);
            long count = rng.Next(1, 25);
            long target = 100_000 + rng.Next(0, 1000);
            var res = Extents.Remap(ext.ToArray(), from, count, target);

            bool possible = from + count <= total;
            for (long v = from; possible && v < from + count; v++)
                if (arr[v] < 0) possible = false;
            if (!possible)
            {
                Assert.Null(res);
                continue;
            }
            Assert.NotNull(res);
            for (long v = from; v < from + count; v++) arr[v] = target + (v - from);
            EngineTests.AssertVcnsComplete(res, $"Runde {round}");
            Assert.Equal(arr, Expand(res, total));
        }

        static long[] Expand(Extent[] ext, long total)
        {
            var a = new long[total];
            long covered = 0;
            foreach (var e in ext)
            {
                for (long i = 0; i < e.Length; i++) a[e.Vcn + i] = e.IsVirtual ? -1 : e.Lcn + i;
                covered += e.Length;
            }
            Assert.Equal(total, covered);
            return a;
        }
    }

    private static AppSettings ColdToEnd() => new() { LargeFileMb = 1, ColdDays = 30, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = false };

    [Fact]
    public void Closing_gaps_alone_leaves_large_cold_files_at_the_end()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("x.dat", 100), [new Extent(0, 0, 100)]);
        // Lücke 100..600, in die der Film passen würde
        vol.AddFile(ids.Item("neu.bin", 300), [new Extent(0, 600, 300)]);
        var film = ids.Item("film.mkv", 400, modified: new DateTime(2000, 1, 1));
        vol.AddFile(film, [new Extent(0, 9000, 400)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, ColdToEnd());
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.True(vol.TruthOf(film.Id)[0].Lcn >= 9000, $"liegt bei {vol.TruthOf(film.Id)[0].Lcn}"); // nie nach vorn, das nächste Optimieren schöbe ihn sonst zurück
    }

    [Fact]
    public void Defragment_joins_a_large_cold_file_at_the_end()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("a.dat", 300), [new Extent(0, 300, 300)]);
        var film = ids.Item("film.mkv", 400, modified: new DateTime(2000, 1, 1));
        // zwei gleich große Stücke, hinter dem ersten steht eine Datei: am Ort zusammenfügen geht nicht
        vol.AddFile(film, [new Extent(0, 1000, 200), new Extent(200, 3000, 200)]);
        vol.AddFile(ids.Item("b.dat", 50), [new Extent(0, 1200, 50)]);
        vol.AddFile(ids.Item("c.dat", 300), [new Extent(0, 5000, 300)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, ColdToEnd());
        engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        var after = vol.TruthOf(film.Id);
        Assert.Equal(1, Extents.CountFragments(after));
        Assert.True(after[0].Lcn >= 9000, $"liegt bei {after[0].Lcn}");
    }

    [Fact]
    public void Boot_optimize_keeps_the_load_order_when_a_file_is_already_in_front()
    {
        var vol = Small();
        var ids = new Ids();
        // frei 0..50, A liegt schon so weit vorn wie möglich (keine Lücke davor passt), B und C weiter hinten
        var a = ids.Item("a.pf", 100);
        vol.AddFile(a, [new Extent(0, 50, 100)]);
        vol.AddFile(ids.Item("fill.dat", 850), [new Extent(0, 150, 850)]);
        var b = ids.Item("b.pf", 30);
        vol.AddFile(b, [new Extent(0, 5000, 30)]);
        var c = ids.Item("c.pf", 30);
        vol.AddFile(c, [new Extent(0, 6000, 30)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        var boot = new[] { a, b, c }.Select(x => model.Files.First(f => f.Id == x.Id)).ToList();
        foreach (var f in boot) f.Flags |= FileFlags.Boot;
        model.BuildMap(2000); // die Kennung ändert die Kategorie in der Karte
        engine.BootOrder = boot.Select(f => model.PathOf(f)).ToList();
        engine.Run(JobKind.BootOptimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        long la = vol.TruthOf(a.Id)[0].Lcn, lb = vol.TruthOf(b.Id)[0].Lcn, lc = vol.TruthOf(c.Id)[0].Lcn;
        Assert.True(la < lb && lb < lc, $"A {la}, B {lb}, C {lc}");
        Assert.True(lc < 5000, $"C {lc}"); // trotzdem nach vorn
    }

    [Fact]
    public void Closing_gaps_alone_still_pulls_ordinary_files_from_the_back()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("x.dat", 2000), [new Extent(0, 100, 2000)]);
        // viele große alte Dateien: der Bereich für sie finge bei etwa 6950 an
        var film = ids.Item("film.mkv", 3000, modified: new DateTime(2000, 1, 1));
        vol.AddFile(film, [new Extent(0, 2200, 3000)]);
        var late = ids.Item("spaet.dat", 100);
        vol.AddFile(late, [new Extent(0, 7000, 100)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, ColdToEnd());
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.True(vol.TruthOf(late.Id)[0].Lcn < 7000, $"liegt bei {vol.TruthOf(late.Id)[0].Lcn}");
        Assert.True(vol.TruthOf(film.Id)[0].Lcn >= 2200); // nie nach vorn, höchstens nach hinten ausgewichen
    }

    [Fact]
    public void Defragment_keeps_large_old_boot_files_in_front()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("a.dat", 300), [new Extent(0, 300, 300)]);
        var pf = ids.Item("gross.pf", 400, modified: new DateTime(2000, 1, 1));
        vol.AddFile(pf, [new Extent(0, 1000, 200), new Extent(200, 3000, 200)]);
        vol.AddFile(ids.Item("b.dat", 50), [new Extent(0, 1200, 50)]);
        vol.FinishSetup();
        var s = ColdToEnd();
        s.HddBootFilesFront = true;
        var (model, engine) = EngineTests.Prepare(vol, s);
        model.Files.First(f => f.Id == pf.Id).Flags |= FileFlags.Boot;
        model.BuildMap(2000);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        var after = vol.TruthOf(pf.Id);
        Assert.Equal(1, Extents.CountFragments(after));
        Assert.True(after[0].Lcn < 5000, $"liegt bei {after[0].Lcn}");
    }

    [Fact]
    public void Boot_optimize_still_moves_later_files_forward_after_a_large_one_far_back()
    {
        var vol = Small();
        var ids = new Ids();
        // frei 0..100; davor passt die große Startdatei nirgends hin, hinter ihr ist viel frei
        vol.AddFile(ids.Item("fill1.dat", 4900), [new Extent(0, 100, 4900)]);
        var b = ids.Item("b.pf", 50);
        vol.AddFile(b, [new Extent(0, 5000, 50)]);
        vol.AddFile(ids.Item("fill2.dat", 2950), [new Extent(0, 5050, 2950)]);
        var a = ids.Item("a.pf", 300);
        vol.AddFile(a, [new Extent(0, 8000, 300)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        var boot = new[] { a, b }.Select(x => model.Files.First(f => f.Id == x.Id)).ToList();
        foreach (var f in boot) f.Flags |= FileFlags.Boot;
        model.BuildMap(2000);
        engine.BootOrder = boot.Select(f => model.PathOf(f)).ToList();
        engine.Run(JobKind.BootOptimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(8000, vol.TruthOf(a.Id)[0].Lcn);
        Assert.True(vol.TruthOf(b.Id)[0].Lcn < 100, $"B {vol.TruthOf(b.Id)[0].Lcn}");
    }

    [Fact]
    public void Boot_optimize_joining_a_split_file_far_back_does_not_hold_back_the_next()
    {
        var vol = Small();
        var ids = new Ids();
        // wie oben, nur liegt A in zwei Stücken: sie wird hinten zusammengefügt, B soll trotzdem nach vorn
        vol.AddFile(ids.Item("fill1.dat", 4900), [new Extent(0, 100, 4900)]);
        var b = ids.Item("b.pf", 50);
        vol.AddFile(b, [new Extent(0, 5000, 50)]);
        vol.AddFile(ids.Item("fill2.dat", 2950), [new Extent(0, 5050, 2950)]);
        var a = ids.Item("a.pf", 300);
        vol.AddFile(a, [new Extent(0, 8000, 150), new Extent(150, 8200, 150)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        var boot = new[] { a, b }.Select(x => model.Files.First(f => f.Id == x.Id)).ToList();
        foreach (var f in boot) f.Flags |= FileFlags.Boot;
        model.BuildMap(2000);
        engine.BootOrder = boot.Select(f => model.PathOf(f)).ToList();
        engine.Run(JobKind.BootOptimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Single(vol.TruthOf(a.Id));
        Assert.True(vol.TruthOf(b.Id)[0].Lcn < 100, $"B {vol.TruthOf(b.Id)[0].Lcn}");
    }

    [Fact]
    public void Closing_gaps_alone_moves_old_large_files_in_front_out_of_the_way()
    {
        var vol = Small();
        var ids = new Ids();
        // frei 0..10, davor passt nichts; dahinter eine große alte Datei und eine gewöhnliche
        var film = ids.Item("film.mkv", 300, modified: new DateTime(2000, 1, 1));
        vol.AddFile(film, [new Extent(0, 10, 300)]);
        var n = ids.Item("n.dat", 2000);
        vol.AddFile(n, [new Extent(0, 310, 2000)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, ColdToEnd());
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // weicht nach hinten aus statt als Wand die Lücke offen zu halten
        Assert.True(vol.TruthOf(film.Id)[0].Lcn >= 9000, $"Film bei {vol.TruthOf(film.Id)[0].Lcn}");
        Assert.Equal(0, vol.TruthOf(n.Id)[0].Lcn);
    }

    [Fact]
    public void Optimize_clears_ordinary_files_out_of_the_end_so_old_large_files_get_there()
    {
        var vol = Small();
        var ids = new Ids();
        // ältere HDD: vorn ein alter Film, dahinter bis ans Ende gewöhnliche Dateien mit kleinen Lücken
        var film = ids.Item("film.mkv", 1000, modified: new DateTime(2000, 1, 1));
        vol.AddFile(film, [new Extent(0, 0, 1000)]);
        for (long lcn = 1000; lcn + 60 <= 10_000; lcn += 100) vol.AddFile(ids.Item($"n{lcn}.dat", lcn % 200 == 0 ? 60 : 30), [new Extent(0, lcn, lcn % 200 == 0 ? 60 : 30)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, ColdToEnd());
        engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // schon im ersten Lauf: die Automatik startet bei 0 % Fragmentierung keinen zweiten
        Assert.True(vol.TruthOf(film.Id)[0].Lcn >= 8000, $"Film bei {vol.TruthOf(film.Id)[0].Lcn}");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public void One_optimize_puts_all_old_large_files_at_the_end(int seed)
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 400_000, Files = 3000, Seed = seed, Fill = 0.7, Root = @"T:\" });
        var s = new AppSettings { LargeFileMb = 2, ColdDays = 30, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = false };
        var (model, engine) = EngineTests.Prepare(vol, s);
        engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // ein zweiter Lauf (frisch analysiert wie in der App) findet keine große alte Datei mehr, die nach hinten müsste
        var again = Analyze(vol, s);
        var cold = again.Files.Where(f => f.Movable && Classifier.IsCold(f, s)).ToDictionary(f => f.Id, f => f.FirstLcn);
        Assert.NotEmpty(cold);
        Engine(vol, again, s).Run(JobKind.Optimize, CancellationToken.None);
        int moved = cold.Count(c => vol.TruthOf(c.Key)[0].Lcn != c.Value);
        Assert.True(moved == 0, $"{moved} von {cold.Count} großen alten Dateien erst im zweiten Lauf verschoben");
    }

    [Fact]
    public void Defragment_puts_a_split_old_large_file_straight_at_the_end()
    {
        var vol = Small();
        var ids = new Ids();
        // zweigeteilter alter Film vorn, hinter dem ersten Stück wäre Platz zum Zusammenfügen am Ort
        var film = ids.Item("film.mkv", 400, modified: new DateTime(2000, 1, 1));
        vol.AddFile(film, [new Extent(0, 1000, 200), new Extent(200, 3000, 200)]);
        vol.AddFile(ids.Item("n.dat", 2000), [new Extent(0, 4000, 2000)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, ColdToEnd());
        engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // gleich ans Ende statt vorn zusammengefügt (Optimieren schriebe ihn sonst noch einmal ganz)
        Assert.Single(vol.TruthOf(film.Id));
        Assert.True(vol.TruthOf(film.Id)[0].Lcn >= 9000, $"Film bei {vol.TruthOf(film.Id)[0].Lcn}");
    }

    [Fact]
    public void A_small_gap_with_nothing_to_fill_it_does_not_rewrite_the_files_behind_it()
    {
        var vol = Small(200_000);
        var ids = new Ids();
        var rng = new Random(1);
        // vorn eine gelöschte Kleinigkeit (100 Cluster), dahinter nur Dateien mit 1000 bis 2000 Clustern
        long lcn = 100;
        while (lcn < 80_000)
        {
            long c = 1000 + rng.Next(1000);
            vol.AddFile(ids.Item($"f{lcn}.dat", c), [new Extent(0, lcn, c)]);
            lcn += c;
        }
        vol.FinishSetup();
        var s = new AppSettings { LargeFileMb = 1024, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = false };
        var (model, engine) = EngineTests.Prepare(vol, s);
        engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // die Restlücke wanderte sonst Datei für Datei nach hinten, jede einmal hin und einmal zurück (rund 38 000 Cluster)
        Assert.True(vol.ClustersMoved <= 2 * 4096 + 2000, $"{vol.ClustersMoved} Cluster für eine Lücke von 100");
    }

    [Fact]
    public void Old_large_files_stay_at_the_end_when_they_cross_sixty_percent()
    {
        var vol = Small(100_000);
        var ids = new Ids();
        var old = new DateTime(2000, 1, 1);
        var ordinary = new List<FileItem>();
        long lcn = 0;
        for (int i = 0; i < 30; i++) { var f = ids.Item($"n{i}.dat", 1000); vol.AddFile(f, [new Extent(0, lcn, 1000)]); ordinary.Add(f); lcn += 1000; }
        var films = new List<FileItem>();
        for (int i = 0; i < 40; i++) { var f = ids.Item($"film{i}.mkv", 1000, old); vol.AddFile(f, [new Extent(0, lcn + 200, 1000)]); films.Add(f); lcn += 1100; }
        vol.FinishSetup();
        var s = ColdToEnd();
        // 40 000 von 70 000 Clustern (57 %): die Filme kommen ans Ende
        var (model, engine) = EngineTests.Prepare(vol, s);
        engine.Run(JobKind.Optimize, CancellationToken.None);
        Assert.All(films, f => Assert.True(vol.TruthOf(f.Id)[0].Lcn >= 50_000));
        // vier gewöhnliche gelöscht: 40 000 von 66 000 (60,6 %), die Filme bleiben jetzt, wo sie sind
        for (int i = 0; i < 4; i++) vol.RemoveFile(ordinary[i].Id);
        vol.FinishSetup();
        long before = vol.ClustersMoved;
        var again = Analyze(vol, s);
        Engine(vol, again, s).Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, again);
        int front = films.Count(f => vol.TruthOf(f.Id)[0].Lcn < 50_000);
        Assert.True(front == 0, $"{front} Filme als Füllung nach vorn geholt ({vol.ClustersMoved - before} Cluster)");
    }

    [Fact]
    public void A_large_file_at_the_end_that_was_changed_once_stays_there()
    {
        var vol = Small(100_000);
        var ids = new Ids();
        for (int i = 0; i < 20; i++) vol.AddFile(ids.Item($"n{i}.dat", 1000), [new Extent(0, i * 1000L, 1000)]);
        var vm = ids.Item("vm.vhdx", 20_000, modified: new DateTime(2000, 1, 1));
        vol.AddFile(vm, [new Extent(0, 79_000, 20_000)]);
        vol.AddFile(ids.Item("film.mkv", 5_000, modified: new DateTime(2000, 1, 1)), [new Extent(0, 74_000, 5_000)]);
        vol.FinishSetup();
        var s = new AppSettings { LargeFileMb = 8, ColdDays = 30, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = false };
        // VM einmal gestartet: nicht mehr alt, liegt aber hinter allen kleinen Dateien
        vm.Modified = DateTime.Now;
        var (model, engine) = EngineTests.Prepare(vol, s);
        engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(79_000, vol.TruthOf(vm.Id)[0].Lcn);
    }

    [Fact]
    public void A_drive_made_mostly_of_old_large_files_keeps_them_where_they_are()
    {
        var vol = Small(100_000);
        var ids = new Ids();
        for (int i = 0; i < 10; i++) vol.AddFile(ids.Item($"n{i}.dat", 1000), [new Extent(0, i * 1000L, 1000)]);
        // 40 000 von 50 000 Clustern sind alte Filme (80 %), mit Lücken dazwischen
        var films = new List<FileItem>();
        for (int i = 0; i < 40; i++)
        {
            var f = ids.Item($"film{i}.mkv", 1000, new DateTime(2000, 1, 1));
            vol.AddFile(f, [new Extent(0, 20_000 + i * 1100L, 1000)]);
            films.Add(f);
        }
        vol.FinishSetup();
        var where = films.ToDictionary(f => f.Id, f => vol.TruthOf(f.Id)[0].Lcn);
        var (model, engine) = EngineTests.Prepare(vol, ColdToEnd());
        engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // nichts umschichten: weder ans Ende noch als Füllung nach vorn
        int moved = films.Count(f => vol.TruthOf(f.Id)[0].Lcn != where[f.Id]);
        Assert.True(moved == 0, $"{moved} Filme verschoben");
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(5, true)]
    [InlineData(11, false)]
    public void A_second_optimize_on_an_unchanged_drive_moves_nothing(int seed, bool bootFront)
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 400_000, Files = 3000, Seed = seed, Fill = 0.7, Root = @"T:\" });
        var s = new AppSettings { LargeFileMb = 2, ColdDays = 30, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = bootFront };
        var (model, engine) = EngineTests.Prepare(vol, s);
        engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        long before = vol.ClustersMoved;
        // wie in der App frisch analysiert: jede Regel, die Dateien hin und her schiebt, zeigt sich hier
        var again = Analyze(vol, s);
        Engine(vol, again, s).Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, again);
        Assert.Equal(0, vol.ClustersMoved - before);
    }

    // Regeln gegen Hin-und-her-Schieben: jede schlägt hier an, wenn sie wegfällt

    [Fact]
    public void Closing_gaps_alone_leaves_boot_files_in_the_front_zone()
    {
        var vol = Small();
        var ids = new Ids();
        var b = ids.Item("b.pf", 500);
        vol.AddFile(b, [new Extent(0, 10, 500)]);
        vol.AddFile(ids.Item("o1.dat", 2000), [new Extent(0, 510, 2000)]);
        vol.AddFile(ids.Item("o2.dat", 2000), [new Extent(0, 2510, 2000)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, new AppSettings { HddBootFilesFront = true, HddLargeToEnd = false, HddConsolidate = true });
        model.Files.First(f => f.Id == b.Id).Flags |= FileFlags.Boot;
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // eine Startdatei in der vorderen Zone weicht einer kleinen Lücke nicht nach hinten aus (Optimieren holte sie zurück)
        Assert.Equal(10, vol.TruthOf(b.Id)[0].Lcn);
    }

    [Fact]
    public void A_boot_file_outside_the_front_zone_moves_only_for_a_clear_gain()
    {
        var vol = Small(100_000);
        var ids = new Ids();
        for (int i = 0; i < 58; i++) vol.AddFile(ids.Item($"o{i}.dat", 1000), [new Extent(0, i * 1000L, 1000)]);
        vol.AddFile(ids.Item("x.dat", 1800), [new Extent(0, 58_200, 1800)]);
        var h = ids.Item("h.pf", 100);
        vol.AddFile(h, [new Extent(0, 60_000, 100)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, new AppSettings { HddBootFilesFront = true, HddLargeToEnd = false, HddConsolidate = false });
        model.Files.First(f => f.Id == h.Id).Flags |= FileFlags.Boot;
        engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // nur 2000 Cluster weiter vorn frei: kein Gewinn, sonst kröche die Datei je Lauf ein Stück
        Assert.Equal(60_000, vol.TruthOf(h.Id)[0].Lcn);
    }

    [Fact]
    public void Closing_gaps_alone_does_not_push_ordinary_files_into_the_area_for_old_large_ones()
    {
        var vol = Small();
        var ids = new Ids();
        var o1 = ids.Item("o1.dat", 1000);
        vol.AddFile(o1, [new Extent(0, 10, 1000)]);
        vol.AddFile(ids.Item("p.dat", 1010), [new Extent(0, 1010, 1010)]);
        vol.AddFile(ids.Item("film.mkv", 2000, modified: new DateTime(2000, 1, 1)), [new Extent(0, 3000, 2000)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, ColdToEnd());
        // Bereich für große alte Dateien: ab 10 000 - 2000 - 50
        var places = new List<long>();
        engine.AfterEachMove = f => { if (f.Id != model.Files.First(x => x.Name == "film.mkv").Id) places.Add(f.FirstLcn); };
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.All(places, l => Assert.True(l < 7950, $"gewöhnliche Datei nach {l}"));
    }

    [Theory]
    [InlineData(512, true)]
    [InlineData(10, false)]
    public void Old_large_files_make_room_up_to_the_set_maximum(int maxMb, bool moved)
    {
        var vol = Small(20_000);
        var ids = new Ids();
        // 5000 Cluster = 20 MB: mehr als die 16 MB, die eine gewöhnliche Datei für eine kleine Lücke ausweichen darf
        var film = ids.Item("film.mkv", 5000, modified: new DateTime(2000, 1, 1));
        vol.AddFile(film, [new Extent(0, 10, 5000)]);
        vol.AddFile(ids.Item("n.dat", 8000), [new Extent(0, 5010, 8000)]);
        vol.FinishSetup();
        var s = ColdToEnd();
        s.ConsolidateMoveMaxMb = maxMb;
        var (model, engine) = EngineTests.Prepare(vol, s);
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Equal(moved, vol.TruthOf(film.Id)[0].Lcn >= 14_900);
        if (!moved) Assert.Equal(10, vol.TruthOf(film.Id)[0].Lcn);
    }

    [Fact]
    public void Closing_gaps_tries_the_next_file_when_one_is_locked()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("f1.dat", 4900), [new Extent(0, 100, 4900)]);
        vol.AddFile(ids.Item("a.dat", 100), [new Extent(0, 5000, 100)], locked: true);
        vol.AddFile(ids.Item("f2.dat", 900), [new Extent(0, 5100, 900)]);
        var b = ids.Item("b.dat", 90);
        vol.AddFile(b, [new Extent(0, 6000, 90)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, new AppSettings { HddBootFilesFront = false, HddLargeToEnd = false, HddConsolidate = true });
        engine.Run(JobKind.Consolidate, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // die passendste (a) ist gesperrt: die nächste füllt die Lücke trotzdem
        Assert.Equal(0, vol.TruthOf(b.Id)[0].Lcn);
    }

    [Fact]
    public void A_split_old_large_file_in_the_back_area_is_joined_there()
    {
        var vol = Small();
        var ids = new Ids();
        vol.AddFile(ids.Item("o.dat", 2000), [new Extent(0, 0, 2000)]);
        vol.AddFile(ids.Item("c2.mkv", 3000, modified: new DateTime(2000, 1, 1)), [new Extent(0, 3000, 3000)]);
        var film = ids.Item("film.mkv", 300, modified: new DateTime(2000, 1, 1));
        vol.AddFile(film, [new Extent(0, 8000, 150), new Extent(150, 9000, 150)]);
        // Wände um beide Stücke: am Ort lässt sie sich nicht zusammenfügen
        vol.AddFile(ids.Item("y.dat", 150), [new Extent(0, 7850, 150)]);
        vol.AddFile(ids.Item("x.dat", 150), [new Extent(0, 8150, 150)]);
        vol.AddFile(ids.Item("z.dat", 150), [new Extent(0, 8850, 150)]);
        vol.AddFile(ids.Item("w.dat", 150), [new Extent(0, 9150, 150)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol, ColdToEnd());
        engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // am Stück im Bereich am Ende, nicht vorn (Optimieren schöbe sie sonst wieder zurück)
        Assert.Single(vol.TruthOf(film.Id));
        Assert.True(vol.TruthOf(film.Id)[0].Lcn >= 6650, $"Film bei {vol.TruthOf(film.Id)[0].Lcn}");
    }

    [Fact]
    public void A_file_laid_in_few_pieces_is_not_laid_again_in_the_final_pass()
    {
        var sim = Small();
        var ids = new Ids();
        var f = ids.Item("big.dat", 1000);
        var pieces = new List<Extent>();
        for (int i = 0; i < 10; i++)
        {
            pieces.Add(new Extent(i * 100L, i * 200L, 100));
            sim.AddFile(ids.Item($"x{i}.dat", 100), [new Extent(0, i * 200L + 100, 100)]);
        }
        sim.AddFile(f, pieces.ToArray());
        // keine Lücke fasst sie ganz, sechs Lücken zu 400: in wenigen Stücken
        sim.AddFile(ids.Item("w.dat", 500), [new Extent(0, 2000, 500)]);
        for (int i = 0; i < 6; i++) sim.AddFile(ids.Item($"w{i}.dat", 100), [new Extent(0, 2900 + i * 500L, 100)]);
        sim.AddFile(ids.Item("tail.dat", 4500), [new Extent(0, 5500, 4500)]);
        sim.FinishSetup();
        var probe = new Probe(sim);
        var s = new AppSettings { HddBootFilesFront = false, HddLargeToEnd = false, HddConsolidate = false };
        var model = Analyze(probe, s);
        var r = Engine(probe, model, s).Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(sim, model);
        Assert.True(sim.TruthOf(f.Id).Length < 10);
        Assert.Equal(1000, probe.Moved.GetValueOrDefault(f.Id));
        // gilt als erledigt, nicht als „übersprungen, keine Lücke“
        Assert.Equal(0, r.FilesSkipped);
    }

    /// <summary>800-MB-VM-Datei mit 1 MB Anhang woanders, hinter beiden Stücken liegt etwas (am Ort geht es nicht).</summary>
    private static (SimVolume Vol, FileItem Vm) GrownVm()
    {
        var vol = new SimVolume(new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 800_000, TotalBytes = 800_000 * 4096L, Media = MediaKind.Hdd });
        ulong id = 100;
        FileItem Item(string name, long clusters, int ageDays) => new() { Id = id++, ParentId = 5, Name = name, Size = clusters * 4096, Modified = DateTime.Now.AddDays(-ageDays) };
        for (int i = 0; i < 200; i++) vol.AddFile(Item($"f{i}", 100, 400), [new Extent(0, i * 100L, 100)]);
        var vm = Item("disk.vhdx", 200_256, 1);
        vol.AddFile(vm, [new Extent(0, 20_000, 200_000), new Extent(200_000, 300_000, 256)]);
        vol.AddFile(Item("after", 100, 400), [new Extent(0, 220_000, 100)]);
        vol.AddFile(Item("after2", 100, 400), [new Extent(0, 300_256, 100)]);
        vol.FinishSetup();
        return (vol, vm);
    }

    [Theory]
    [InlineData(JobKind.Defragment)]
    [InlineData(JobKind.Optimize)]
    public void A_grown_vm_file_is_not_rewritten_whole_for_a_small_remainder(JobKind job)
    {
        var (vol, vm) = GrownVm();
        var s = new AppSettings { LargeFileMb = 100, ColdDays = 30, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = false };
        var (model, engine) = EngineTests.Prepare(vol, s);
        // zählt mit 1 MB, nicht mit 800 MB (löste sonst die Pflege aus)
        Assert.True(model.ComputeStats().Fragmentation < 0.01, $"{model.ComputeStats().Fragmentation:P1}");
        var r = engine.Run(job, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.True(r.BytesMoved < 10L << 20, $"{r.BytesMoved >> 20} MB verschoben");
        Assert.Equal(20_000, vol.TruthOf(vm.Id)[0].Lcn);
        Assert.Contains(r.Notes, n => n.Contains("1 große Datei") || n.Contains("1 large file"));
    }

    [Fact]
    public void A_chosen_large_file_is_still_joined_whole()
    {
        var (vol, vm) = GrownVm();
        var (model, engine) = EngineTests.Prepare(vol);
        engine.Only = f => f.Id == vm.Id;
        engine.Run(JobKind.Files, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        Assert.Single(vol.TruthOf(vm.Id));
    }

    [Fact]
    public void Progress_follows_the_written_data_when_large_files_go_to_the_end_twice()
    {
        // hinten liegen anfangs gewöhnliche Dateien: ein Teil der großen alten kommt erst nach „Lücken schließen“ dorthin
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 400_000, Files = 2500, Seed = 11, Fill = 0.8, LargeShare = 0.02 });
        var s = new AppSettings { LargeFileMb = 20, ColdDays = 30, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = true };
        var (model, engine) = EngineTests.Prepare(vol, s);
        var seen = new List<(double Overall, long Bytes)>();
        engine.AfterEachMove = _ => seen.Add((engine.Status.Overall, engine.Status.BytesMoved));
        var r = engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        for (int i = 1; i < seen.Count; i++) Assert.True(seen[i].Overall >= seen[i - 1].Overall - 1e-9, "Fortschritt lief zurück");
        // der Balken eilt den geschriebenen Daten nicht voraus (große alte Dateien, die hinten nie Platz finden, schreibt Gimbo seit
        // dem Ausweichen gleich ans Ende nicht mehr zweimal: dann bleibt der zweite Durchgang leer und der Balken springt am Ende)
        foreach (var (overall, bytes) in seen)
            Assert.True((double)bytes / r.BytesMoved >= overall - 0.1, $"bei {overall:P0} erst {100.0 * bytes / r.BytesMoved:F0} % geschrieben");
    }

    private static SimVolume Hdd(long total = 800_000) =>
        new(new VolumeInfo { Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = total, TotalBytes = total * 4096L, Media = MediaKind.Hdd });

    [Fact]
    public void A_vm_with_a_large_scattered_rest_is_joined_once_and_night_maintenance_settles()
    {
        // 200 000 Cluster am Stück, Rest 20 × 1000 Cluster (78 MB, mehr als 64 MB) verstreut, dahinter jeweils belegt
        var vol = Hdd();
        ulong id = 100;
        FileItem Item(string name, long clusters, int ageDays) => new() { Id = id++, ParentId = 5, Name = name, Size = clusters * 4096, Modified = DateTime.Now.AddDays(-ageDays) };
        for (int i = 0; i < 200; i++) vol.AddFile(Item($"f{i}", 100, 400), [new Extent(0, i * 100L, 100)]);
        var ext = new List<Extent> { new(0, 20_000, 200_000) };
        long vcn = 200_000;
        for (int k = 0; k < 20; k++)
        {
            long at = 300_000 + k * 2_000;
            ext.Add(new Extent(vcn, at, 1_000));
            vcn += 1_000;
            vol.AddFile(Item($"after{k}", 100, 400), [new Extent(0, at + 1_000, 100)]);
        }
        var vm = Item("disk.vhdx", vcn, 1);
        vol.AddFile(vm, ext.ToArray());
        vol.AddFile(Item("behind", 100, 400), [new Extent(0, 220_000, 100)]);
        vol.FinishSetup();
        var s = new AppSettings { LargeFileMb = 100, ColdDays = 30, HddLargeToEnd = true, HddConsolidate = true, HddBootFilesFront = false };
        var (model, engine) = EngineTests.Prepare(vol, s);
        engine.Run(JobKind.Optimize, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        var st = model.ComputeStats();
        Assert.True(st.ActionableFragmentation < 0.03, $"behebbar {st.ActionableFragmentation:P2}");
        Assert.NotEqual(JobKind.Optimize, GimboDefragger.Core.Automation.AutoPlan.Choose(model.Info, st, s));
    }

    [Fact]
    public void A_file_in_big_pieces_only_is_left_and_not_counted()
    {
        var vol = Hdd();
        ulong id = 100;
        FileItem Item(string name, long clusters) => new() { Id = id++, ParentId = 5, Name = name, Size = clusters * 4096, Modified = DateTime.Now.AddDays(-400) };
        for (int i = 0; i < 200; i++) vol.AddFile(Item($"f{i}", 100), [new Extent(0, i * 100L, 100)]);
        var big = Item("video.mkv", 200_000);
        vol.AddFile(big, [new Extent(0, 20_000, 100_000), new Extent(100_000, 300_000, 100_000)]);
        vol.AddFile(Item("a", 100), [new Extent(0, 120_000, 100)]);
        vol.AddFile(Item("b", 100), [new Extent(0, 400_000, 100)]);
        vol.FinishSetup();
        var s = new AppSettings { LargeFileMb = 10_000, HddLargeToEnd = false, HddConsolidate = false, HddBootFilesFront = false };
        var (model, engine) = EngineTests.Prepare(vol, s);
        var est = ShadowCopies.Estimate(model, s, JobKind.Defragment);
        var r = engine.Run(JobKind.Defragment, CancellationToken.None);
        EngineTests.AssertConsistent(vol, model);
        // 2 × 390 MB: ganz neu schreiben brächte nichts, die Schätzung für Wiederherstellungspunkte zählt sie auch nicht
        Assert.True(r.BytesMoved < 1L << 20, $"{r.BytesMoved >> 20} MB geschrieben");
        Assert.True(est.Bytes < 1L << 20, $"Schätzung {est.Bytes >> 20} MB");
    }

    [Fact]
    public void The_grown_vm_is_not_counted_in_the_restore_point_estimate()
    {
        var (vol, _) = GrownVm();
        var (model, engine) = EngineTests.Prepare(vol, new AppSettings());
        var est = ShadowCopies.Estimate(model, new AppSettings(), JobKind.Defragment);
        var r = engine.Run(JobKind.Defragment, CancellationToken.None);
        Assert.True(est.Bytes < 10L << 20 && r.BytesMoved < 10L << 20, $"Schätzung {est.Bytes >> 20} MB, geschrieben {r.BytesMoved >> 20} MB");
    }

    [Fact]
    public void Space_taken_after_the_analysis_does_not_make_every_following_file_fail()
    {
        var vol = new SimVolume(new VolumeInfo { Root = @"X:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 100_000, TotalBytes = 100_000 * 4096L, Media = MediaKind.Hdd })
        { CheckpointEvery = 0 };
        vol.Reserve(0, 16);
        ulong id = 100;
        long at = 16;
        var files = new List<FileItem>();
        FileItem Tiny(string name) => new() { Id = id++, ParentId = 5, Name = name, Size = 4096, Modified = DateTime.Now.AddDays(-400) };
        for (int i = 0; i < 40; i++)
        {
            var f = new FileItem { Id = id++, ParentId = 5, Name = $"spiel{i}.pak", Size = 100 * 4096, Modified = DateTime.Now.AddDays(-400) };
            // zwei Stücke, ringsum belegt: am Ort zusammenfügen geht nicht
            vol.AddFile(Tiny($"n{i}a"), [new Extent(0, at, 1)]);
            vol.AddFile(f, [new Extent(0, at + 1, 50), new Extent(50, at + 52, 50)]);
            vol.AddFile(Tiny($"n{i}b"), [new Extent(0, at + 51, 1)]);
            vol.AddFile(Tiny($"n{i}c"), [new Extent(0, at + 102, 1)]);
            files.Add(f);
            at += 103;
        }
        vol.FinishSetup();
        var s = new AppSettings { HddLargeToEnd = false, HddConsolidate = false, HddBootFilesFront = false };
        var (model, engine) = EngineTests.Prepare(vol, s);
        // nach der Analyse schreibt ein anderes Programm 20 000 Cluster direkt hinter die Dateien
        vol.AddFile(new FileItem { Id = 999_999, ParentId = 5, Name = "neues Spiel.pak", Size = 20_000 * 4096 }, [new Extent(0, at, 20_000)]);
        engine.Run(JobKind.Defragment, CancellationToken.None);
        Assert.Null(vol.Verify());
        int joined = files.Count(f => vol.TruthOf(f.Id).Length == 1);
        Assert.True(joined >= 38, $"zusammengefügt {joined}/40");
    }
}
