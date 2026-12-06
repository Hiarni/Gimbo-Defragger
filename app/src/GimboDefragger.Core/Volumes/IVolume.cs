using GimboDefragger.Core.Model;

namespace GimboDefragger.Core.Volumes;

public enum MoveResult
{
    Ok,
    /// <summary>Ziel ist (noch) belegt, z. B. weil NTFS frisch freigegebene Cluster erst nach dem nächsten Prüfpunkt hergibt.</summary>
    TargetBusy,
    /// <summary>Datei ist gesperrt oder lässt sich nicht verschieben.</summary>
    Locked,
    /// <summary>Datei gibt es nicht mehr.</summary>
    Gone,
    Failed,
}

public sealed record ScanProgress(string Phase, long Done, long Total, long Files);

/// <summary>Zugriff auf ein Laufwerk: echt (Windows) oder simuliert (Tests, Vorführung, Screenshots).</summary>
public interface IVolume : IDisposable
{
    VolumeInfo Info { get; }

    /// <summary>Belegung frisch vom Dateisystem.</summary>
    ClusterBitmap ReadBitmap(CancellationToken ct);

    /// <summary>Sind die Cluster jetzt gerade frei (frisch gelesen)?</summary>
    bool IsFreeNow(long lcn, long count);

    /// <summary>Liest alle Dateien mit ihrer Lage ein.</summary>
    VolumeModel Scan(IProgress<ScanProgress>? progress, CancellationToken ct);

    /// <summary>Aktuelle Lage des verschiebbaren Teils einer Datei; null, wenn sie nicht geöffnet werden kann.</summary>
    Extent[]? QueryExtents(FileItem file);

    /// <summary>Verschiebt count Cluster der Datei ab vcn nach lcn (dateisystem-sicher, die Daten bleiben jederzeit gültig).</summary>
    MoveResult Move(FileItem file, long vcn, long lcn, long count);

    /// <summary>Ist das Laufwerk noch erreichbar (nicht abgezogen, nicht ausgehängt)? Nach Fehlern beim Öffnen oder Verschieben prüfen.</summary>
    bool IsAlive() => true;

    /// <summary>Pfad für Anzeige und Ausschlüsse.</summary>
    string PathOf(VolumeModel model, FileItem file) => model.PathOf(file);
}
