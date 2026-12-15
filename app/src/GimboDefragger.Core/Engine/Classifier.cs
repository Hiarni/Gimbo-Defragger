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
        // auch ohne Laufwerksbuchstaben („*\SteamLibrary“) wie bei den Ausnahmen; ein Muster für ein anderes Laufwerk trifft hier nichts
        var fast = settings.FastFolders.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => ToRegex(s, compiled: true)).ToList();
        // Ordnerpfade nur einmal je Ordner bilden, nicht für jede Datei die ganze Elternkette (gilt nur für diesen Aufruf)
        var dirs = new Dictionary<ulong, string>();

        foreach (var f in model.Files)
        {
            if ((f.Flags & (FileFlags.Mft | FileFlags.Metafile)) != 0) continue;
            SetLarge(model, f, large);
            if (boot != null || patterns.Count > 0 || fast.Count > 0)
            {
                string path = PathOf(model, f, dirs);
                if (boot != null && boot.Contains(path)) f.Flags |= FileFlags.Boot;
                foreach (var p in patterns)
                    if (p.IsMatch(path)) { f.Flags |= FileFlags.Excluded; break; }
                foreach (var p in fast)
                    if (p.IsMatch(path)) { f.Flags |= FileFlags.Fast; break; }
            }
        }
    }

    /// <summary>
    /// Nur das Kennzeichen „groß“ neu setzen, etwa nachdem die Grenze in den Einstellungen geändert wurde (ohne neue Analyse).
    /// Wird die Grenze heraufgesetzt, verlieren kleinere Dateien das Kennzeichen wieder.
    /// </summary>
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
        var prefixes = new List<string>();
        foreach (var raw in paths)
        {
            string p = raw.Trim().Trim('"').Replace('/', '\\').TrimEnd('\\');
            if (p.Length == 0) continue;
            if (p.Length == 2 && p[1] == ':') { prefixes.Add(p + "\\"); continue; }
            exact.Add(p);
            prefixes.Add(p + "\\");
        }
        bool Test(string path)
        {
            if (exact.Contains(path)) return true;
            foreach (var pre in prefixes)
                if (path.StartsWith(pre, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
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
                if (!dirs.TryGetValue(f.ParentId, out var dir)) return Test(PathOf(model, f, dirs));
                if (!under.TryGetValue(f.ParentId, out bool below))
                {
                    string d = dir + "\\";
                    below = prefixes.Any(pre => d.StartsWith(pre, StringComparison.OrdinalIgnoreCase));
                    under[f.ParentId] = below;
                }
                if (below) return true;
                return exactParents.Contains(dir) && exact.Contains(dir + "\\" + f.Name);
            }
        };
    }

    /// <summary>
    /// Pfad einer Datei; der Ordnerpfad wird je Elternordner einmal gebildet und in <paramref name="dirs"/> gemerkt.
    /// Liefert dasselbe wie <see cref="VolumeModel.PathOf"/>.
    /// </summary>
    internal static string PathOf(VolumeModel model, FileItem f, Dictionary<ulong, string> dirs)
    {
        if (f.Path != null) return f.Path;
        if (dirs.TryGetValue(f.ParentId, out var dir)) return dir + "\\" + f.Name;
        string path = model.PathOf(f);
        int cut = path.Length - f.Name.Length - 1;
        if (cut > 0 && path[cut] == '\\' && path.EndsWith(f.Name, StringComparison.Ordinal)) dirs[f.ParentId] = path[..cut];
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
        // endet es auf einen Ordner („C:\Users\*\AppData\Local\Temp“): alles darunter. Ein Namensmuster („*.bak“) nicht,
        // sonst fiele jeder Ordner „x.bak“ samt Inhalt mit heraus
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
