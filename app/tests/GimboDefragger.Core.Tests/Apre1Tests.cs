using GimboDefragger.App.Services;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;
using Xunit;

namespace GimboDefragger.Core.Tests;

/// <summary>Regeln aus der Prüfung vom 2026-12-27.</summary>
public class Apre1Tests
{
    [Theory]
    // die Pflege endet mit dem gespeicherten „Programm beenden“, das vorher gewählte Herunterfahren steht noch aus
    [InlineData(AfterRunAction.CloseApp, null, AfterRunAction.Shutdown, AfterRunAction.Nothing)]
    [InlineData(AfterRunAction.CloseApp, null, null, AfterRunAction.CloseApp)]
    // ausdrücklich gewählt ersetzt, was noch aussteht
    [InlineData(AfterRunAction.CloseApp, AfterRunAction.CloseApp, AfterRunAction.Shutdown, AfterRunAction.CloseApp)]
    [InlineData(AfterRunAction.Sleep, null, AfterRunAction.Shutdown, AfterRunAction.Sleep)]
    public void Saved_close_does_not_drop_a_pending_shutdown(AfterRunAction planned, AfterRunAction? chosen, AfterRunAction? held, AfterRunAction expected) =>
        Assert.Equal(expected, AfterRunLogic.KeepHeld(planned, chosen, held));

    [Fact]
    public void Two_waiting_actions_keep_their_plans_and_share_a_new_choice()
    {
        var now = new DateTime(2026, 12, 27, 3, 0, 0);
        var waits = new AfterWaits();
        Assert.Null(waits.Current);
        var a = waits.Begin(AfterRunAction.Shutdown);
        var b = waits.Begin(AfterRunAction.Nothing); // ein kurzer Lauf ohne eigene Aktion verdrängt sie nicht
        Assert.Equal(AfterRunAction.Shutdown, waits.Current);
        Assert.Equal(AfterRunAction.Shutdown, waits.Power);
        waits.End(b);
        Assert.Null(b.Picked);
        Assert.Equal(AfterRunAction.Shutdown, waits.Current);

        waits.Pick(AfterRunAction.Nothing, now);
        var c = waits.Begin(AfterRunAction.CloseApp); // die Abwahl überlebt den nächsten Durchgang
        Assert.Null(waits.Power);
        waits.End(c);
        Assert.Equal(AfterRunAction.Nothing, waits.Current); // abgewählt, noch änderbar
        waits.End(a);
        Assert.Equal((AfterRunAction.Nothing, now), (a.Action, a.PickedAt));
        Assert.Null(waits.Current);
    }

    [Fact]
    public void Chosen_automation_drives_survive_unplugging()
    {
        // E: (USB) war gewählt und ist gerade abgezogen, sein Haken steht noch da: nicht zu „alle“ zusammenfassen
        Assert.Equal(["C:", "D:", "E:"], AutoPlan.Chosen([("C:", true, false), ("D:", true, false), ("E:", true, true)], ["C:", "E:"]));
        // USB nicht angehakt, alle festen an: „alle“
        Assert.Equal([], AutoPlan.Chosen([("C:", true, false), ("D:", true, false), ("E:", false, true)], ["C:"]));
        Assert.Equal(["C:"], AutoPlan.Chosen([("C:", true, false), ("D:", false, false)], []));
        // gewähltes Laufwerk nicht angeschlossen: die übrigen Haken lassen sich alle entfernen
        Assert.Equal([@"E:\"], AutoPlan.Chosen([("C:", false, false)], ["C:", @"E:\"]));
        Assert.Null(AutoPlan.Chosen([("C:", false, false)], ["C:"]));
        // einziger fester Datenträger aus, nur USB an
        Assert.Equal(["E:"], AutoPlan.Chosen([("C:", false, false), ("E:", true, true)], []));
    }

    [Fact]
    public void Update_search_is_due_after_20_hours_and_after_a_wrong_clock()
    {
        var now = new DateTime(2026, 12, 27, 3, 0, 0);
        Assert.True(AppUpdate.SearchDue(default, now));
        Assert.True(AppUpdate.SearchDue(now.AddHours(-21), now));
        Assert.False(AppUpdate.SearchDue(now.AddHours(-5), now));
        Assert.False(AppUpdate.SearchDue(now.AddMinutes(30), now)); // Winterzeit, kleine Korrektur
        Assert.True(AppUpdate.SearchDue(now.AddYears(1), now));
    }
}
