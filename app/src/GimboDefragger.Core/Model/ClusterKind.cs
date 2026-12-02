namespace GimboDefragger.Core.Model;

/// <summary>Kategorie eines Clusters auf der Karte. Die Reihenfolge ist auch die Reihenfolge der Legende.</summary>
public enum ClusterKind : byte
{
    Free = 0,
    File = 1,
    Fragmented = 2,
    Directory = 3,
    Large = 4,
    Boot = 5,
    Mft = 6,
    MftZone = 7,
    System = 8,
    Optimized = 9,
}

public static class ClusterKinds
{
    public const int Count = 10;

    public static string Name(ClusterKind k) => k switch
    {
        ClusterKind.Free => Util.L.T("Frei", "Free"),
        ClusterKind.File => Util.L.T("Dateien", "Files"),
        ClusterKind.Fragmented => Util.L.T("Fragmentiert", "Fragmented"),
        ClusterKind.Directory => Util.L.T("Ordner", "Folders"),
        ClusterKind.Large => Util.L.T("Große Dateien", "Large files"),
        ClusterKind.Boot => Util.L.T("Startdateien", "Boot files"),
        ClusterKind.Mft => "MFT",
        ClusterKind.MftZone => Util.L.T("MFT-Reserve", "MFT reserve"),
        ClusterKind.System => Util.L.T("System, fest", "System, fixed"),
        ClusterKind.Optimized => Util.L.T("Optimiert", "Optimized"),
        _ => k.ToString(),
    };

    public static string Description(ClusterKind k) => k switch
    {
        ClusterKind.Free => Util.L.T("Freier Platz", "Free space"),
        ClusterKind.File => Util.L.T("Dateien in einem Stück", "Files in one piece"),
        ClusterKind.Fragmented => Util.L.T("Dateien, die in mehreren Stücken verstreut liegen", "Files scattered in several pieces"),
        ClusterKind.Directory => Util.L.T("Ordnerverzeichnisse des Dateisystems", "File system folder indexes"),
        ClusterKind.Large => Util.L.T("Große Dateien wie Filme, Archive, Abbilder", "Large files like videos, archives, images"),
        ClusterKind.Boot => Util.L.T("Dateien, die Windows beim Start lädt", "Files Windows loads at startup"),
        ClusterKind.Mft => Util.L.T("Master File Table, das Inhaltsverzeichnis von NTFS", "Master File Table, the NTFS index"),
        ClusterKind.MftZone => Util.L.T("Frei, aber für das Wachsen der MFT reserviert", "Free, but reserved for MFT growth"),
        ClusterKind.System => Util.L.T("Auslagerungsdatei, Ruhezustand, NTFS-Systemdateien, gesperrte Dateien", "Page file, hibernation, NTFS metadata, locked files"),
        ClusterKind.Optimized => Util.L.T("In diesem Lauf verschoben", "Moved during this run"),
        _ => "",
    };
}
