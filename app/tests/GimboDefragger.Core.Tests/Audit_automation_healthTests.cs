using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Tests;

/// <summary>Automatik und Gesundheit, ohne echte Laufwerke und ohne gemeinsame statische Pfade.</summary>
public class Audit_automation_healthTests
{
    private static VolumeInfo Hdd() =>
        new() { Root = @"D:\", FileSystem = "NTFS", Media = MediaKind.Hdd, TotalClusters = 1000, ClusterSize = 4096 };

    [Fact]
    public void AutoPlan_ignores_scattered_free_space_when_run_cannot_close_gaps()
    {
        var s = new AppSettings();
        // kaum fragmentiert, aber freier Platz in vielen Lücken
        var stats = new VolumeStats { FileClusters = 1000, FragmentedClusters = 5, FreeGaps = 300, LargestGap = 300, FreeClusters = 1000 };
        Assert.Equal(JobKind.Optimize, AutoPlan.Choose(Hdd(), stats, s));
        Assert.Equal(JobKind.Optimize, AutoPlan.Choose(Hdd(), stats, s, s.ForDrive("D:")));
        // schonender Modus (Wiederherstellungspunkte): der Lauf schließt keine Lücken, also nicht endlos neu starten
        Assert.Null(AutoPlan.Choose(Hdd(), stats, s, s.ForDrive("D:", gentle: true)));
        // stark fragmentiert: weiterhin Optimieren, auch schonend
        var frag = stats with { FragmentedClusters = 100 };
        Assert.Equal(JobKind.Optimize, AutoPlan.Choose(Hdd(), frag, s, s.ForDrive("D:", gentle: true)));
    }

    [Fact]
    public void Check_recognises_german_finding_and_skips_statistics()
    {
        const string ntfs = "Phase 1: Die Basisdateisystemstruktur wird untersucht …\n" +
                            "Windows hat Probleme im Dateisystem gefunden.\n" +
                            "Führen Sie \"chkdsk /spotfix\" aus, um die Probleme zu beheben.\n" +
                            "  976759807 KB Speicherplatz insgesamt auf dem Datenträger.\n" +
                            "          0 KB in fehlerhaften Sektoren.\n";
        var r = DiskCheck.Interpret(3, ntfs);
        Assert.True(r.Problems);
        Assert.Contains("Probleme im Dateisystem gefunden", r.Summary.Split(':', 2)[^1]);
        Assert.DoesNotContain("fehlerhaften Sektoren", r.Summary);

        // FAT32/exFAT ohne /f: kein „spotfix“, nur der Hinweis auf /F
        const string fat = "Das Dateisystem ist vom Typ FAT32.\n" +
                           "Windows hat Probleme im Dateisystem gefunden.\n" +
                           "Führen Sie CHKDSK mit der Option /F (Fix) aus, um diese zu beheben.\n" +
                           "    31.250.000 KB Speicherplatz insgesamt.\n" +
                           "             0 KB in fehlerhaften Sektoren.\n";
        var f = DiskCheck.Interpret(3, fat);
        Assert.False(f.Ok);
        Assert.True(f.Problems);

        // englisch
        var en = DiskCheck.Interpret(3, "Windows has found problems in the file system.\nRun CHKDSK with the /F (fix) option to correct these.\n0 KB in bad sectors.");
        Assert.True(en.Problems);

        // nicht prüfbar bleibt „nicht möglich“
        var denied = DiskCheck.Interpret(3, "Zugriff verweigert, da Sie keine ausreichenden Berechtigungen haben.");
        Assert.False(denied.Problems);
    }

    [Fact]
    public void Forecast_after_a_run_uses_the_last_full_cycle()
    {
        var t = new DateTime(2026, 9, 1);
        var pts = new List<FragPoint>
        {
            new(t, 0.20), new(t.AddDays(0.1), 0.01, true),
            new(t.AddDays(10), 0.073), new(t.AddDays(20), 0.136), new(t.AddDays(30), 0.20), new(t.AddDays(30.1), 0.01, true),
        };
        var f = FragHistory.Forecast(pts, 3)!;
        Assert.NotNull(f);
        Assert.InRange(f.PerWeek, 4.0, 4.9); // etwa 19 Prozentpunkte in 30 Tagen
        // vom Wert nach dem Lauf (1 %) bis 3 % ≈ 3 Tage, nicht vom alten Höchststand aus
        Assert.InRange(f.DaysUntilThreshold!.Value, 2, 5);
    }

    [Fact]
    public void Forecast_with_only_analysis_and_run_is_unknown()
    {
        var t = new DateTime(2026, 9, 1);
        Assert.Null(FragHistory.Forecast([new(t, 0.20), new(t.AddDays(5), 0.01, true)], 3));
    }

    [Fact]
    public void Point_after_run_keeps_the_peak_before_it()
    {
        var t = new DateTime(2026, 9, 1, 10, 0, 0);
        var list = new List<FragPoint>();
        FragHistory.Append(list, new(t, 0.20));
        FragHistory.Append(list, new(t.AddMinutes(20), 0.01, true));
        Assert.Equal(2, list.Count);
        Assert.Equal(0.20, list[0].Fragmentation);
        // zwei Analysen kurz hintereinander: die neuere ersetzt die ältere
        FragHistory.Append(list, new(t.AddHours(5), 0.02));
        FragHistory.Append(list, new(t.AddHours(5.5), 0.021));
        Assert.Equal(3, list.Count);
    }

    [Fact]
    public void SafeFile_keeps_backup_and_falls_back_to_it()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-safe-{Guid.NewGuid():N}");
        string path = Path.Combine(dir, "h.json");
        try
        {
            SafeFile.Write(path, "[1]");
            SafeFile.Write(path, "[1,2]");
            Assert.True(File.Exists(SafeFile.BackupOf(path)));
            Assert.Equal("[1,2]", File.ReadAllText(path));

            // nach Stromausfall voller Nullen: Sicherung gelesen, Hauptdatei als beschädigt gemeldet, damit sie vor dem nächsten Schreiben beiseitegelegt wird
            File.WriteAllBytes(path, new byte[64]);
            var v = SafeFile.Load(path, t => System.Text.Json.JsonSerializer.Deserialize<List<int>>(t), out bool damaged);
            Assert.True(damaged);
            Assert.Equal([1], v!);

            // beide unlesbar: gemeldet und vor dem Überschreiben beiseitegelegt
            File.WriteAllBytes(SafeFile.BackupOf(path), new byte[64]);
            Assert.Null(SafeFile.Load(path, t => System.Text.Json.JsonSerializer.Deserialize<List<int>>(t), out damaged));
            Assert.True(damaged);
            SafeFile.KeepDamaged(path);
            Assert.Contains(Directory.GetFiles(dir), f => Path.GetFileName(f).StartsWith("h.json.defekt-"));

            // keine Datei: nicht beschädigt
            Assert.Null(SafeFile.Load(Path.Combine(dir, "fehlt.json"), t => System.Text.Json.JsonSerializer.Deserialize<List<int>>(t), out damaged));
            Assert.False(damaged);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void Health_gap_does_not_swallow_an_increase()
    {
        var day = new DateTime(2026, 11, 1, 8, 0, 0);
        var list = new List<HealthSample>();
        Assert.Empty(HealthHistory.Apply(list, new HealthSample { Time = day, PowerOnHours = 1000, Reallocated = 5 }, out _));
        // mittags ohne SMART-Zähler, nur Betriebsstunden: ergänzt den Morgenpunkt statt ihn zu ersetzen
        Assert.Empty(HealthHistory.Apply(list, new HealthSample { Time = day.AddHours(4), PowerOnHours = 1004 }, out _));
        Assert.Single(list);
        Assert.Equal(5, list[0].Reallocated);
        // am nächsten Tag mehr defekte Sektoren: wird gemeldet
        var c = HealthHistory.Apply(list, new HealthSample { Time = day.AddDays(1), PowerOnHours = 1020, Reallocated = 12 }, out _);
        Assert.Contains(c, x => x is { Before: 5, After: 12 });
        // ganz ohne Zähler: nicht gespeichert
        HealthHistory.Apply(list, new HealthSample { Time = day.AddDays(2), Temperature = 40 }, out bool store);
        Assert.False(store);
        Assert.Equal(2, list.Count);
        Assert.NotEmpty(HealthHistory.Trend(list)!.Changes);
    }

    [Fact]
    public void Health_other_disk_under_same_key_starts_fresh()
    {
        var day = new DateTime(2026, 11, 1);
        var list = new List<HealthSample>();
        HealthHistory.Apply(list, new HealthSample { Time = day, PowerOnHours = 5000, Reallocated = 8 }, out _);
        // baugleiche Platte hat die Nummer übernommen: weniger Stunden, weniger Sektoren
        var c = HealthHistory.Apply(list, new HealthSample { Time = day.AddDays(1), PowerOnHours = 1200, Reallocated = 0 }, out _);
        Assert.Empty(c);
        Assert.Single(list);
        Assert.Equal(1200, list[0].PowerOnHours);
        Assert.True(HealthHistory.IsFallbackKey(HealthHistory.KeyOf(new DriveHealth(), "ST2000DM008", 3)));
        Assert.False(HealthHistory.IsFallbackKey(HealthHistory.KeyOf(new DriveHealth { Serial = "ZFL1" }, "ST2000DM008", 3)));
    }

    [Fact]
    public void Nvme_critical_warning_bits_are_weighed()
    {
        Assert.Equal(SmartStatus.Ok, SmartReader.NvmeWarning(0x00).Status);
        Assert.Equal(SmartStatus.Warn, SmartReader.NvmeWarning(0x02).Status);
        Assert.Equal(SmartStatus.Bad, SmartReader.NvmeWarning(0x01).Status);
        Assert.Equal(SmartStatus.Bad, SmartReader.NvmeWarning(0x08).Status);
        Assert.Equal(SmartStatus.Bad, SmartReader.NvmeWarning(0x03).Status);
        Assert.Contains("0x02", SmartReader.NvmeWarning(0x02).Text);

        static byte[] Log(byte warn)
        {
            var log = new byte[512];
            log[0] = warn;
            log[3] = 100; // Reserve 100 %
            log[4] = 10;  // Grenze 10 %
            return log;
        }
        SmartReader.ParseNvme(Log(0x00), out _, out _, out _, out var ok);
        SmartReader.ParseNvme(Log(0x02), out _, out _, out _, out var temp);
        SmartReader.ParseNvme(Log(0x01), out _, out _, out _, out var bad);
        Assert.Equal(HealthState.Good, ok);
        Assert.Equal(HealthState.Good, temp); // nur Temperatur: HealthProbe bewertet es als Hitze
        Assert.Equal(HealthState.Bad, bad);

        var atLimit = Log(0x00);
        atLimit[3] = atLimit[4] = 10; // Reserve genau auf der Grenze: noch kein Defekt
        SmartReader.ParseNvme(atLimit, out _, out _, out _, out var edge);
        Assert.Equal(HealthState.Good, edge);
        atLimit[3] = 9;
        SmartReader.ParseNvme(atLimit, out _, out _, out _, out var below);
        Assert.Equal(HealthState.Bad, below);
    }

    [Fact]
    public void Smart_183_is_not_a_defect_on_crucial_and_intel()
    {
        Assert.Equal(SmartStatus.Info, SmartReader.Describe(183, 100, 100, 0, 3, "CT500MX500SSD1").Status);
        Assert.Equal(SmartStatus.Info, SmartReader.Describe(183, 100, 100, 0, 3, "INTEL SSDSC2KW512G8").Status);
        Assert.Equal(SmartStatus.Warn, SmartReader.Describe(183, 100, 100, 0, 3, "ST2000DM008-2FR102").Status);
        Assert.Equal(SmartStatus.Ok, SmartReader.Describe(183, 100, 100, 0, 0, "CT500MX500SSD1").Status);
    }

    [Fact]
    public void Written_241_uses_vendor_units()
    {
        const long tb2 = 2_000_000_000_000;
        // Intel: 32-MiB-Einheiten, 312 500 ≈ 10,5 TB
        Assert.Equal(312_500L * (32L << 20), HealthProbe.Written241(312_500, "INTEL SSDSC2KW512G8", 512_000_000_000));
        // Samsung: Sektoren, 20 Mio. ≈ 10 GB (nicht 19 PB)
        Assert.Equal(20_000_000L * 512, HealthProbe.Written241(20_000_000, "Samsung SSD 870 EVO 1TB", 1_000_000_000_000));
        // Kingston: GiB
        Assert.Equal(5000L << 30, HealthProbe.Written241(5000, "KINGSTON SA400S37480G", 480_000_000_000));
        // unbekannt und als GiB unplausibel: Sektoren
        Assert.Equal(40_000_000L * 512, HealthProbe.Written241(40_000_000, "Foo SSD", 16_000_000_000));
        Assert.Null(HealthProbe.Written241(0, "Foo", tb2));
    }

    [Fact]
    public void Heat_alone_does_not_block_writing()
    {
        Assert.False(new DriveHealth { State = HealthState.Warning, Hot = true, HeatOnly = true }.WarnBeforeWriting);
        Assert.True(new DriveHealth { State = HealthState.Warning, Hot = true }.WarnBeforeWriting);
        Assert.True(new DriveHealth { State = HealthState.Bad }.WarnBeforeWriting);
        Assert.False(new DriveHealth { State = HealthState.Good }.WarnBeforeWriting);
    }

    [Fact]
    public void Mft_zone_is_parsed_as_whole_number()
    {
        Assert.Equal(2, SystemTools.ParseMftZone("MftZone = 2"));
        Assert.Equal(1, SystemTools.ParseMftZone("MftZone = 0"));
        Assert.Null(SystemTools.ParseMftZone("MftZone = 10")); // nicht 1
        Assert.Null(SystemTools.ParseMftZone("kein Wert"));
    }

    [Fact]
    public void Service_start_type_is_read_language_independent()
    {
        Assert.Equal("delayed-auto", SystemTools.ParseStartType("        START_TYPE         : 2   AUTO_START  (DELAYED)\r\n"));
        Assert.Equal("auto", SystemTools.ParseStartType("        START_TYPE         : 2   AUTO_START\r\n"));
        Assert.Equal("demand", SystemTools.ParseStartType("        START_TYPE         : 3   DEMAND_START\r\n"));
        Assert.Equal("disabled", SystemTools.ParseStartType("        START_TYPE         : 4   DISABLED\r\n"));
        Assert.Null(SystemTools.ParseStartType("[SC] OpenService FEHLER 1060"));
    }

    [Fact]
    public void Timeout_text_names_tool_and_seconds()
    {
        string t = ConsoleTool.TimeoutText("schtasks.exe", 15000);
        Assert.StartsWith("schtasks:", t);
        Assert.Contains("15 s", t);
    }

    [Theory]
    // nur warm: Hitze allein, die Automatik darf später
    [InlineData(HealthState.Good, 61, false, HealthState.Warning, true)]
    // warm und neu zugewiesene Sektoren: kein „nur Hitze“, sonst schriebe die Automatik auf eine kranke Platte
    [InlineData(HealthState.Warning, 61, false, HealthState.Warning, false)]
    [InlineData(HealthState.Bad, 70, false, HealthState.Bad, false)]
    // nur das Temperatur-Attribut über der Herstellergrenze, ohne Gradzahl
    [InlineData(HealthState.Unknown, null, true, HealthState.Warning, true)]
    [InlineData(HealthState.Good, 45, false, HealthState.Good, false)]
    public void Heat_counts_as_heat_only_when_nothing_else_is_wrong(HealthState defects, int? temp, bool ataHeat, HealthState state, bool heatOnly)
    {
        var notes = new List<string>();
        var r = HealthProbe.AddHeat(defects, temp, 60, nvmeTempWarn: false, ataHeat, hasValues: true, notes);
        Assert.Equal(state, r.State);
        Assert.Equal(heatOnly, r.HeatOnly);
        Assert.Equal(heatOnly || (defects >= HealthState.Warning && (temp >= 60 || ataHeat)), r.Hot);
    }
}
