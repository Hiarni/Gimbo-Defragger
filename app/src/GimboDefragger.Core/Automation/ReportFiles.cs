using System.Text.RegularExpressions;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>Steht als &lt;meta name="gimbo-report"&gt; in der HTML-Datei.</summary>
public enum ReportKind
{
    Drive,
    Overall,
    Runs,
    Unknown,
}

public sealed record ReportFile(string Path, ReportKind Kind, string Subject, DateTime Created, long Size, bool Auto = false)
{
    public string FileName => System.IO.Path.GetFileName(Path);
}

public static partial class ReportFiles
{
    public const string MetaKind = "gimbo-report";
    public const string MetaSubject = "gimbo-subject";
    /// <summary>Nur automatisch gespeicherte Berichte räumt Gimbo selbst wieder weg.</summary>
    public const string MetaAuto = "gimbo-auto";

    public static string MarkAuto(string html)
    {
        int i = html.IndexOf("<head>", StringComparison.Ordinal);
        return i < 0 ? html : html.Insert(i + "<head>".Length, $"<meta name=\"{MetaAuto}\" content=\"1\">");
    }

    public static string KindValue(ReportKind k) => k switch
    {
        ReportKind.Drive => "drive",
        ReportKind.Overall => "overall",
        ReportKind.Runs => "runs",
        _ => "unknown",
    };

    public static string MetaTags(ReportKind kind, string subject) =>
        $"<meta name=\"{MetaKind}\" content=\"{KindValue(kind)}\"><meta name=\"{MetaSubject}\" content=\"{System.Net.WebUtility.HtmlEncode(subject)}\">";

    /// <summary>Fremde Dateien ergeben <see cref="ReportKind.Unknown"/>.</summary>
    public static (ReportKind Kind, string Subject) ParseHead(string head)
    {
        var kind = ReportKind.Unknown;
        string subject = "";
        foreach (Match m in MetaRx().Matches(head))
        {
            string name = m.Groups["n"].Value, value = System.Net.WebUtility.HtmlDecode(m.Groups["v"].Value);
            if (name == MetaKind)
                kind = value switch { "drive" => ReportKind.Drive, "overall" => ReportKind.Overall, "runs" => ReportKind.Runs, _ => ReportKind.Unknown };
            else if (name == MetaSubject)
                subject = value;
        }
        return (kind, subject);
    }

    /// <summary>
    /// Antwortet der Ordner rechtzeitig? Ein schlafendes Netzlaufwerk hält jeden Zugriff über eine Minute fest, im UI-Thread friert dann das Fenster ein.
    /// Die Probe selbst läuft notfalls im Hintergrund weiter.
    /// </summary>
    public static bool Responds(string folder, TimeSpan timeout) => Responds(() => Directory.Exists(folder), timeout);

