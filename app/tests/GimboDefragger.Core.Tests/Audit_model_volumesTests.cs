using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Modell und Laufwerkszugriff: Belegung, Karte, Kennzahlen, MFT, Einlesen über Ordner.</summary>
public class Audit_model_volumesTests
{
    private static VolumeInfo Info(long clusters = 10_000, string fs = "NTFS", long zoneStart = -1, long zoneEnd = -1) => new()
    {
        Root = @"T:\", FileSystem = fs, ClusterSize = 4096, TotalClusters = clusters, TotalBytes = clusters * 4096L,
        Media = MediaKind.Hdd, MftZoneStart = zoneStart, MftZoneEnd = zoneEnd,
    };

    private static FileItem Item(ulong id, string name, params Extent[] extents)
    {
        var f = new FileItem { Id = id, ParentId = VolumeModel.RootIndex, Name = name, Modified = DateTime.Now, Extents = extents };
        f.Update();
        return f;
    }

    [Fact]
    public void Free_cluster_counter_matches_a_full_count_after_random_changes()
    {
        var rng = new Random(3);
        var b = new ClusterBitmap(10_007);
        Assert.Equal(10_007, b.FreeClusters);
        for (int i = 0; i < 3000; i++)
        {
            long lcn = rng.Next(10_007), len = 1 + rng.Next(300);
            b.Set(lcn, Math.Min(len, 10_007 - lcn), rng.Next(2) == 0);
            if (i % 100 == 0) Assert.Equal(b.Length - b.CountUsed(0, b.Length), b.FreeClusters);
        }
        Assert.Equal(b.Length - b.CountUsed(0, b.Length), b.FreeClusters);
        var c = b.Clone();
        Assert.Equal(b.FreeClusters, c.FreeClusters);
    }

    [Fact]
    public void Runs_split_a_range_into_free_and_used_parts()
    {
        var b = new ClusterBitmap(1000);
        b.Set(100, 50, true);
        b.Set(300, 10, true);
        var runs = b.Runs(80, 240).ToList();
        Assert.Equal([(new LcnRange(80, 20), false), (new LcnRange(100, 50), true), (new LcnRange(150, 150), false), (new LcnRange(300, 10), true), (new LcnRange(310, 10), false)], runs);
    }

    [Fact]
    public void Free_space_fragmentation_ignores_the_mft_reserve()
    {
        // 200 frei, davon 110 in der MFT-Reserve; der nutzbare Rest (90) liegt in einem Stück
        var info = Info(1000, zoneStart: 500, zoneEnd: 610);
        var bm = new ClusterBitmap(1000);
        bm.Set(0, 1000, true);
        bm.Set(500, 110, false);
        bm.Set(700, 90, false);
        var m = new VolumeModel(info, bm, [], new LcnRange(500, 110));
        var st = m.ComputeStats();
        Assert.Equal(200, st.FreeClusters);
        Assert.Equal(90, st.FreeUsable);
        Assert.Equal(0, st.FreeSpaceFragmentation, 6);

        // alte Werte ohne FreeUsable: nie außerhalb 0…1
        Assert.InRange(new VolumeStats { FreeClusters = 10, LargestGap = 20 }.FreeSpaceFragmentation, 0, 1);
    }

    [Fact]
    public void Actionable_fragmentation_leaves_out_files_that_cannot_be_moved()
    {
        var excluded = Item(100, "vm.vhdx", new Extent(0, 100, 50), new Extent(50, 300, 50));
        excluded.Flags |= FileFlags.Excluded;
        var normal = Item(101, "a.bin", new Extent(0, 500, 100));
        var frag = Item(102, "b.bin", new Extent(0, 700, 25), new Extent(25, 800, 25));
        var m = new VolumeModel(Info(1000), new ClusterBitmap(1000), [excluded, normal, frag], default);
        var st = m.ComputeStats();
        Assert.Equal(150, st.FragmentedClusters);
        Assert.Equal(50, st.MovableFragmentedClusters);
        Assert.Equal(150.0 / 250, st.Fragmentation, 6);
        Assert.Equal(50.0 / 250, st.ActionableFragmentation, 6);
        // Werte ohne Angabe (z. B. von der Windows-Laufwerksoptimierung): wie Fragmentation
        Assert.Equal(0.5, new VolumeStats { FragmentedClusters = 50, FileClusters = 100 }.ActionableFragmentation, 6);
    }

