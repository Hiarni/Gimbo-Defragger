using GimboDefragger.App.Services;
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
