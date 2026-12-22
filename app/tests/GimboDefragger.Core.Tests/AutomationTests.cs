using System.Xml.Linq;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Tests;

public class AutomationTests
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    [Theory]
    [InlineData(ScheduleFrequency.Daily, "ScheduleByDay")]
    [InlineData(ScheduleFrequency.Weekly, "ScheduleByWeek")]
    [InlineData(ScheduleFrequency.Monthly, "ScheduleByMonth")]
    public void Schedule_xml_is_valid_task(ScheduleFrequency f, string element)
    {
        var s = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = f, ScheduleDays = [1, 4], ScheduleMonthDay = 15, ScheduleTime = "02:30" };
        var xml = WindowsTasks.ScheduleXml(s, @"C:\Tools\Gimbo Defragger\Gimbo Defragger.exe");
        var doc = XDocument.Parse(xml);
        Assert.NotNull(doc.Descendants(Ns + element).FirstOrDefault());
        Assert.Equal("HighestAvailable", doc.Descendants(Ns + "RunLevel").Single().Value);
        Assert.Equal("--auto", doc.Descendants(Ns + "Arguments").Single().Value);
        Assert.Equal("\"C:\\Tools\\Gimbo Defragger\\Gimbo Defragger.exe\"", doc.Descendants(Ns + "Command").Single().Value);
        Assert.EndsWith("T02:30:00", doc.Descendants(Ns + "StartBoundary").Single().Value);
        Assert.Equal("true", doc.Descendants(Ns + "StartWhenAvailable").Single().Value);
        if (f == ScheduleFrequency.Weekly)
        {
            var days = doc.Descendants(Ns + "DaysOfWeek").Single().Elements().Select(e => e.Name.LocalName).ToList();
            Assert.Equal(["Monday", "Thursday"], days);
        }
    }

    [Fact]
    public void Logon_xml_is_valid_task()
    {
        var doc = XDocument.Parse(WindowsTasks.LogonXml(@"C:\x\Gimbo Defragger.exe", "--tray"));
        Assert.NotNull(doc.Descendants(Ns + "LogonTrigger").Single());
        Assert.Equal("--tray", doc.Descendants(Ns + "Arguments").Single().Value);
    }

    private static VolumeInfo Info(MediaKind m, bool trim = true, string fs = "NTFS") =>
        new() { Root = @"D:\", FileSystem = fs, Media = m, Trim = trim, TotalClusters = 1000, ClusterSize = 4096 };

    private static VolumeStats Stats(double frag, long gaps = 10, long largest = 900, long free = 1000) =>
        new() { FileClusters = 1000, FragmentedClusters = (long)(frag * 1000), FreeGaps = gaps, LargestGap = largest, FreeClusters = free };

    [Fact]
    public void AutoPlan_decides_per_media()
    {
        var s = new AppSettings { AutoMinFragmentation = 3 };
        Assert.Equal(JobKind.Retrim, AutoPlan.Choose(Info(MediaKind.Ssd), Stats(0.3), s));
        Assert.Null(AutoPlan.Choose(Info(MediaKind.Ssd, trim: false), Stats(0.3), s));
        Assert.Equal(JobKind.Optimize, AutoPlan.Choose(Info(MediaKind.Hdd), Stats(0.05), s));
        Assert.Null(AutoPlan.Choose(Info(MediaKind.Hdd), Stats(0.01), s));
        Assert.Equal(JobKind.Optimize, AutoPlan.Choose(Info(MediaKind.Hdd), Stats(0.01, gaps: 5000, largest: 100), s));
        Assert.Null(AutoPlan.Choose(Info(MediaKind.Hdd, fs: "ReFS"), Stats(0.5), s));
    }

    [Fact]
    public void AutoPlan_names_the_reason_when_fragmentation_is_below_the_limit()
    {
        var s = new AppSettings { AutoMinFragmentation = 3 };
        // fragmentiert genug: kein eigener Grund nötig
        Assert.Null(AutoPlan.Reason(Info(MediaKind.Hdd), Stats(0.05), s));
        // unter der Grenze, aber freier Platz stark zersplittert: Grund nennen
        Assert.NotNull(AutoPlan.Reason(Info(MediaKind.Hdd), Stats(0.0, gaps: 5000, largest: 100), s));
        // „Lücken schließen“ aus: dann wird gar nicht optimiert und es gibt keinen Grund
        var noGaps = new AppSettings { AutoMinFragmentation = 3, HddConsolidate = false };
        Assert.Null(AutoPlan.Choose(Info(MediaKind.Hdd), Stats(0.0, gaps: 5000, largest: 100), noGaps));
        Assert.Null(AutoPlan.Reason(Info(MediaKind.Hdd), Stats(0.0, gaps: 5000, largest: 100), noGaps));
        // nichts zu tun und SSD: kein Grund
        Assert.Null(AutoPlan.Reason(Info(MediaKind.Hdd), Stats(0.01), s));
        Assert.Null(AutoPlan.Reason(Info(MediaKind.Ssd), Stats(0.0, gaps: 5000, largest: 100), s));
    }

    [Fact]
    public void Idle_maintenance_respects_its_frequency()
    {
        var last = new DateTime(2026, 12, 7, 0, 10, 0);
        var s = new AppSettings { LastAutoRun = last };
        // täglich: am selben Tag nicht mehr, ab Mitternacht wieder
        Assert.False(ScheduleCheck.IdleDue(s, new DateTime(2026, 12, 7, 23, 59, 0)));
        Assert.True(ScheduleCheck.IdleDue(s, new DateTime(2026, 12, 8, 0, 5, 0)));
        // wöchentlich
        s.IdleFrequency = IdleFrequency.Weekly;
        Assert.False(ScheduleCheck.IdleDue(s, new DateTime(2026, 12, 13, 22, 0, 0)));
        Assert.True(ScheduleCheck.IdleDue(s, new DateTime(2026, 12, 14, 0, 5, 0)));
        // monatlich
        s.IdleFrequency = IdleFrequency.Monthly;
        Assert.False(ScheduleCheck.IdleDue(s, new DateTime(2027, 1, 6, 23, 0, 0)));
        Assert.True(ScheduleCheck.IdleDue(s, new DateTime(2027, 1, 7, 0, 5, 0)));
        // noch nie gelaufen oder Uhr zurückgestellt: fällig
        Assert.True(ScheduleCheck.IdleDue(new AppSettings { IdleFrequency = IdleFrequency.Monthly }, last));
        Assert.True(ScheduleCheck.IdleDue(s, last.AddDays(-3)));
    }

    [Fact]
    public void AutoPlan_drive_selection()
    {
        var s = new AppSettings();
        Assert.True(AutoPlan.Includes(s, "D:"));
        s.AutoDrives = ["C:", "E:\\"];
        Assert.True(AutoPlan.Includes(s, "e:"));
        Assert.False(AutoPlan.Includes(s, "D:"));
    }

    [Fact]
    public void Run_history_skips_unknown_entries_instead_of_dropping_all()
    {
        var file = Path.Combine(Path.GetTempPath(), $"gimbo-hist-{Guid.NewGuid():N}.json");
        File.WriteAllText(file, "[{\"Time\":\"2026-11-02T10:00:00\",\"Drive\":\"D:\",\"Job\":\"Optimize\"}," +
                                "{\"Time\":\"2026-11-01T10:00:00\",\"Drive\":\"E:\",\"Job\":\"KuenftigeLaufart\"}," +
                                "{\"Time\":\"2026-10-31T10:00:00\",\"Drive\":\"F:\",\"Job\":\"Retrim\"}]");
        RunHistory.OverridePath = file;
        try
        {
            Assert.Equal(["D:", "F:"], RunHistory.Load().Select(e => e.Drive));
        }
        finally
        {
            RunHistory.OverridePath = null;
            SafeFile.Delete(file);
        }
    }

    [Fact]
    public void Run_history_keeps_at_most_500_runs()
    {
        var file = Path.Combine(Path.GetTempPath(), $"gimbo-hist-{Guid.NewGuid():N}.json");
        File.WriteAllText(file, "[" + string.Join(",", Enumerable.Range(0, 500).Select(i => $"{{\"Time\":\"{DateTime.Now.AddMinutes(-i - 1):s}\",\"Drive\":\"D:\",\"Job\":\"Optimize\"}}")) + "]");
        RunHistory.OverridePath = file;
        try
        {
            RunHistory.Add(new HistoryEntry { Drive = "C:", Job = JobKind.Retrim, Time = DateTime.Now });
            var list = RunHistory.Load();
            Assert.Equal(500, list.Count);
            Assert.Equal("C:", list[0].Drive);
        }
        finally
        {
            RunHistory.OverridePath = null;
            SafeFile.Delete(file);
        }
    }

    [Fact]
    public void History_roundtrip()
    {
        var file = Path.Combine(Path.GetTempPath(), $"gimbo-hist-{Guid.NewGuid():N}.json");
        RunHistory.OverridePath = file;
        try
        {
            RunHistory.Add(new HistoryEntry { Drive = "D:", Job = JobKind.Optimize, FragmentationBefore = 0.2, Time = DateTime.Now, Automatic = true, Trigger = "idle", Reason = "x" });
            RunHistory.Add(new HistoryEntry { Drive = "C:", Job = JobKind.Retrim, Time = DateTime.Now });
            var list = RunHistory.Load();
            Assert.Equal(2, list.Count);
            Assert.Equal("C:", list[0].Drive);
            Assert.Equal(JobKind.Optimize, list[1].Job);
            Assert.Equal("idle", list[1].Trigger);
            Assert.Equal("x", list[1].Reason);
            Assert.Null(list[0].Trigger);
        }
        finally
        {
            RunHistory.OverridePath = null;
            SafeFile.Delete(file);
        }
    }

    [Fact]
    public void History_is_deleted_after_the_set_days()
    {
        var file = Path.Combine(Path.GetTempPath(), $"gimbo-hist-{Guid.NewGuid():N}.json");
        var frag = Path.Combine(Path.GetTempPath(), $"gimbo-frag-{Guid.NewGuid():N}.json");
        RunHistory.OverridePath = file;
        FragHistory.OverridePath = frag;
        try
        {
            RunHistory.Add(new HistoryEntry { Drive = "D:", Time = DateTime.Now.AddDays(-40) });
            RunHistory.Add(new HistoryEntry { Drive = "E:", Time = DateTime.Now.AddDays(-5) });
            Assert.Equal(0, RunHistory.Prune(0)); // 0 = nie löschen
            Assert.Equal(1, RunHistory.Prune(30));
            Assert.Equal("E:", Assert.Single(RunHistory.Load()).Drive);

            // beim Hinzufügen räumt der Verlauf selbst auf
            RunHistory.KeepDays = () => 3;
            RunHistory.Add(new HistoryEntry { Drive = "F:", Time = DateTime.Now });
            Assert.Equal("F:", Assert.Single(RunHistory.Load()).Drive);

            string key = FragHistory.KeyOf("D:", 1000);
            FragHistory.Add(key, new FragPoint(DateTime.Now.AddDays(-100), 0.3));
            FragHistory.Add(key, new FragPoint(DateTime.Now.AddDays(-2), 0.1));
            FragHistory.Prune(30);
            Assert.Equal(0.1, Assert.Single(FragHistory.Load(key)).Fragmentation);
            FragHistory.Prune(1);
            Assert.Empty(FragHistory.Load(key));
        }
        finally
        {
            RunHistory.KeepDays = null;
            RunHistory.OverridePath = null;
            FragHistory.OverridePath = null;
            SafeFile.Delete(file);
            SafeFile.Delete(frag);
        }
    }
}