    private static VolumeModel ModelWith(params FileItem[] files)
    {
        var bm = new ClusterBitmap(10_000);
        bm.Set(0, 16, true);
        foreach (var f in files)
            foreach (var e in f.Extents) bm.Set(e.Lcn, e.Length, true);
        var m = new VolumeModel(Info(), bm, files.ToList(), default);
        m.BuildMap(100);
        return m;
    }

    private static long MapFree(VolumeModel m) => m.Map!.Totals()[(int)ClusterKind.Free];

    [Fact]
    public void Mark_foreign_books_only_the_parts_that_were_free()
    {
        var a = Item(100, "a.bin", new Extent(0, 1000, 100));
        var m = ModelWith(a);
        long freeBefore = m.Bitmap.FreeClusters;
        // Bereich 950…1150: 50 frei, 100 von a belegt, 50 frei
        lock (m.Sync) m.MarkForeign(new LcnRange(950, 200));
        Assert.Equal(freeBefore - 100, m.Bitmap.FreeClusters);
        Assert.Equal(m.Bitmap.FreeClusters, MapFree(m));
        Assert.Equal(m.TotalClusters, m.Map!.Totals().Sum());
        Assert.True(m.Map.Totals().SequenceEqual(ClusterMap.Build(m, m.Map.Cells).Totals()));
    }

    [Fact]
    public void Taking_over_clusters_of_another_file_does_not_shrink_free_space_in_the_map()
    {
        // B wurde von außen gelöscht, A liegt jetzt (laut Wirklichkeit) in B's Clustern; das Modell kennt B noch
        var a = Item(100, "a.bin", new Extent(0, 3000, 50));
        var b = Item(101, "b.bin", new Extent(0, 1000, 50));
        var m = ModelWith(a, b);
        long free = MapFree(m);
        lock (m.Sync) m.ApplyNewLayout(a, [new Extent(0, 1000, 50)], a.Kind);
        // A's alte Cluster sind frei geworden, B's Cluster waren schon belegt: Frei wächst um 50, sinkt aber nicht
        Assert.Equal(free + 50, MapFree(m));
        Assert.Equal(m.Bitmap.FreeClusters, MapFree(m));
        Assert.Equal(m.TotalClusters, m.Map!.Totals().Sum());
    }

    [Fact]
    public void Move_errors_are_mapped_like_windows()
    {
        const int denied = 5, other = 1117;
        // ohne Belegungs-Abfrage bzw. bei frei gemeldetem Ziel bleibt der Grund offen: die Engine entscheidet (frisch frei oder gesperrt)
        Assert.Equal(MoveResult.Refused, WindowsVolume.MapMoveError(denied, true, () => throw new InvalidOperationException()));
        Assert.Equal(MoveResult.Failed, WindowsVolume.MapMoveError(other, true, () => true));
        Assert.Equal(MoveResult.TargetBusy, WindowsVolume.MapMoveError(denied, false, () => false));
        Assert.Equal(MoveResult.Refused, WindowsVolume.MapMoveError(denied, false, () => true));
        Assert.Equal(MoveResult.Failed, WindowsVolume.MapMoveError(other, false, () => true));
    }

    private static SimVolume SmallSim()
    {
        var vol = new SimVolume(Info()) { CheckpointEvery = 3 };
        vol.Reserve(0, 16);
        vol.AddFile(new FileItem { Id = 100, ParentId = VolumeModel.RootIndex, Name = "a.bin" }, [new Extent(0, 1000, 10)]);
        vol.AddFile(new FileItem { Id = 101, ParentId = VolumeModel.RootIndex, Name = "b.bin" }, [new Extent(0, 2000, 10)]);
        vol.FinishSetup();
        return vol;
    }

