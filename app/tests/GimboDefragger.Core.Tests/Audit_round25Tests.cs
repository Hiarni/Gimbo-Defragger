using GimboDefragger.App.Services;

namespace GimboDefragger.Core.Tests;

public class Audit_round25Tests
{
    [Theory]
    // --exit: Fenster seither nicht geöffnet, nichts läuft
    [InlineData(false, false, false, false, false, true)]
    // „Danach“ wartet noch auf Ruhe: nicht enden, sonst fiele Herunterfahren still weg
    [InlineData(false, false, false, false, true, false)]
    [InlineData(null, false, false, false, true, false)]
    // es läuft noch etwas
    [InlineData(false, false, false, true, false, false)]
    // der Nutzer hat das Fenster inzwischen geöffnet
    [InlineData(false, true, false, false, false, false)]
    // war schon offen, als der Befehl kam: bleibt die Lage gleich, gilt --exit
    [InlineData(true, true, false, false, false, true)]
    // nur fürs Fortsetzen gestartet: nie geöffnet und ohne Autostart
    [InlineData(null, false, false, false, false, true)]
    [InlineData(null, true, false, false, false, false)]
    [InlineData(null, false, true, false, false, false)]
    public void Transient_start_quits_only_when_nothing_is_pending(bool? shownWhenAsked, bool shown, bool autostart, bool running, bool powerWaiting, bool expected) =>
        Assert.Equal(expected, AfterRunLogic.MayQuit(shownWhenAsked, shown, autostart, running, powerWaiting));
}
