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
    /// NTFS verweigert trotz frei gemeldetem Ziel (oder ohne Belegungsabfrage): frisch freigegebene Cluster (erst nach dem nächsten
    /// Prüfpunkt frei) oder eine nicht verschiebbare Datei; die Engine entscheidet.
    /// </summary>
    Refused,
}

public sealed record ScanProgress(long Done, long Total);

/// <summary>Das Laufwerk ist nicht mehr erreichbar (abgezogen oder ausgehängt). Der Lauf bzw. die Analyse endet mit Fehler.</summary>
public sealed class VolumeLostException() : IOException(Util.L.T(
    "Das Laufwerk ist nicht mehr erreichbar (getrennt oder ausgehängt). Bereits verschobene Daten sind sicher.",
    "The drive is no longer reachable (disconnected or dismounted). Data already moved is safe."));

/// <summary>Zugriff auf ein Laufwerk: echt (Windows) oder simuliert (Tests, Vorführung, Screenshots).</summary>
public interface IVolume : IDisposable
{
    VolumeInfo Info { get; }

    /// <summary>Sind die Cluster jetzt gerade frei (frisch gelesen)?</summary>
    bool IsFreeNow(long lcn, long count);

    /// <summary>Jetzt belegte Teile von [lcn, lcn + count), damit nur diese als fremd gelten; null, wenn nicht abfragbar (nichts buchen).</summary>
    List<LcnRange>? UsedIn(long lcn, long count) => IsFreeNow(lcn, count) ? [] : [new LcnRange(lcn, count)];

    /// <summary>Liest alle Dateien mit ihrer Lage ein.</summary>
    VolumeModel Scan(IProgress<ScanProgress>? progress, CancellationToken ct);

    /// <summary>Aktuelle Lage des verschiebbaren Teils einer Datei; null, wenn sie nicht geöffnet werden kann.</summary>
    Extent[]? QueryExtents(FileItem file);

    /// <summary>Verschiebt count Cluster der Datei ab vcn nach lcn (dateisystem-sicher, die Daten bleiben jederzeit gültig).</summary>
    MoveResult Move(FileItem file, long vcn, long lcn, long count);

    /// <summary>Nach Fehlern beim Öffnen oder Verschieben prüfen: abgezogen oder ausgehängt?</summary>
    bool IsAlive() => true;

    /// <summary>
    /// Windows verweigert die Belegungsabfrage (z. B. Xbox-Spielefilter): <see cref="IsFreeNow"/> sagt dann nichts, und bei
    /// <see cref="MoveResult.Refused"/> ist unklar, ob Ziel oder Datei schuld ist.
    /// </summary>
    bool BitmapBlocked => false;

    /// <summary>Windows hat Fehler im Dateisystem bemerkt und will es prüfen (chkdsk): die Belegung kann dann falsch sein.</summary>
    bool IsDirty => false;
}