    [Fact]
    public void Used_in_reports_only_the_used_parts()
    {
        var vol = SmallSim();
        Assert.Equal([new LcnRange(1000, 10)], vol.UsedIn(990, 30));
        Assert.Empty(vol.UsedIn(1100, 50)!);
        Assert.Null(vol.UsedIn(9990, 20));
    }

    [Fact]
    public void Freshly_freed_target_is_refused_like_ntfs_in_windows_mode()
    {
        var vol = SmallSim();
        var a = new FileItem { Id = 100, Name = "a.bin" };
        var b = new FileItem { Id = 101, Name = "b.bin" };
        Assert.Equal(MoveResult.Ok, vol.Move(a, 0, 5000, 10));
        Assert.Equal(MoveResult.TargetBusy, vol.Move(b, 0, 1000, 10));
        vol.WindowsErrors = true;
        // Ziel laut Belegung frei, NTFS verweigert trotzdem (wie beim echten Laufwerk): kein „gesperrt“, die Engine wartet bis nach dem Prüfpunkt
        Assert.True(vol.IsFreeNow(1000, 10));
        Assert.Equal(MoveResult.Refused, vol.Move(b, 0, 1000, 10));
        Assert.Equal(MoveResult.Ok, vol.Move(b, 0, 1000, 10));
    }

    [Fact]
    public void Lost_drive_ends_the_run_with_an_error_instead_of_skipping_every_file()
    {
        var vol = SimDemo.Create(new SimDemo.Options { TotalClusters = 200_000, Files = 800, Seed = 5, Fill = 0.6 });
        var s = new AppSettings();
        var model = Analyzer.Analyze(vol, s, null, CancellationToken.None);
        model.BuildMap(500);
        var engine = new DefragEngine(vol, model, s) { BusyWait = TimeSpan.Zero, ChunkClusters = 1000 };
        int moves = 0;
        vol.BeforeMove = v => { if (++moves == 5) v.Gone = true; };
        Assert.Throws<VolumeLostException>(() => engine.Run(JobKind.Defragment, CancellationToken.None));
        Assert.Throws<VolumeLostException>(() => vol.QueryExtents(model.Files[0]));
        Assert.False(vol.IsAlive());
    }

    private static MftStream Data(long startVcn, long dataSize, params Extent[] runs) =>
        new() { Type = MftParser.AttrData, Name = "", StartVcn = startVcn, DataSize = dataSize, Runs = runs.ToList() };

    private static MftRecord Dir(long index, long parent, string name) =>
        new() { Index = index, Sequence = 1, IsDirectory = true, Name = name, NameSpace = 1, ParentRef = parent };

    private static MftRecord Rec(long index, long parent, string name, params MftStream[] streams)
    {
        var r = new MftRecord { Index = index, Sequence = 1, Name = name, NameSpace = 1, ParentRef = parent };
        r.Streams.AddRange(streams);
        return r;
    }

    private static VolumeModel Assemble(params MftRecord[] records)
    {
        var asm = new MftAssembler(Info());
        foreach (var r in records) asm.Add(r);
        return asm.Build(new ClusterBitmap(10_000), default);
    }

    [Fact]
    public void Files_and_folders_inside_the_mft_are_counted()
    {
        // kleine Dateien und Ordner liegen ganz in der MFT und bekommen keinen Eintrag; die Anzeige muss sie trotzdem zählen
        var m = Assemble(
            Dir(30, 5, "klein"),
            Rec(31, 30, "a.txt"),
            Rec(32, 30, "b.txt"),
            Rec(33, 30, "c.txt", Data(0, 4096, new Extent(0, 100, 1))),
            Rec(34, 5, "d.txt", Data(0, 0)));
        var s = m.ComputeStats();
        Assert.Equal(4, s.Files);
        Assert.Equal(1, s.Folders);
        Assert.Single(m.Files, f => !f.IsDirectory);
    }