    /// <summary>
    /// Darf der Nutzer hier auch ohne Adminrechte schreiben? settings.json kann jedes Programm ändern; ein eigener Berichtsordner an einem
    /// geschützten Ort ließe Gimbo dort mit Adminrechten Ordner und Dateien anlegen. Netzwerkordner zählen (außer C$, ADMIN$) als erlaubt.
    /// </summary>
    public static bool UserMayWrite(string folder)
    {
        string full;
        try { full = Path.GetFullPath(folder); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return false; }
        if (full.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) full = @"\\" + full[8..];
        else if (full.StartsWith(@"\\?\", StringComparison.Ordinal) || full.StartsWith(@"\\.\", StringComparison.Ordinal)) full = full[4..];
        if (full.StartsWith(@"\\", StringComparison.Ordinal))
        {
            var parts = full[2..].Split('\\', 3);
            return parts.Length >= 2 && parts[1].Length > 0 && !parts[1].EndsWith('$');
        }
        try { if (new DriveInfo(full).DriveType == DriveType.Network) return true; }
        catch (ArgumentException) { return false; }
        var dir = new DirectoryInfo(full);
        while (dir != null && !dir.Exists) dir = dir.Parent;
        if (dir == null) return true; // Laufwerk fehlt: Schreiben scheitert ohnehin
        try { return WindowsTasks.WritableByOthers(dir.GetAccessControl(), WindowsTasks.Creating); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { return false; }
    }

    internal static bool Responds(Func<bool> probe, TimeSpan timeout)
    {
        var t = Task.Run(probe);
        try { return t.Wait(timeout); }
        catch (AggregateException) { return true; } // Fehler statt Hängen: die eigentliche Operation meldet ihn selbst
    }

    public static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(3);

    /// <summary>Neueste zuerst; fremde HTML-Dateien ohne Meta-Angabe erscheinen nicht, sonst lägen sie einen Klick vom Papierkorb entfernt.</summary>
    public static List<ReportFile> List(string folder)
    {
        var list = new List<ReportFile>();
        IEnumerable<string> files;
        try
        {
            if (!Directory.Exists(folder)) return list;
            files = Directory.GetFiles(folder, "*.html");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return list; // Ordner gerade nicht erreichbar (Netzlaufwerk, Rechte)
        }
        foreach (var file in files)
            if (Read(file) is { Kind: not ReportKind.Unknown } report) list.Add(report);
        return list.OrderByDescending(r => r.Created).ToList();
    }

    /// <summary>null, wenn nicht lesbar.</summary>
    public static ReportFile? Read(string file)
    {
        try
        {
            var fi = new FileInfo(file);
            string head;
            using (var r = new StreamReader(file))
            {
                var buf = new char[4096];
                int n = r.ReadBlock(buf, 0, buf.Length);
                head = new string(buf, 0, n);
            }
            var (kind, subject) = ParseHead(head);
            if (subject.Length == 0) subject = System.IO.Path.GetFileNameWithoutExtension(file);
            return new ReportFile(file, kind, subject, fi.LastWriteTime, fi.Length, head.Contains($"name=\"{MetaAuto}\"", StringComparison.Ordinal));
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>Berichte aus dem alten Standardordner holen; Vorhandenes und nicht Verschiebbares bleibt liegen. Rückgabe: Zahl verschobener Berichte.</summary>
    public static int MoveOld(string oldRoot, string target)
    {
        int moved = 0;
        foreach (var old in new[] { Path.Combine(oldRoot, "Berichte"), Path.Combine(oldRoot, "Reports") })
        {
            // eine Verknüpfung könnte auf Dateien nur für Admins zeigen; LinkOnPath greift unter „Dokumente“ nicht, darum hier selbst prüfen
            if (!Directory.Exists(old) || IsLink(old) || IsLink(oldRoot)) continue;
            AppSettings.RealDir(target);
            foreach (var f in Directory.GetFiles(old, "*.html"))
            {
                string to = Path.Combine(target, Path.GetFileName(f));
                if (File.Exists(to)) continue;
                try { File.Move(f, to); moved++; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            if (!Directory.EnumerateFileSystemEntries(old).Any()) Directory.Delete(old);
        }
        if (Directory.Exists(oldRoot) && !IsLink(oldRoot) && !Directory.EnumerateFileSystemEntries(oldRoot).Any()) Directory.Delete(oldRoot);
        return moved;
    }

    /// <summary>Nur automatisch gespeicherte Laufwerksberichte (days 0 = keine); von Hand Gespeichertes und Fremdes bleibt.</summary>
    public static List<string> OldDriveReports(string folder, int days, DateTime now) => days <= 0 ? []
        : List(folder).Where(r => r.Auto && r.Kind == ReportKind.Drive && r.Created < now.AddDays(-days)).Select(r => r.Path).ToList();

    /// <summary>Nur Junction/Symlink; OneDrive-Ordner sind Analysepunkte ohne Ziel und zählen nicht.</summary>
    public static bool IsLink(string dir)
    {
        var d = new DirectoryInfo(dir);
        if (!d.Exists || !d.Attributes.HasFlag(FileAttributes.ReparsePoint)) return false;
        try { return d.LinkTarget != null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; } // unbekannte Art: lieber nicht
    }

    /// <summary>Belegter Name wird durchnummeriert; scheitert das Schreiben (Platte voll), halbe Datei löschen und Fehler weitergeben.</summary>
    public static string Write(string folder, string name, string html)
    {
        AppSettings.RealDir(folder);
        string stem = Path.Combine(folder, SafeName(name));
        for (int n = 1; ; n++)
        {
            string file = n == 1 ? stem + ".html" : $"{stem} ({n}).html";
            FileStream fs;
            try { fs = new FileStream(file, FileMode.CreateNew, FileAccess.Write); }
            catch (IOException) when (File.Exists(file) && n < 100) { continue; } // belegt: nächste Nummer
            try
            {
                using (fs)
                using (var w = new StreamWriter(fs, new System.Text.UTF8Encoding(false)))
                    w.Write(html);
                return file;
            }
            catch
            {
                try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                throw;
            }
        }
    }

    public static string SafeName(string name)
    {
        foreach (var c in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(c, ' ');
        return Regex.Replace(name, @"\s+", " ").Trim();
    }

    [GeneratedRegex("<meta\\s+name=\"(?<n>gimbo-[a-z]+)\"\\s+content=\"(?<v>[^\"]*)\"", RegexOptions.IgnoreCase)]
    private static partial Regex MetaRx();
}
