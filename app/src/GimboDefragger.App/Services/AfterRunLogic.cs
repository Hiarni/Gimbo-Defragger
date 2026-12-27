using GimboDefragger.Core.Settings;

namespace GimboDefragger.App.Services;

// Reine Logik ohne WPF: die Kerntests binden diese Datei direkt ein (Audit_round23Tests).

/// <summary>Was nach einem Durchgang passiert; dieselbe Regel für das Zurückhalten der Berichte und das Ausführen.</summary>
public static class AfterRunLogic
{
    /// <summary>
    /// Keine Danach-Aktion nach Stopp oder nur einzelnen Dateien; nach Leerlauf, Fortsetzen (beliebige Zeit), Prüfen oder TRIM
    /// nur, wenn sie für diesen Durchgang ausdrücklich gewählt ist (jemand sitzt vielleicht davor).
    /// </summary>
    public static bool Blocked(AfterRunAction? chosen, bool stopped, bool filesOnly, bool quietKind) =>
        stopped || filesOnly || quietKind && chosen == null;

    /// <summary>Gestoppt zählt nicht, wenn „Danach“ erst nach dem letzten Stopp dieses Durchgangs gewählt wurde: die Wahl gilt für den Rest.</summary>
    public static bool Stopped(bool userStopped, int cancelled, AfterRunAction? chosen, DateTime chosenAt, DateTime lastStop, DateTime batchStarted) =>
        (userStopped || cancelled > 0) && !(chosen != null && lastStop >= batchStarted && chosenAt > lastStop);

    /// <summary>chosen: für diesen Durchgang gewählt (Leiste, Infobereich), sonst gilt die gespeicherte Einstellung.</summary>
    public static AfterRunAction Decide(AfterRunAction? chosen, AfterRunAction saved, bool blocked, int completed) =>
        blocked || completed == 0 ? AfterRunAction.Nothing : chosen ?? saved;

    /// <summary>„Programm beenden“ aus der Einstellung tritt zurück, solange ein ausdrücklich gewähltes Energiesparen oder Herunterfahren noch aussteht.</summary>
    public static AfterRunAction KeepHeld(AfterRunAction planned, AfterRunAction? chosen, AfterRunAction? heldPower) =>
        planned == AfterRunAction.CloseApp && chosen == null && heldPower != null ? AfterRunAction.Nothing : planned;

    /// <summary>
    /// Wahl im Infobereich nur an die wartende Aktion geben statt sie zu speichern: ohne Lauf, wenn beim Öffnen des Menüs einer lief oder eine
    /// Aktion wartete (auch wenn beides inzwischen endete) oder jetzt noch eine wartet. Sonst würde sie zur Einstellung für jeden Lauf.
    /// </summary>
    public static bool HeldOnly(bool running, bool forRun, bool waiting) => !running && (forRun || waiting);

    /// <summary>
    /// Was Leiste und Infobereich ohne eigene Wahl unter „Danach“ zeigen: eine noch wartende Aktion (sonst ließe sie sich nicht sehen und
    /// abwählen), außer der laufende Durchgang bringt seine eigene mit. quietKind (Prüfen/TRIM, Leerlauf, Fortsetzen) hat keine.
    /// </summary>
    public static AfterRunAction Shown(AfterRunAction? held, AfterRunAction saved, bool running, bool quietKind)
    {
        if (!running) return held ?? saved;
        var own = quietKind ? AfterRunAction.Nothing : saved;
        return own == AfterRunAction.Nothing ? held ?? own : own;
    }

    public enum PowerCheck { Go, Wait, InUse }

    /// <summary>
    /// Ausschalten nur, wenn seit Beginn des Durchgangs (oder seit „Danach“ gewählt wurde) niemand etwas eingegeben hat, höchstens
    /// 10 Minuten zurück, mindestens 2: endet der Lauf früher und kam seither nichts, warten, bis 2 Minuten Ruhe sind.
    /// </summary>
    public static PowerCheck Power(TimeSpan sinceStart, TimeSpan idle)
    {
        var need = TimeSpan.FromMinutes(Math.Clamp(sinceStart.TotalMinutes, 2, 10));
        if (idle >= need) return PowerCheck.Go;
        // seither niemand am PC (die Maus nach dem Klick noch wegbewegen zählt nicht): 2 Minuten Ruhe reichen
        if (idle + TimeSpan.FromSeconds(15) >= sinceStart)
            return idle >= TimeSpan.FromMinutes(2) ? PowerCheck.Go : PowerCheck.Wait;
        return PowerCheck.InUse;
    }