    [Fact]
    public void Extension_records_are_merged_in_vcn_order_and_the_long_name_wins()
    {
        var baseRec = new MftRecord { Index = 100, Sequence = 2, Name = "LANGER~1.TXT", NameSpace = 2, ParentRef = 5, HasAttributeList = true };
        var ext1 = new MftRecord { Index = 101, IsExtension = true, BaseIndex = 100 };
        ext1.Streams.Add(Data(10, -1, new Extent(10, 500, 5)));
        var ext2 = new MftRecord { Index = 102, IsExtension = true, BaseIndex = 100, Name = "Langer Dateiname.txt", NameSpace = 1, ParentRef = 64 };
        ext2.Streams.Add(Data(0, 61_440, new Extent(0, 300, 10)));
        var m = Assemble(ext1, baseRec, ext2, Dir(64, 5, "Programme"));

        var f = Assert.Single(m.Files, x => !x.IsDirectory);
        Assert.Equal("Langer Dateiname.txt", f.Name);
        Assert.Equal(64UL, f.ParentId);
        Assert.Equal([new Extent(0, 300, 10), new Extent(10, 500, 5)], f.Extents);
        Assert.Equal(61_440, f.Size);
        Assert.Equal((2UL << 48) | 100, f.Id);
        Assert.Equal(@"T:\Programme\Langer Dateiname.txt", m.PathOf(f));
    }

    [Fact]
    public void Stale_extension_records_do_not_join_another_file()
    {
        // Platz 100 gehört jetzt einer Datei ohne Attributliste (Folge 5); ein alter Erweiterungsdatensatz verweist auf Folge 4
        var baseRec = new MftRecord { Index = 100, Sequence = 5, Name = "neu.bin", NameSpace = 1, ParentRef = 5 };
        baseRec.Streams.Add(Data(0, 4096, new Extent(0, 300, 1)));
        var stale = new MftRecord { Index = 101, IsExtension = true, BaseIndex = 100, BaseSeq = 4 };
        stale.Streams.Add(Data(1, -1, new Extent(1, 900, 7)));
        var f = Assert.Single(Assemble(stale, baseRec).Files, x => !x.IsDirectory);
        Assert.Equal([new Extent(0, 300, 1)], f.Extents);

        // mit Attributliste, aber andere Folgenummer: ebenso nicht
        baseRec.HasAttributeList = true;
        f = Assert.Single(Assemble(stale, baseRec).Files, x => !x.IsDirectory);
        Assert.Equal([new Extent(0, 300, 1)], f.Extents);

        // der veraltete steht vor dem gültigen (Folge 5): der gültige zählt trotzdem
        var valid = new MftRecord { Index = 102, IsExtension = true, BaseIndex = 100, BaseSeq = 5 };
        valid.Streams.Add(Data(1, -1, new Extent(1, 500, 4)));
        f = Assert.Single(Assemble(stale, valid, baseRec).Files, x => !x.IsDirectory);
        Assert.Equal([new Extent(0, 300, 1), new Extent(1, 500, 4)], f.Extents);
        // und umgekehrt
        f = Assert.Single(Assemble(valid, stale, baseRec).Files, x => !x.IsDirectory);
        Assert.Equal([new Extent(0, 300, 1), new Extent(1, 500, 4)], f.Extents);

        // passende Folgenummer, aber der Basisdatensatz hat keine Attributliste: gehört nicht dazu
        baseRec.HasAttributeList = false;
        f = Assert.Single(Assemble(valid, baseRec).Files, x => !x.IsDirectory);
        Assert.Equal([new Extent(0, 300, 1)], f.Extents);
    }

