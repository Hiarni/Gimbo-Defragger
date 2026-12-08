using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Dritte Prüfung (2.1.5): Hitze-Attribute, Aufgabenstatus unabhängig von der Sprache, sinkende Prognose.</summary>
public class Audit_review3Tests
{
    [Fact]
    public void Temperature_attribute_at_its_threshold_is_heat_not_a_defect()
    {
        // Seagate: 190 = 100 − °C, Grenze 40 → bei 60 °C erreicht
        Assert.Equal(SmartStatus.Warn, SmartReader.Describe(190, 40, 38, 40, 60, "ST2000DM008-2FR102").Status);
        Assert.Equal(SmartStatus.Warn, SmartReader.Describe(194, 40, 38, 40, 60, "ST2000DM008-2FR102").Status);
        Assert.Equal(SmartStatus.Ok, SmartReader.Describe(190, 64, 49, 40, 36, "ST2000DM008-2FR102").Status);
        // andere Attribute unter der Grenze bleiben ein Defekt
        Assert.Equal(SmartStatus.Bad, SmartReader.Describe(5, 30, 30, 36, 2000, "ST2000DM008-2FR102").Status);
    }

    [Fact]
    public void Task_state_is_read_from_the_xml_in_any_language()
    {
        const string ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
        Assert.False(SystemTools.EnabledInXml($"<?xml version=\"1.0\" encoding=\"UTF-16\"?><Task xmlns=\"{ns}\"><Settings><Enabled>false</Enabled></Settings></Task>"));
        Assert.True(SystemTools.EnabledInXml($"<Task xmlns=\"{ns}\"><Settings><Enabled>true</Enabled></Settings></Task>"));
        // ohne Element gilt der Standard: an
        Assert.True(SystemTools.EnabledInXml($"<Task xmlns=\"{ns}\"><Settings /></Task>"));
        Assert.Null(SystemTools.EnabledInXml("kein XML"));
    }

    [Fact]
    public void Falling_fragmentation_is_described_as_going_down()
    {
        var t = new DateTime(2026, 10, 1);
        var pts = new List<FragPoint> { new(t, 0.10), new(t.AddDays(7), 0.08), new(t.AddDays(14), 0.06) };
        var f = FragHistory.Forecast(pts, 5)!;
        Assert.True(f.PerWeek < 0);
        Assert.Null(f.DaysUntilThreshold);
        Assert.True(f.Text.Contains("weniger") || f.Text.Contains("going down"), f.Text);
    }

    [Fact]
    public void Defragment_replans_when_windows_wrote_into_the_chosen_gap()
    {
        var vol = new SimVolume(new VolumeInfo
        {
            Root = @"T:\", FileSystem = "NTFS", ClusterSize = 4096, TotalClusters = 10_000, TotalBytes = 10_000 * 4096L, Media = MediaKind.Hdd,
        });
        ulong id = 100;
        FileItem Item(string name, long clusters) => new() { Id = id++, ParentId = (ulong)VolumeModel.RootIndex, Name = name, Size = clusters * 4096, Modified = DateTime.Now };
        var split = Item("teile.dat", 1000);
        vol.AddFile(split, Enumerable.Range(0, 4).Select(i => new Extent(i * 250, i * 500, 250)).ToArray());
        for (int i = 0; i < 3; i++) vol.AddFile(Item($"fuell{i}.dat", 250), [new Extent(0, i * 500 + 250, 250)]);
        vol.AddFile(Item("block.dat", 3250), [new Extent(0, 1750, 3250)]);
        vol.FinishSetup();
        var (model, engine) = EngineTests.Prepare(vol);
        // Windows schreibt nach der Analyse in die erste passende Lücke: die Datei soll trotzdem zusammenkommen
        vol.Reserve(5500, 1);
        var report = engine.Run(JobKind.Defragment, CancellationToken.None);
        Assert.Null(vol.Verify());
        Assert.Equal(1, model.Files.First(f => f.Name == "teile.dat").Fragments);
        Assert.Equal(0, report.FilesSkipped);
    }
}
