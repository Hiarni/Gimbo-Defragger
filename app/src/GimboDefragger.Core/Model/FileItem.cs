namespace GimboDefragger.Core.Model;

[Flags]
public enum FileFlags : ushort
{
    None = 0,
    Directory = 1,
    Compressed = 2,
    Encrypted = 8,
    /// <summary>NTFS-Systemdatei ($MFT, $LogFile …) oder Auslagerungs-/Ruhezustandsdatei.</summary>
    Metafile = 16,
    /// <summary>Konnte nicht geöffnet oder verschoben werden.</summary>
    Locked = 32,
    /// <summary>Vom Benutzer ausgeschlossen.</summary>
    Excluded = 64,
    /// <summary>Von Windows beim Start geladen (Prefetch-Layout).</summary>
    Boot = 128,
    Large = 256,
    /// <summary>In diesem Lauf verschoben.</summary>
    Moved = 512,
    Mft = 1024,
    /// <summary>Darf vom Dateisystem her nicht verschoben werden (z. B. Ordner auf FAT/exFAT), behält aber seine Farbe.</summary>
    Unmovable = 4096,
    /// <summary>Liegt in einem „schnellen Ordner“ des Nutzers: kommt bei HDDs nach vorn, nie nach hinten.</summary>
    Fast = 8192,
}

/// <summary>Eine Datei oder ein Ordner mit seiner Lage auf dem Laufwerk.</summary>
public sealed class FileItem
{
    /// <summary>NTFS-Dateinummer mit Folgenummer (für OpenFileById), sonst 0.</summary>
    public ulong Id { get; init; }

    public ulong ParentId { get; set; }

    public string Name { get; set; } = "";

    /// <summary>Weitere Namen derselben Datei (harte Links); Ausschlüsse, Startdateien und gewählte Dateien gelten für jeden. Meist null.</summary>
    public (ulong ParentId, string Name)[]? OtherNames { get; init; }

    /// <summary>Vollständiger Pfad, nur wenn ohne MFT eingelesen (sonst über das Modell).</summary>
    public string? Path { get; set; }

    public long Size { get; set; }

    public DateTime Modified { get; set; }

    public FileFlags Flags { get; set; }

    /// <summary>Der verschiebbare Teil: unbenannter Datenstrom bzw. Ordnerindex ($I30), nach VCN sortiert.</summary>
    public Extent[] Extents { get; set; } = [];

    /// <summary>Weitere belegte Bereiche (benannte Datenströme usw.), werden nicht verschoben.</summary>
    public Extent[]? OtherExtents { get; set; }

    public bool IsDirectory => (Flags & FileFlags.Directory) != 0;

    public long Clusters { get; private set; }

    public int Fragments { get; private set; }

    /// <summary>Erste belegte LCN (oder long.MaxValue).</summary>
    public long FirstLcn { get; private set; } = long.MaxValue;

    public void Update()
    {
        Clusters = Model.Extents.CountClusters(Extents);
        Fragments = Model.Extents.CountFragments(Extents);
        FirstLcn = long.MaxValue;
        foreach (var e in Extents)
            if (!e.IsVirtual && e.Length > 0) { FirstLcn = e.Lcn; break; }
    }

    public bool Movable => (Flags & (FileFlags.Metafile | FileFlags.Locked | FileFlags.Excluded | FileFlags.Compressed | FileFlags.Mft | FileFlags.Unmovable)) == 0 && Clusters > 0;

    /// <summary>Kategorie für die Karte.</summary>
    public ClusterKind Kind
    {
        get
        {
            var f = Flags;
            if ((f & FileFlags.Mft) != 0) return ClusterKind.Mft;
            if ((f & (FileFlags.Metafile | FileFlags.Locked)) != 0) return Fragments > 1 && (f & FileFlags.Locked) != 0 ? ClusterKind.Fragmented : ClusterKind.System;
            if (Fragments > 1) return ClusterKind.Fragmented;
            if ((f & FileFlags.Moved) != 0) return ClusterKind.Optimized;
            if ((f & FileFlags.Directory) != 0) return ClusterKind.Directory;
            if ((f & FileFlags.Boot) != 0) return ClusterKind.Boot;
            if ((f & FileFlags.Large) != 0) return ClusterKind.Large;
            return ClusterKind.File;
        }
    }

    public override string ToString() => Path ?? Name;
}