    [Fact]
    public void Damaged_run_lists_are_neither_holes_nor_moved()
    {
        // Offset -5 vom Start: negative Clusternummer ist kaputt, keine sparse-Lücke
        Assert.Empty(MftParser.DecodeRuns([0x11, 0x05, 0xFB, 0x00], 0));
        var rec = Rec(100, 5, "kaputt.bin", Data(0, 4096 * 20, new Extent(0, Info().TotalClusters - 5, 20)));
        Assert.True(Assert.Single(Assemble(rec).Files).Flags.HasFlag(FileFlags.Unmovable));
    }

    [Fact]
    public void Named_streams_go_to_other_extents()
    {
        var zone = new MftStream { Type = MftParser.AttrData, Name = "Zone.Identifier", StartVcn = 0, Runs = [new Extent(0, 2000, 1)] };
        var m = Assemble(Rec(100, 5, "a.exe", Data(0, 4096, new Extent(0, 1000, 1)), zone));
        var f = Assert.Single(m.Files);
        Assert.Equal([new Extent(0, 1000, 1)], f.Extents);
        Assert.Equal([new Extent(0, 2000, 1)], f.OtherExtents!);
    }

    [Fact]
    public void Everything_below_system_folders_stays_where_it_is()
    {
        var m = Assemble(
            Rec(40, 31, "tracking.log", Data(0, 4096, new Extent(0, 1000, 1))), // vor seinen Ordnern gelesen
            Rec(41, 11, "$UsnJrnl", Data(0, 4096, new Extent(0, 1001, 1))),
            Rec(42, 32, "brief.docx", Data(0, 4096, new Extent(0, 1002, 1))),
            Rec(43, 5, "pagefile.sys", Data(0, 4096, new Extent(0, 1003, 1))),
            Rec(44, 5, "ldlinux.sys", Data(0, 4096, new Extent(0, 1004, 1))),
            Dir(30, 5, "System Volume Information"),
            Dir(31, 30, "sub"),
            Dir(32, 5, "Users"));
        FileItem F(string name) => m.Files.Single(f => f.Name == name);
        Assert.True((F("tracking.log").Flags & FileFlags.Metafile) != 0);
        Assert.True((F("$UsnJrnl").Flags & FileFlags.Metafile) != 0);
        Assert.True((F("pagefile.sys").Flags & FileFlags.Metafile) != 0);
        Assert.True(F("brief.docx").Movable);
        Assert.False(F("ldlinux.sys").Movable);
        Assert.Equal(@"T:\System Volume Information\sub\tracking.log", m.PathOf(F("tracking.log")));
    }

    [Fact]
    public void Attribute_list_entries_are_read()
    {
        var v = new byte[64];
        void Entry(int at, uint type, long startVcn, long segment)
        {
            BitConverter.GetBytes(type).CopyTo(v, at);
            BitConverter.GetBytes((ushort)32).CopyTo(v, at + 4);
            BitConverter.GetBytes(startVcn).CopyTo(v, at + 8);
            BitConverter.GetBytes((ulong)segment | (3UL << 48)).CopyTo(v, at + 16);
        }
        Entry(0, MftParser.AttrData, 0, 100);
        Entry(32, MftParser.AttrData, 4096, 2345);
        var list = MftParser.ParseAttributeList(v);
        Assert.Equal([(MftParser.AttrData, 100L, 0L), (MftParser.AttrData, 2345L, 4096L)], list);
    }

