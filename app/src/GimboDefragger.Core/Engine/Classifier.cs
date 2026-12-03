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
        var patterns = settings.Exclusions.Where(s => !string.IsNullOrWhiteSpace(s)).Select(ToRegex).ToList();
        string letter = model.Info.Letter;
        var fast = settings.FastFolders.Where(s => IsOnDrive(s, letter)).Select(ToRegex).ToList();

        foreach (var f in model.Files)
        {
            if ((f.Flags & (FileFlags.Mft | FileFlags.Metafile)) != 0) continue;
            if (!f.IsDirectory && f.Size >= large) f.Flags |= FileFlags.Large;
            if (boot != null || patterns.Count > 0 || fast.Count > 0)
            {
                string path = model.PathOf(f);
                if (boot != null && boot.Contains(path)) f.Flags |= FileFlags.Boot;
                foreach (var p in patterns)
                    if (p.IsMatch(path)) { f.Flags |= FileFlags.Excluded; break; }
                foreach (var p in fast)
                    if (p.IsMatch(path)) { f.Flags |= FileFlags.Fast; break; }
            }
        }
    }

    /// <summary>Ordner wie "D:\Spiele" gehört zu Laufwerk "D:".</summary>
    public static bool IsOnDrive(string path, string letter) =>
        !string.IsNullOrWhiteSpace(path) && path.Trim().StartsWith(letter.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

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
        return f =>
        {
            string path = model.PathOf(f);
            if (exact.Contains(path)) return true;
            foreach (var pre in prefixes)
                if (path.StartsWith(pre, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        };
    }

    /// <summary>Muster wie "D:\VMs\*" oder "*.vhdx" in einen regulären Ausdruck; ein Ordner ohne Muster schließt alles darunter aus.</summary>
    public static Regex ToRegex(string pattern)
    {
        string p = pattern.Trim().Replace('/', '\\');
        bool hasWildcard = p.Contains('*') || p.Contains('?');
        string rx = Regex.Escape(p).Replace(@"\*", ".*").Replace(@"\?", ".");
        if (!hasWildcard) rx += @"(\\.*)?";
        if (!p.Contains('\\')) rx = @"(.*\\)?" + rx; // nur Dateiname oder Muster: überall
        return new Regex("^" + rx + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    /// <summary>Große Datei, die lange nicht geändert wurde.</summary>
    public static bool IsCold(FileItem f, AppSettings s) =>
        (f.Flags & FileFlags.Large) != 0 && (f.Flags & FileFlags.Fast) == 0 && (f.Modified == default || f.Modified < DateTime.Now.AddDays(-Math.Max(0, s.ColdDays)));
}
