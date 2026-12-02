using GimboDefragger.Core.Model;

namespace GimboDefragger.Core.Volumes;

/// <summary>
/// Erzeugt ein glaubwürdig "gealtertes" Laufwerk: Dateien liegen dicht, nach Löschen und Neuschreiben entstehen Lücken
/// und zersplitterte Dateien, dazu MFT, MFT-Reserve, Auslagerungsdatei, Ordner, Startdateien und große Videos.
/// Neutrale Demodaten für Vorführung, Screenshots und Tests.
/// </summary>
public static class SimDemo
{
    public sealed record Options
    {
        public long TotalClusters { get; init; } = 2_000_000;
        public long ClusterSize { get; init; } = 4096;
        public int Files { get; init; } = 6000;
        /// <summary>Anteil, der am Ende belegt ist.</summary>
        public double Fill { get; init; } = 0.62;
        /// <summary>Anteil der Dateien, die gelöscht und neu geschrieben werden (erzeugt Fragmentierung).</summary>
        public double Churn { get; init; } = 0.22;
        public int Seed { get; init; } = 7;
        public MediaKind Media { get; init; } = MediaKind.Hdd;
        public string Root { get; init; } = @"D:\";
        public string Label { get; init; } = "Daten";
        public string Model { get; init; } = "Demo HDD 7200";
        public string Bus { get; init; } = "SATA";
        public int Locked { get; init; } = 3;
        /// <summary>Anteil der Dateien, die am Ende gelöscht werden (Lücken).</summary>
        public double Holes { get; init; } = 0.12;
        /// <summary>Anteil sehr großer Dateien (Filme, Abbilder).</summary>
        public double LargeShare { get; init; }
    }

    private static readonly string[] Folders =
    [
        @"Windows\System32", @"Windows\SysWOW64", @"Windows\WinSxS", @"Program Files\Werkzeug A", @"Program Files\Büro B",
        @"Program Files (x86)\Spiel C", @"Users\Demo\Dokumente", @"Users\Demo\Bilder\Urlaub", @"Users\Demo\Musik", @"Users\Demo\Downloads",
        @"Spiele\Spiel D\Daten", @"Projekte\Projekt E", @"Archiv\2024", @"Archiv\2025",
    ];

    private static readonly string[] Ext = [".dll", ".exe", ".dat", ".pdf", ".jpg", ".png", ".mp3", ".docx", ".xlsx", ".bin", ".pak", ".log"];