    /// <summary>
    /// Darf ein kurzlebiger Start (Zeitplan, --exit, --resume) jetzt enden? Nicht, solange etwas läuft oder „Danach“ auf Ruhe wartet
    /// (die Aktion fiele still weg), und nicht, wenn der Nutzer das Fenster seither geöffnet hat. shownWhenAsked: Fenster offen, als
    /// der Start enden wollte; null: nur fürs Fortsetzen gestartet, dann nur ohne je geöffnetes Fenster und ohne Autostart.
    /// </summary>
    public static bool MayQuit(bool? shownWhenAsked, bool windowShown, bool startWithWindows, bool running, bool powerWaiting) =>
        !running && !powerWaiting && (shownWhenAsked is { } shown ? windowShown == shown : !windowShown && !startWithWindows);

    /// <summary>Kam ein Herunterfahren nicht zustande? Dann lief Windows schon davor (jetzt minus Laufzeit liegt vor dem Start des Herunterfahrens).</summary>
    public static bool ShutdownAborted(DateTime startedAt, DateTime now, TimeSpan uptime) => now - uptime < startedAt;
}

/// <summary>
/// Danach-Aktionen, die noch auf Ruhe, einen Nachtbericht oder ein Update warten. Es können zwei zugleich sein (ein kurzer Lauf endet,
/// während das Herunterfahren des vorigen wartet): jede behält ihren Plan, eine neue Wahl gilt für alle.
/// </summary>
public sealed class AfterWaits
{
    public sealed class Wait(AfterRunAction planned)
    {
        /// <summary>Während des Wartens neu gewählt, null: unverändert.</summary>
        public AfterRunAction? Picked { get; internal set; }
        public DateTime PickedAt { get; internal set; }
        public AfterRunAction Action => Picked ?? planned;
        public bool IsPower => Action is AfterRunAction.Sleep or AfterRunAction.Hibernate or AfterRunAction.Shutdown;
        internal bool Shown => Picked != null || planned != AfterRunAction.Nothing;
    }

    private readonly List<Wait> _waits = [];

    /// <summary>Was die Anzeige nennt; „Nichts“, wenn die Aktion abgewählt ist, null, wenn keine wartet.</summary>
    public AfterRunAction? Current => (_waits.LastOrDefault(w => w.IsPower) ?? _waits.LastOrDefault(w => w.Shown))?.Action;

    /// <summary>Noch wartendes Energiesparen, Ruhezustand oder Herunterfahren.</summary>
    public AfterRunAction? Power => _waits.LastOrDefault(w => w.IsPower)?.Action;

    public Wait Begin(AfterRunAction planned)
    {
        var wait = new Wait(planned);
        _waits.Add(wait);
        return wait;
    }

    public void Pick(AfterRunAction action, DateTime now)
    {
        foreach (var w in _waits) (w.Picked, w.PickedAt) = (action, now);
    }

    public void End(Wait wait) => _waits.Remove(wait);
}

/// <summary>
/// Ruhe am PC ohne die Zeit im Schlaf: Windows zählt sie als „keine Eingabe“, sonst ginge der PC gleich nach dem Aufwachen aus.
/// Läuft im Sekundentakt mit; eine Lücke über einer Minute heißt, der PC hat geschlafen, dann zählt Ruhe erst ab jetzt.
/// </summary>
public sealed class AwakeClock
{
    private long _last = -1, _awakeSince = -1;

    public TimeSpan Quiet(TimeSpan idle, long nowMs)
    {
        if (_last >= 0 && nowMs - _last > 60_000) _awakeSince = nowMs;
        _last = nowMs;
        if (_awakeSince < 0) return idle;
        var awake = TimeSpan.FromMilliseconds(nowMs - _awakeSince);
        return awake < idle ? awake : idle;
    }
}
