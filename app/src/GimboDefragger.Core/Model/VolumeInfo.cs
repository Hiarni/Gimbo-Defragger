using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Model;

public enum MediaKind
{
    Unknown,
    Hdd,
    Ssd,
}

/// <summary>Eckdaten eines Laufwerks.</summary>
public sealed record VolumeInfo
{
    /// <summary>"C:\"</summary>
    public string Root { get; init; } = "";

    public string Label { get; init; } = "";

    public string FileSystem { get; init; } = "";

    public long ClusterSize { get; init; } = 4096;

    public long TotalClusters { get; init; }

    public long TotalBytes { get; init; }

    public long FreeBytes { get; init; }

    public MediaKind Media { get; init; }

    /// <summary>NVMe, SATA, USB …</summary>
    public string Bus { get; init; } = "";

    public string Model { get; init; } = "";

    public bool Trim { get; init; }

    public bool IsSystem { get; init; }

    /// <summary>Nummer der physischen Platte (PhysicalDriveN), -1 = unbekannt. Läufe auf derselben Platte laufen nacheinander.</summary>
    public int DiskNumber { get; init; } = -1;

    public bool Removable { get; init; }

    /// <summary>Schreibgeschützt eingebunden (Schalter an der SD-Karte, VHD, Richtlinie): nichts lässt sich verschieben.</summary>
    public bool ReadOnly { get; init; }

    /// <summary>Eindeutige Kennung (\\?\Volume{…}\, leer wenn unbekannt): unterscheidet gleich große Laufwerke unter demselben Buchstaben.</summary>
    public string VolumeId { get; init; } = "";

    public long MftStartLcn { get; init; } = -1;

    public long MftZoneStart { get; init; } = -1;

    public long MftZoneEnd { get; init; } = -1;

    public int BytesPerRecord { get; init; } = 1024;

    public string Letter => Root.Length >= 2 ? Root[..2] : Root;

    public bool IsNtfs => FileSystem.Equals("NTFS", StringComparison.OrdinalIgnoreCase);

    /// <summary>Kann defragmentiert werden (NTFS, FAT, exFAT; nicht ReFS).</summary>
    public bool Supported => FileSystem.ToUpperInvariant() is "NTFS" or "FAT" or "FAT32" or "EXFAT";

    public long UsedBytes => Math.Max(0, TotalBytes - FreeBytes);

    public string DisplayName => string.IsNullOrWhiteSpace(Label) ? Letter : $"{Letter} {Label}";

    public string MediaText => Media switch
    {
        MediaKind.Hdd => "HDD",
        MediaKind.Ssd => "SSD",
        _ => L.T("Unbekannt", "Unknown"),
    };
}
