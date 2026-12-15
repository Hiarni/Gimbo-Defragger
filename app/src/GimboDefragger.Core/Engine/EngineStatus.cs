using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Engine;

public enum JobKind
{
    Analyze,
    /// <summary>Nur fragmentierte Dateien zusammenfügen.</summary>
    Defragment,
    /// <summary>HDD: Defragmentieren, Startdateien nach vorn, große Dateien nach hinten, Lücken schließen.</summary>
    Optimize,
    /// <summary>SSD: freie Bereiche per TRIM melden (über Windows).</summary>
    Retrim,
    /// <summary>Startdateien von Windows in Ladereihenfolge an den Anfang (schnellerer Start bei HDDs).</summary>
    BootOptimize,
    /// <summary>Nur Lücken schließen: freien Platz am Stück.</summary>
    Consolidate,
    /// <summary>Master File Table zusammenfügen.</summary>
    MftOptimize,
    /// <summary>Nur bestimmte Dateien und Ordner zusammenfügen (Kontextmenü, Drag-and-drop, Karte, Befehlszeile).</summary>
    Files,
    /// <summary>Dateisystem online prüfen (chkdsk /scan), nichts wird verschoben.</summary>
    Check,
}

/// <summary>Momentaufnahme des Fortschritts für die Oberfläche.</summary>
public sealed record EngineStatus
{
    public JobKind Job { get; init; }
    public string Phase { get; init; } = "";
    public int PhaseIndex { get; init; }
    public int PhaseCount { get; init; } = 1;
    public long Done { get; init; }
    public long Total { get; init; }
    public long FilesMoved { get; init; }
    public long FilesSkipped { get; init; }
    public long BytesMoved { get; init; }
    public string CurrentFile { get; init; } = "";
    public TimeSpan Elapsed { get; init; }
    public bool Paused { get; init; }
    public bool Running { get; init; }

    /// <summary>Schon verschobener Teil der Datei, die gerade verschoben wird (Cluster): große Dateien zeigen so stetig Fortschritt.</summary>
    public long PartDone { get; init; }

    /// <summary>Anteil jedes Schritts am Gesamtfortschritt (Summe 1), nach geschätzter Arbeit; null = alle gleich.</summary>
    public double[]? PhaseWeights { get; init; }

    /// <summary>Gesamtfortschritt 0…1 über alle Schritte.</summary>
    public double Overall
    {
        get
        {
            double phase = Total > 0 ? Math.Clamp((double)Math.Min(Total, Done + Math.Max(0, PartDone)) / Total, 0, 1) : 0;
            if (PhaseWeights is { } w && w.Length == PhaseCount && PhaseCount > 0)
            {
                double sum = 0;
                for (int i = 0; i < Math.Min(PhaseIndex, w.Length); i++) sum += w[i];
                if (PhaseIndex >= 0 && PhaseIndex < w.Length) sum += w[PhaseIndex] * phase;
                return Math.Clamp(sum, 0, 1);
            }
            return PhaseCount > 0 ? Math.Clamp((PhaseIndex + phase) / PhaseCount, 0, 1) : 0;
        }
    }

    public double Speed => Elapsed.TotalSeconds > 0.5 ? BytesMoved / Elapsed.TotalSeconds : 0;
}

/// <summary>Ergebnis eines Laufs.</summary>
public sealed record RunReport
{
    public JobKind Job { get; init; }
    public bool Cancelled { get; init; }
    public bool DryRun { get; init; }
    public long FilesMoved { get; init; }
    public long FilesSkipped { get; init; }
    public long BytesMoved { get; init; }
    public long FragmentedBefore { get; init; }
    public long FragmentedAfter { get; init; }
    public double FragmentationBefore { get; init; }
    public double FragmentationAfter { get; init; }
    /// <summary>Anteil, den ein Lauf beheben kann (ohne ausgeschlossene und gesperrte Dateien); danach richten sich Automatik und Grenze. Null: ältere Einträge.</summary>
    public double? ActionableAfter { get; init; }
    /// <summary>Vorher und nachher wirklich gemessen (false: Windows-Optimierung ohne Vorher- oder Nachher-Wert).</summary>
    public bool FragMeasured { get; init; } = true;
    public long GapsBefore { get; init; }
    public long GapsAfter { get; init; }
    public TimeSpan Duration { get; init; }
    public List<string> Notes { get; init; } = new();

