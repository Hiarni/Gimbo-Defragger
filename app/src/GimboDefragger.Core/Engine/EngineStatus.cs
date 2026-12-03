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

    /// <summary>Gesamtfortschritt 0…1 über alle Schritte.</summary>
    public double Overall
    {
        get
        {
            double phase = Total > 0 ? Math.Clamp((double)Done / Total, 0, 1) : 0;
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
    public long GapsBefore { get; init; }
    public long GapsAfter { get; init; }
    public TimeSpan Duration { get; init; }
    public List<string> Notes { get; init; } = new();

    public string Summary => Cancelled
        ? L.T("Abgebrochen", "Cancelled")
        : DryRun
            ? L.T($"Probelauf: {Fmt.Number(FilesMoved)} Dateien würden verschoben ({Fmt.Bytes(BytesMoved)})",
                  $"Dry run: {Fmt.Number(FilesMoved)} files would be moved ({Fmt.Bytes(BytesMoved)})")
            : L.T($"{Fmt.Number(FilesMoved)} Dateien verschoben ({Fmt.Bytes(BytesMoved)}) in {Fmt.Duration(Duration)}",
                  $"{Fmt.Number(FilesMoved)} files moved ({Fmt.Bytes(BytesMoved)}) in {Fmt.Duration(Duration)}");
}
