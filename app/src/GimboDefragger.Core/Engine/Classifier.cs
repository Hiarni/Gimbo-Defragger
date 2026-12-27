using System.Text.RegularExpressions;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Engine;

/// <summary>Ordnet Dateien ein: groß, Startdatei, ausgeschlossen.</summary>
public static class Classifier
{
    /// <summary>Dateien, die Windows beim Start in dieser Reihenfolge lädt (Prefetch\Layout.ini).</summary>
    public static List<string> ReadBootLayout(string root)
    {
        var list = new List<string>();
        try
        {
            string windir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (!windir.StartsWith(root[..2], StringComparison.OrdinalIgnoreCase)) return list;
            string file = Path.Combine(windir, "Prefetch", "Layout.ini");
            if (!File.Exists(file)) return list;
            foreach (var line in File.ReadLines(file))
            {
                string s = line.Trim();
                if (s.Length < 3 || s.StartsWith('[') || s.StartsWith(';')) continue;
                if (s.Length > 2 && s[1] == ':') list.Add(s);
            }
        }
        catch
        {
            // ohne Rechte oder ohne Datei: keine Startdateien
        }
        return list;
    }

    public static void Apply(VolumeModel model, AppSettings settings, IReadOnlyCollection<string>? bootFiles = null)
    {
        long large = Math.Max(1, settings.LargeFileMb) * 1024L * 1024;
        var boot = bootFiles is { Count: > 0 } ? new HashSet<string>(bootFiles, StringComparer.OrdinalIgnoreCase) : null;
        // Muster laufen gegen jede Datei (Millionen): kompiliert
        var patterns = settings.Exclusions.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => ToRegex(s, compiled: true)).ToList();
        // auch ohne Laufwerksbuchstaben („*\SteamLibrary“); ein Muster für ein anderes Laufwerk trifft hier nichts
        var fast = settings.FastFolders.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => ToRegex(s, compiled: true)).ToList();
        // Ordnerpfade einmal je Ordner bilden statt je Datei die ganze Elternkette
        var dirs = new Dictionary<ulong, string>();

        foreach (var f in model.Files)
        {
            if ((f.Flags & (FileFlags.Mft | FileFlags.Metafile)) != 0) continue;
            SetLarge(model, f, large);
            if (boot != null || patterns.Count > 0 || fast.Count > 0)
            {
                Mark(f, PathOf(model, f, dirs));
                foreach (var (parent, name) in f.OtherNames ?? []) Mark(f, PathOf(model, parent, name, dirs));
            }
        }

        void Mark(FileItem f, string path)
        {
            if (boot != null && boot.Contains(path)) f.Flags |= FileFlags.Boot;
            foreach (var p in patterns)
                if (p.IsMatch(path)) { f.Flags |= FileFlags.Excluded; break; }
            foreach (var p in fast)
                if (p.IsMatch(path)) { f.Flags |= FileFlags.Fast; break; }
        }
    }

    /// <summary>Nur „groß“ neu setzen (nach geänderter Grenze, ohne neue Analyse); kleinere Dateien verlieren es wieder.</summary>
    public static void ApplyLarge(VolumeModel model, AppSettings settings)
    {
        long large = Math.Max(1, settings.LargeFileMb) * 1024L * 1024;
        lock (model.Sync)
            foreach (var f in model.Files)
                if ((f.Flags & (FileFlags.Mft | FileFlags.Metafile)) == 0) SetLarge(model, f, large);
    }

    /// <summary>Kennzeichen „groß“ setzen oder entfernen; über das Modell, damit eine schon gebaute Karte die Farbe nachzieht.</summary>
    private static void SetLarge(VolumeModel model, FileItem f, long large)
    {
        bool want = !f.IsDirectory && f.Size >= large;
        if (want == ((f.Flags & FileFlags.Large) != 0)) return;
        if (want) model.SetFlags(f, FileFlags.Large);
        else model.SetFlags(f, FileFlags.None, FileFlags.Large);
    }

    /// <summary>Datei oder Ordner aus <paramref name="paths"/> (ein Ordner zählt mit allem darunter).</summary>
    public static Func<FileItem, bool> Matcher(VolumeModel model, IEnumerable<string> paths)
    {
        var exact = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in paths)
        {
            string p = raw.Trim().Trim('"').Replace('/', '\\').TrimEnd('\\');
            if (p.Length == 0) continue;
            if (p.Length == 2 && p[1] == ':') roots.Add(p);
            else exact.Add(p);
        }
        // der Pfad selbst oder einer seiner Ordner gewählt: je Ebene ein Nachschlagen statt jeden gewählten Pfad zu vergleichen
        bool Test(string path)
        {
            for (string p = path; ;)
            {
                if (exact.Contains(p)) return true;
                int i = p.LastIndexOf('\\');
                if (i <= 0) return roots.Contains(p);
                p = p[..i];
            }
        }

        // Ordner der genau gewählten Einträge: nur in diesen Ordnern muss der volle Pfad einer Datei gebildet werden
        var exactParents = new HashSet<string>(exact.Select(p => p.LastIndexOf('\\') is int i and > 0 ? p[..i] : p), StringComparer.OrdinalIgnoreCase);
        // je Elternordner: Pfad und ob er unter einem gewählten Ordner liegt (einmal je Ordner statt je Datei)
        var dirs = new Dictionary<ulong, string>();
        var under = new Dictionary<ulong, bool>();
        var sync = new object();
        return f =>
        {
            if (f.Path != null) return Test(f.Path);
            lock (sync)
            {
                if (Chosen(f.ParentId, f.Name)) return true;
                foreach (var (parent, name) in f.OtherNames ?? [])
                    if (Chosen(parent, name)) return true;
                return false;
            }
        };

        bool Chosen(ulong parent, string name)
        {
            if (!dirs.TryGetValue(parent, out var dir)) return Test(PathOf(model, parent, name, dirs));
            if (!under.TryGetValue(parent, out bool below)) under[parent] = below = Test(dir);
            return below || exactParents.Contains(dir) && exact.Contains(dir + "\\" + name);
        }
    }

    /// <summary>Wie <see cref="VolumeModel.PathOf"/>, Ordnerpfad je Elternordner einmal in <paramref name="dirs"/> gemerkt.</summary>
    internal static string PathOf(VolumeModel model, FileItem f, Dictionary<ulong, string> dirs) => f.Path ?? PathOf(model, f.ParentId, f.Name, dirs);

    private static string PathOf(VolumeModel model, ulong parent, string name, Dictionary<ulong, string> dirs)
    {
        if (dirs.TryGetValue(parent, out var dir)) return dir + "\\" + name;
        string path = model.PathOf(parent, name);
        int cut = path.Length - name.Length - 1;
        if (cut > 0 && path[cut] == '\\' && path.EndsWith(name, StringComparison.Ordinal)) dirs[parent] = path[..cut];
        return path;
    }

    /// <summary>Muster wie "D:\VMs\*" oder "*.vhdx" in einen regulären Ausdruck; ein Ordner ohne Muster schließt alles darunter aus.</summary>
    public static Regex ToRegex(string pattern) => ToRegex(pattern, compiled: false);

    /// <inheritdoc cref="ToRegex(string)"/>
    public static Regex ToRegex(string pattern, bool compiled)
    {
        var opt = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | (compiled ? RegexOptions.Compiled : RegexOptions.None);
        string p = pattern.Trim().Trim('"').Replace('/', '\\');
        // "D:\VMs\" und "D:\Spiele\*\" meinen Ordner: ohne den abschließenden Backslash, sonst passt keine Datei darunter
        p = p.TrimEnd('\\');
        if (p.Length == 0) return new Regex("(?!)", opt); // leeres Muster trifft nichts
        // Laufwerkswurzel ("D:" oder "D:\"): alles auf dem Laufwerk
        if (p.Length == 2 && p[1] == ':') return new Regex("^" + Regex.Escape(p) + @"\\.*$", opt);
        string rx = Regex.Escape(p).Replace(@"\*", ".*").Replace(@"\?", ".");
        // Ordner am Ende: alles darunter; nicht bei Namensmuster („*.bak“), sonst fiele jeder Ordner „x.bak“ samt Inhalt heraus
        string last = p[(p.LastIndexOf('\\') + 1)..];
        if (!(last.Contains('*') || last.Contains('?'))) rx += @"(\\.*)?";
        // ohne Laufwerksbuchstaben gilt es auf jedem Laufwerk: "Steam\steamapps" in jedem Ordner, "\Temp" ab der Wurzel
        if (!(p.Length > 1 && p[1] == ':')) rx = (p[0] == '\\' ? "[a-z]:" : @"(.*\\)?") + rx;
        return new Regex("^" + rx + "$", opt);
    }

    /// <summary>Große Datei, die lange nicht geändert wurde.</summary>
    public static bool IsCold(FileItem f, AppSettings s) =>
        (f.Flags & FileFlags.Large) != 0 && (f.Flags & FileFlags.Fast) == 0 && (f.Modified == default || f.Modified < DateTime.Now.AddDays(-Math.Max(0, s.ColdDays)));
}