    /// <summary>Ergebnis in einem Wort für das Banner: „Fertig“, „Abgebrochen“ oder „Probelauf“.</summary>
    public string SummaryTitle => Cancelled ? L.T("Abgebrochen", "Stopped") : DryRun ? L.T("Probelauf", "Dry run") : L.T("Fertig", "Done");

    /// <summary>Die Zahlen hinter <see cref="SummaryTitle"/>, je ein Chip: Fragmentierung vorher → nachher, Dateien und Größe, Dauer, übersprungen.</summary>
    public List<string> SummaryParts
    {
        get
        {
            var parts = new List<string>();
            string files = Plural.Of(FilesMoved, "Datei", "Dateien", "file", "files");
            if (!Cancelled && !DryRun && FragMeasured && Job is not (JobKind.Retrim or JobKind.Check))
                parts.Add($"{Fmt.Percent(FragmentationBefore)} → {Fmt.Percent(FragmentationAfter)}");
            if (DryRun)
                parts.Add(L.T($"{files} {(FilesMoved == 1 ? "würde" : "würden")} verschoben · {Fmt.Bytes(BytesMoved)}", $"{files} would be moved · {Fmt.Bytes(BytesMoved)}"));
            else if (FilesMoved > 0 || !Cancelled)
                parts.Add($"{files} · {Fmt.Bytes(BytesMoved)}");
            if (!DryRun && (FilesMoved > 0 || !Cancelled)) parts.Add(Fmt.Duration(Duration));
            if (FilesSkipped > 0 && !Cancelled)
                parts.Add(L.T($"{Fmt.Number(FilesSkipped)} übersprungen", $"{Fmt.Number(FilesSkipped)} skipped"));
            return parts;
        }
    }

    public string Summary
    {
        get
        {
            string files = Plural.Of(FilesMoved, "Datei", "Dateien", "file", "files");
            if (Cancelled)
            {
                // zeigen, was bis zum Stopp schon erledigt ist: ein neuer Lauf hat dann weniger zu tun
                return !DryRun && FilesMoved > 0
                    ? L.T($"Abgebrochen nach {files} ({Fmt.Bytes(BytesMoved)}) in {Fmt.Duration(Duration)}",
                          $"Stopped after {files} ({Fmt.Bytes(BytesMoved)}) in {Fmt.Duration(Duration)}")
                    : L.T("Abgebrochen", "Cancelled");
            }
            string skipped = FilesSkipped > 0
                ? L.T($", {Plural.Of(FilesSkipped, "Datei", "Dateien", "file", "files")} übersprungen",
                      $", {Plural.Of(FilesSkipped, "Datei", "Dateien", "file", "files")} skipped")
                : "";
            return DryRun
                ? L.T($"Probelauf: {files} {(FilesMoved == 1 ? "würde" : "würden")} verschoben ({Fmt.Bytes(BytesMoved)}){skipped}",
                      $"Dry run: {files} would be moved ({Fmt.Bytes(BytesMoved)}){skipped}")
                : L.T($"{files} verschoben ({Fmt.Bytes(BytesMoved)}) in {Fmt.Duration(Duration)}{skipped}",
                      $"{files} moved ({Fmt.Bytes(BytesMoved)}) in {Fmt.Duration(Duration)}{skipped}");
        }
    }
}

/// <summary>Zahl mit Wort in Einzahl oder Mehrzahl („1 Datei“, „3 Dateien“).</summary>
internal static class Plural
{
    public static string Of(long n, string deOne, string deMany, string enOne, string enMany) =>
        $"{Fmt.Number(n)} {(n == 1 ? L.T(deOne, enOne) : L.T(deMany, enMany))}";
}
