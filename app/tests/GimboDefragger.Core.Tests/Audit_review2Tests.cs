using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Zweites Gegenlesen: Fortsetzen nur auf demselben Laufwerk, Meldungen beim Zusammenfügen der MFT.</summary>
public class Audit_review2Tests
{
    [Fact]
    public void Pending_run_belongs_only_to_a_drive_of_the_same_size()
    {
        static VolumeInfo Disk(long bytes, string id = "") => new() { Root = @"E:\", TotalBytes = bytes, VolumeId = id };
        var p = new PendingRun { Drive = "E:", Job = JobKind.Optimize, TotalBytes = 500_000_000_000, VolumeId = @"\\?\Volume{a}\" };
        Assert.True(p.SameDisk(Disk(500_000_000_000, @"\\?\Volume{A}\")));
        // anderer USB-Stick unter demselben Buchstaben
        Assert.False(p.SameDisk(Disk(32_000_000_000)));
        // baugleiche zweite Platte: gleiche Größe, andere Kennung
        Assert.False(p.SameDisk(Disk(500_000_000_000, @"\\?\Volume{b}\")));
        // alter Eintrag ohne Größe und Kennung: nur der Buchstabe zählt
        Assert.True((p with { TotalBytes = 0, VolumeId = "" }).SameDisk(Disk(32_000_000_000, @"\\?\Volume{b}\")));
    }

    [Fact]
    public void Pending_run_expires_three_days_after_its_first_start_or_when_the_clock_went_back()
    {
        var now = new DateTime(2026, 12, 15, 12, 0, 0);
        var p = new PendingRun { Drive = "E:", Started = now.AddDays(-2) };
        Assert.False(p.Expired(now));
        Assert.True(p.Expired(now.AddDays(1)));
        Assert.True((p with { Started = now.AddDays(1) }).Expired(now));
    }

    /// <summary>Aufgeteilte MFT (drei Teile) mit freiem Platz direkt dahinter.</summary>
    private static (SimVolume Vol, ulong MftId, List<LcnRange> FreeRuns) SplitMft(bool allowMove)
    {
        var vol = EngineTests.Aged(seed: 29);
        vol.AllowMftMove = allowMove;
        var (m0, _) = EngineTests.Prepare(vol);
        var mft = m0.Files.First(f => (f.Flags & FileFlags.Mft) != 0);
        var e = mft.Extents.Single();
        var runs = vol.ReadBitmap(CancellationToken.None).FreeRuns().Where(r => r.Length >= 32 && !vol.MftZone.Overlaps(r.Lcn, r.Length)).ToList();
        vol.Relocate(mft.Id, [e, new Extent(e.Length, runs[^1].Lcn, 32), new Extent(e.Length + 32, runs[^2].Lcn, 32)]);
        return (vol, mft.Id, runs);
    }

    [Fact]
    public void Mft_changed_since_analysis_is_not_reported_as_refused()
    {
        var (vol, id, runs) = SplitMft(allowMove: true);
        var (model, engine) = EngineTests.Prepare(vol);
        // nach der Analyse legt Windows die MFT anders (z. B. gewachsen)
        var e = vol.TruthOf(id)[0];
        vol.Relocate(id, [e, new Extent(e.Length, runs.Take(runs.Count - 2).Last(r => r.Length >= 64).Lcn, 64)]);
        var report = engine.Run(JobKind.MftOptimize, CancellationToken.None);
        Assert.Contains(report.Notes, n => n.Contains("seit der Analyse") || n.Contains("since the analysis"));
        Assert.DoesNotContain(report.Notes, n => n.Contains("erlaubt das Verschieben") || n.Contains("does not allow"));
        Assert.Equal(0, (int)(model.Files.First(f => f.Id == id).Flags & FileFlags.Locked));
    }

    [Fact]
    public void Mft_refused_by_windows_is_reported_as_such()
    {
        var (vol, _, _) = SplitMft(allowMove: false);
        var (_, engine) = EngineTests.Prepare(vol);
        var report = engine.Run(JobKind.MftOptimize, CancellationToken.None);
        Assert.Contains(report.Notes, n => n.Contains("erlaubt das Verschieben") || n.Contains("does not allow"));
    }

    [Fact]
    public void Mft_join_with_blocked_bitmap_does_not_trust_the_reserve()
    {
        var (vol, id, _) = SplitMft(allowMove: true);
        var e = vol.TruthOf(id)[0];
        // direkt hinter dem ersten Stück liegt eine Datei, und Windows verweigert die Belegungsabfrage (Xbox-Filter)
        vol.AddFile(new FileItem { Id = 900_000_001, ParentId = VolumeModel.RootIndex, Name = "blocker.bin", Modified = DateTime.Now }, [new Extent(0, e.End, 8)]);
        vol.BitmapBlocked = true;
        var (model, engine) = EngineTests.Prepare(vol);
        var report = engine.Run(JobKind.MftOptimize, CancellationToken.None);
        Assert.DoesNotContain(report.Notes, n => n.Contains("seit der Analyse") || n.Contains("since the analysis"));
        Assert.Equal(2, Extents.CountFragments(vol.TruthOf(id))); // aus drei Teilen werden zwei, über eine Lücke laut Modell
        EngineTests.AssertConsistent(vol, model);
    }
}
