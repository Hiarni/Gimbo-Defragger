using GimboDefragger.App.Services;
using GimboDefragger.Core.Health;

namespace GimboDefragger.Core.Tests;

/// <summary>Funde der Prüfrunde b700dbc.</summary>
public class Audit_round33Tests
{
    [Fact]
    public void Sleep_does_not_count_as_quiet_time()
    {
        var clock = new AwakeClock();
        long now = 1_000_000;
        // 90 s nach dem Start eines kurzen Laufs: ohne Schlaf zählt die Leerlaufzeit unverändert
        for (int s = 0; s <= 90; s++, now += 1000) Assert.Equal(TimeSpan.FromSeconds(s), clock.Quiet(TimeSpan.FromSeconds(s), now));
        // Notebook zu, 10 h später auf, noch keine Eingabe
        now += 36_000_000;
        var since = TimeSpan.FromHours(10);
        Assert.Equal(AfterRunLogic.PowerCheck.InUse, AfterRunLogic.Power(since, clock.Quiet(since, now)));
        // ein Lauf, der danach noch lange weitergeht, darf ausschalten
        for (int s = 0; s < 660; s++) clock.Quiet(since, now += 1000);
        Assert.Equal(AfterRunLogic.PowerCheck.Go, AfterRunLogic.Power(since, clock.Quiet(since, now)));
        // eine Eingabe nach dem Aufwachen zählt wie immer
        Assert.Equal(TimeSpan.FromSeconds(5), clock.Quiet(TimeSpan.FromSeconds(5), now + 1000));
    }
}