    [Fact]
    public void Tree_scan_protects_system_folders_and_boot_loaders()
    {
        const FileAttributes hs = FileAttributes.Hidden | FileAttributes.System;
        // FAT: Dateien mit System-Attribut und Ordner bleiben liegen, normale Dateien nicht
        Assert.True((WindowsVolume.TreeFlags("ldlinux.sys", hs | FileAttributes.ReadOnly, false, true, false) & FileFlags.Unmovable) != 0);
        Assert.True((WindowsVolume.TreeFlags("boot.sys", FileAttributes.System, false, false, false) & FileFlags.Unmovable) != 0);
        Assert.True((WindowsVolume.TreeFlags("ldlinux.c32", FileAttributes.Archive, false, true, false) & FileFlags.Unmovable) != 0);
        Assert.Equal(FileFlags.None, WindowsVolume.TreeFlags("film.mkv", FileAttributes.Archive, false, false, false));
        Assert.True((WindowsVolume.TreeFlags("boot", FileAttributes.Directory, false, true, false) & FileFlags.Unmovable) != 0);
        // NTFS: System-Attribut allein hält nichts fest
        Assert.Equal(FileFlags.None, WindowsVolume.TreeFlags("desktop.ini", hs, true, false, false));
        // System Volume Information samt Inhalt gehört dem System
        Assert.True((WindowsVolume.TreeFlags("System Volume Information", FileAttributes.Directory | hs, false, true, true) & FileFlags.Metafile) != 0);
        Assert.True((WindowsVolume.TreeFlags("FVE2.{e40ad34d}", FileAttributes.Archive, false, false, true) & FileFlags.Metafile) != 0);
        Assert.True((WindowsVolume.TreeFlags("DumpStack.log.tmp", FileAttributes.Hidden, true, true, false) & FileFlags.Metafile) != 0);
        Assert.True(WindowsVolume.IsSystemDir("system volume information"));
        Assert.False(WindowsVolume.IsSystemDir("Users"));
    }

    [Fact]
    public void Subst_targets_are_recognised()
    {
        Assert.True(DriveProbe.IsSubstTarget(@"\??\C:\Projekte"));
        Assert.False(DriveProbe.IsSubstTarget(@"\Device\HarddiskVolume3"));
    }

    [Fact]
    public void Growth_text_does_not_play_down_deleted_restore_points()
    {
        var before = new ShadowInfo(3, 9_500L << 20, 10_000L << 20);
        var after = new ShadowInfo(2, 9_480L << 20, 10_000L << 20);
        var text = after.GrowthSince(before)!;
        Assert.DoesNotContain("kaum gewachsen", text);
        Assert.DoesNotContain("barely grew", text);
        Assert.True(text.Contains("gelöscht") || text.Contains("deleted"), text);

        var same = new ShadowInfo(3, 9_510L << 20, 10_000L << 20);
        var t2 = same.GrowthSince(before)!;
        Assert.True(t2.Contains("kaum gewachsen") || t2.Contains("barely grew"), t2);
    }

    [Fact]
    public void Growth_estimate_counts_what_the_job_really_moves()
    {
        // vorne eine Lücke (1000…1099), dahinter eine unfragmentierte und eine zersplitterte Datei, ganz vorn eine Startdatei
        var boot = Item(100, "boot.dll", new Extent(0, 100, 20));
        boot.Flags |= FileFlags.Boot;
        var whole = Item(101, "ganz.bin", new Extent(0, 2000, 300));
        var frag = Item(102, "zersplittert.bin", new Extent(0, 3000, 50), new Extent(50, 4000, 50));
        var bm = new ClusterBitmap(10_000);
        bm.Set(0, 1000, true);
        bm.Set(1100, 8900, true);
        bm.Set(5000, 5000, false);
        var m = new VolumeModel(Info(), bm, [boot, whole, frag], default);
        var s = new AppSettings();

        var c = ShadowCopies.Estimate(m, s, JobKind.Consolidate);
        Assert.Equal(GrowthBound.About, c.Bound); // ausgelagerte Dateien werden zweimal geschrieben: keine Obergrenze
        Assert.Equal(300 * 4096L, c.Bytes);

        var b = ShadowCopies.Estimate(m, s, JobKind.BootOptimize);
        Assert.Equal(GrowthBound.AtMost, b.Bound);
        Assert.Equal(20 * 4096L, b.Bytes);

        var d = ShadowCopies.Estimate(m, s, JobKind.Defragment);
        Assert.Equal(GrowthBound.About, d.Bound);
        Assert.Equal(100 * 4096L, d.Bytes);
        Assert.NotEqual(GrowthBound.AtLeast, ShadowCopies.Estimate(m, s, JobKind.Consolidate).Bound);
    }
}
