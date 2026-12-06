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
    /// <summary>
    /// NTFS verweigert, obwohl das Ziel frei gemeldet wird (bzw. ohne Belegungs-Abfrage): entweder frisch freigegebene Cluster,
    /// die NTFS erst nach dem nächsten Prüfpunkt hergibt, oder die Datei selbst lässt sich nicht verschieben. Die Engine entscheidet.
    /// </summary>
    Refused,
}

public sealed record ScanProgress(string Phase, long Done, long Total, long Files);

/// <summary>Das Laufwerk ist nicht mehr erreichbar (abgezogen oder ausgehängt). Der Lauf bzw. die Analyse endet mit Fehler.</summary>
public sealed class VolumeLostException() : IOException(Util.L.T(
    "Das Laufwerk ist nicht mehr erreichbar (getrennt oder ausgehängt). Bereits verschobene Daten sind sicher.",
    "The drive is no longer reachable (disconnected or dismounted). Data already moved is safe."));

/// <summary>Zugriff auf ein Laufwerk: echt (Windows) oder simuliert (Tests, Vorführung, Screenshots).</summary>
public interface IVolume : IDisposable
{
    VolumeInfo Info { get; }

    /// <summary>Belegung frisch vom Dateisystem.</summary>
    ClusterBitmap ReadBitmap(CancellationToken ct);

    /// <summary>Sind die Cluster jetzt gerade frei (frisch gelesen)?</summary>
    bool IsFreeNow(long lcn, long count);

    /// <summary>
    /// Die jetzt belegten Teilbereiche von [lcn, lcn + count) (frisch gelesen), damit nur diese als fremd belegt gelten.
    /// null, wenn sich die Belegung nicht abfragen ließ (dann nichts als belegt buchen).
    /// </summary>
    List<LcnRange>? UsedIn(long lcn, long count) => IsFreeNow(lcn, count) ? [] : [new LcnRange(lcn, count)];

    /// <summary>Liest alle Dateien mit ihrer Lage ein.</summary>
    VolumeModel Scan(IProgress<ScanProgress>? progress, CancellationToken ct);

    /// <summary>Aktuelle Lage des verschiebbaren Teils einer Datei; null, wenn sie nicht geöffnet werden kann.</summary>
    Extent[]? QueryExtents(FileItem file);

    /// <summary>Verschiebt count Cluster der Datei ab vcn nach lcn (dateisystem-sicher, die Daten bleiben jederzeit gültig).</summary>
    MoveResult Move(FileItem file, long vcn, long lcn, long count);

    /// <summary>Ist das Laufwerk noch erreichbar (nicht abgezogen, nicht ausgehängt)? Nach Fehlern beim Öffnen oder Verschieben prüfen.</summary>
    bool IsAlive() => true;

    /// <summary>
    /// Windows verweigert die Belegungs-Abfrage (z. B. Xbox-Spielefilter): <see cref="IsFreeNow"/> kann dann nichts sagen, und bei
    /// einer Ablehnung (<see cref="MoveResult.Refused"/>) ist unklar, ob das Ziel belegt ist oder die Datei sich nicht verschieben lässt.
    /// </summary>
    bool BitmapBlocked => false;

    /// <summary>Pfad für Anzeige und Ausschlüsse.</summary>
    string PathOf(VolumeModel model, FileItem file) => model.PathOf(file);
}