    public static SimVolume Create(Options o)
    {
        var rng = new Random(o.Seed);
        long total = o.TotalClusters;
        long mftStart = total / 40;
        long mftLen = Math.Max(64, total / 600);
        long zoneLen = Math.Max(64, total / 50);
        var info = new VolumeInfo
        {
            Root = o.Root,
            Label = o.Label,
            FileSystem = "NTFS",
            ClusterSize = o.ClusterSize,
            TotalClusters = total,
            TotalBytes = total * o.ClusterSize,
            Media = o.Media,
            Model = o.Model,
            Bus = o.Bus,
            Trim = o.Media == MediaKind.Ssd,
            MftStartLcn = mftStart,
            MftZoneStart = mftStart + mftLen,
            MftZoneEnd = mftStart + mftLen + zoneLen,
        };
        var vol = new SimVolume(info);
        var free = new FreeSpace();
        free.Release(0, total);

        // Bootsektor und Kopf
        vol.Reserve(0, 16);
        free.Allocate(0, 16);
        ulong id = 100;
        FileItem Make(string name, string? folder, long size, FileFlags flags)
        {
            string path = folder == null ? o.Root + name : o.Root + folder + "\\" + name;
            return new FileItem
            {
                Id = id++,
                Name = name,
                Path = path,
                Size = size,
                Flags = flags,
                Modified = DateTime.Now.AddDays(-rng.Next(0, 900)),
            };
        }

        // MFT und Reserve
        vol.AddFile(new FileItem { Id = 1, Name = "$MFT", Path = o.Root + "$MFT", Size = mftLen * o.ClusterSize, Flags = FileFlags.Mft }, [new Extent(0, mftStart, mftLen)]);
        free.Allocate(mftStart, mftLen);
        free.Allocate(mftStart + mftLen, zoneLen);
        // Spiegel der MFT und Protokoll in der Mitte
        long mid = total / 2;
        vol.AddFile(new FileItem { Id = 2, Name = "$LogFile", Path = o.Root + "$LogFile", Size = 16384L * o.ClusterSize, Flags = FileFlags.Metafile }, [new Extent(0, mid, Math.Min(16384, total / 200))]);
        free.Allocate(mid, Math.Min(16384, total / 200));

        long target = (long)(total * o.Fill);
        long used = 16 + mftLen + Math.Min(16384, total / 200);
        var sizes = new List<(long Clusters, bool Large, bool Dir)>();
        // Auslagerungsdatei (fest)
        long page = total / 60;
        sizes.Add((page, false, false));
        double avg = (double)(target - used - page) / o.Files;
        for (int i = 0; i < o.Files; i++)
        {
            double r = rng.NextDouble();
            long c;
            bool large = false, dir = false;
            if (r < o.LargeShare) { c = (long)(avg * (30 + rng.NextDouble() * 60)); large = true; }
            else if (r < 0.10) { c = 1 + rng.Next(4); dir = true; }
            else if (r < 0.70) c = 1 + (long)(rng.NextDouble() * rng.NextDouble() * avg * 0.6);
            else if (r < 0.97) c = 1 + (long)(rng.NextDouble() * avg * 2.2);
            else { c = (long)(avg * (8 + rng.NextDouble() * 22)); large = true; }
            sizes.Add((Math.Max(1, c), large, dir));
        }

        var placed = new List<FileItem>();
        long cursor = 16;
        int fileNo = 0;
        foreach (var (c0, large, dir) in sizes)
        {
            long c = c0;
            if (used + c > target && fileNo > 0) break;
            bool isPage = fileNo == 0;
            fileNo++;
            FileItem f;
            if (isPage) f = Make("pagefile.sys", null, c * o.ClusterSize, FileFlags.Metafile);
            else if (dir) f = Make(Folders[rng.Next(Folders.Length)].Split('\\')[^1] + " " + fileNo, Folders[rng.Next(Folders.Length)], 0, FileFlags.Directory);
            else if (large) f = Make($"Video {fileNo:0000}.mkv", @"Users\Demo\Videos", c * o.ClusterSize, FileFlags.None);
            else
            {
                string folder = Folders[rng.Next(Folders.Length)];
                f = Make($"Datei {fileNo:00000}{Ext[rng.Next(Ext.Length)]}", folder, c * o.ClusterSize - rng.Next((int)Math.Min(o.ClusterSize, c * o.ClusterSize)), FileFlags.None);
                if (folder.StartsWith(@"Windows\System32") && rng.NextDouble() < 0.5) f.Flags |= FileFlags.Boot;
            }
            // Auslagerungsdatei etwa bei einem Drittel
            long at = isPage ? free.FirstFit(c, total / 3) : free.FirstFit(c, cursor);
            if (at < 0) at = free.FirstFit(c);
            if (at < 0) break;
            free.Allocate(at, c);
            if (!isPage)
            {
                cursor = at + c;
                // gelegentlich kleine Lücken lassen
                if (rng.NextDouble() < 0.04) cursor += 1 + rng.Next(64);
            }
            vol.AddFile(f, [new Extent(0, at, c)]);
            used += c;
            if (!isPage) placed.Add(f);
        }

        // Altern: löschen und neu schreiben, Neues landet zersplittert in den ersten Lücken
        int churn = (int)(placed.Count * o.Churn);
        var deleted = new List<FileItem>();
        for (int i = 0; i < churn; i++)
        {
            var f = placed[rng.Next(placed.Count)];
            if (deleted.Contains(f) || f.IsDirectory) continue;
            deleted.Add(f);
            foreach (var e in vol.TruthOf(f.Id)) free.Release(e.Lcn, e.Length);
            vol.RemoveFile(f.Id);
        }
        // Reserve darf nicht freigegeben sein
        free.Occupy(mftStart, mftLen + zoneLen);
        foreach (var d in deleted)
        {
            long need = Math.Max(1, (long)(d.Size / o.ClusterSize * (0.6 + rng.NextDouble() * 0.9)));
            var ext = new List<Extent>();
            long vcn = 0;
            long from = rng.NextDouble() < 0.7 ? 0 : rng.NextInt64(total / 2);
            while (vcn < need)
            {
                var g = free.GapAtOrAfter(from) ?? free.GapAtOrAfter(0);
                if (g is not { } gap) break;
                long take = Math.Min(gap.Length, need - vcn);
                // nicht immer die ganze Lücke: wie NTFS bei kleinen Schreibvorgängen
                if (take > 8 && rng.NextDouble() < 0.3) take = Math.Max(1, take / 2);
                long at = Math.Max(gap.Lcn, from);
                if (at + take > gap.End) at = gap.Lcn;
                free.Allocate(at, take);
                ext.Add(new Extent(vcn, at, take));
                vcn += take;
                from = at + take + rng.Next(0, 2000);
            }
            if (ext.Count == 0) continue;
            var nf = Make(d.Name.Replace("Datei", "Neu"), Path.GetDirectoryName(d.Path)![o.Root.Length..], vcn * o.ClusterSize, d.Flags & FileFlags.Boot);
            nf.Modified = DateTime.Now.AddDays(-rng.Next(0, 20));
            vol.AddFile(nf, Extents.Compact(ext));
        }

        // Zuletzt gelöschte Dateien hinterlassen verstreute Lücken
        var survivors = vol.AllFiles.Where(s => (s.Template.Flags & (FileFlags.Metafile | FileFlags.Mft | FileFlags.Directory)) == 0).Select(s => s.Template.Id).ToList();
        int holes = (int)(survivors.Count * o.Holes);
        for (int i = 0; i < holes && survivors.Count > 0; i++)
        {
            int k = rng.Next(survivors.Count);
            vol.RemoveFile(survivors[k]);
            survivors.RemoveAt(k);
        }

        // Ein paar gesperrte Dateien
        var all = vol.AllFiles.Where(s => (s.Template.Flags & (FileFlags.Metafile | FileFlags.Mft)) == 0).ToList();
        for (int i = 0; i < o.Locked && all.Count > 0; i++)
            all[rng.Next(all.Count)].Locked = true;

        vol.FinishSetup();
        return vol;
    }
}
