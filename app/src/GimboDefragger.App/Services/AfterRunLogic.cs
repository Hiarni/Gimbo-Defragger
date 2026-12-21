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

    /// <summary>chosen: für diesen Durchgang gewählt (Leiste, Infobereich), sonst gilt die gespeicherte Einstellung.</summary>
    public static AfterRunAction Decide(AfterRunAction? chosen, AfterRunAction saved, bool blocked, int completed) =>
        blocked || completed == 0 ? AfterRunAction.Nothing : chosen ?? saved;
}
