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
