using GimboDefragger.App.Services;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Settings;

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

    [Fact]
    public void Active_windows_sessions_are_read_with_user_name()
    {
        // auf einem Server ohne angemeldete Sitzung (Workflow) ist die Liste leer; hier zählt, dass die Struktur richtig gelesen wird
        using var self = System.Diagnostics.Process.GetCurrentProcess();
        foreach (var s in OtherSessions.Active().Where(s => s.Id == self.SessionId))
            Assert.Equal(Environment.UserName, s.User, ignoreCase: true);
        OtherSessions.InUse();
    }

    [Theory]
    [InlineData(AfterRunAction.Shutdown, AfterRunAction.Nothing, true, false, AfterRunAction.Shutdown)] // Zeitplan-Pflege, dahinter wartet das Herunterfahren
    [InlineData(AfterRunAction.Shutdown, AfterRunAction.Shutdown, true, true, AfterRunAction.Shutdown)]
    [InlineData(AfterRunAction.Shutdown, AfterRunAction.Sleep, true, false, AfterRunAction.Sleep)] // die eigene Aktion ersetzt sie
    [InlineData(AfterRunAction.Shutdown, AfterRunAction.CloseApp, false, false, AfterRunAction.Shutdown)] // wartet auf Abkühlung
    [InlineData(null, AfterRunAction.Sleep, false, false, AfterRunAction.Sleep)]
    [InlineData(null, AfterRunAction.Sleep, true, true, AfterRunAction.Nothing)]
    public void A_waiting_after_run_action_is_shown(AfterRunAction? held, AfterRunAction saved, bool running, bool quietKind, AfterRunAction expected) =>
        Assert.Equal(expected, AfterRunLogic.Shown(held, saved, running, quietKind));
}
