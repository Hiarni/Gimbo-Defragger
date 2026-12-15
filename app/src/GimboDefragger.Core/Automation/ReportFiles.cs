using System.Text.RegularExpressions;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>Art eines gespeicherten Berichts (steht als &lt;meta name="gimbo-report"&gt; in der HTML-Datei).</summary>
public enum ReportKind
{
    Drive,
    Overall,
    Runs,
    Unknown,
}

/// <summary>Ein gespeicherter Bericht im Berichtsordner.</summary>
public sealed record ReportFile(string Path, ReportKind Kind, string Subject, DateTime Created, long Size, bool Auto = false)
{
    public string FileName => System.IO.Path.GetFileName(Path);
}

/// <summary>Liest den Berichtsordner: Art und Thema aus den Meta-Angaben am Anfang der Datei, neueste zuerst.</summary>
public static partial class ReportFiles
{
    public const string MetaKind = "gimbo-report";
    public const string MetaSubject = "gimbo-subject";
    /// <summary>Automatisch nach einem Lauf gespeichert: nur solche räumt Gimbo selbst wieder weg.</summary>
    public const string MetaAuto = "gimbo-auto";

    /// <summary>Kennzeichnet einen fertigen Bericht als automatisch gespeichert.</summary>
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

    /// <summary>Meta-Zeilen für den Kopf eines Berichts.</summary>
    public static string MetaTags(ReportKind kind, string subject) =>
        $"<meta name=\"{MetaKind}\" content=\"{KindValue(kind)}\"><meta name=\"{MetaSubject}\" content=\"{System.Net.WebUtility.HtmlEncode(subject)}\">";

    /// <summary>Art und Thema aus dem Anfang einer HTML-Datei; fremde Dateien ergeben <see cref="ReportKind.Unknown"/>.</summary>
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
    /// Alle Berichte von Gimbo im Ordner, neueste zuerst; der Ordner darf fehlen. Fremde HTML-Dateien (ohne Meta-Angabe, z. B.
    /// in einem selbst gewählten Ordner wie „Dokumente“) erscheinen nicht, sonst lägen sie einen Klick vom Papierkorb entfernt.
    /// </summary>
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

    /// <summary>Angaben eines einzelnen Berichts (aus den Meta-Angaben im Kopf); null, wenn er nicht lesbar ist.</summary>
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

    /// <summary>
    /// Berichte aus dem früheren Standardordner in den neuen holen und die leeren alten Ordner entfernen.
    /// Was schon da ist oder sich nicht verschieben lässt, bleibt liegen; gibt die Zahl der verschobenen Berichte zurück.
    /// </summary>
    public static int MoveOld(string oldRoot, string target)
    {
        int moved = 0;
        foreach (var old in new[] { Path.Combine(oldRoot, "Berichte"), Path.Combine(oldRoot, "Reports") })
        {
            // eine Verknüpfung könnte auf Dateien zeigen, die nur Admins lesen dürfen: nie von dort holen
            // (unter „Dokumente“ greift LinkOnPath nicht, darum direkt am Ordner und seinem Elternordner fragen)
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

    /// <summary>
    /// Automatisch gespeicherte Laufwerksberichte, die älter als <paramref name="days"/> Tage sind (0 = keine).
    /// Was von Hand gespeichert wurde, bleibt, fremde Dateien sowieso.
    /// </summary>
    public static List<string> OldDriveReports(string folder, int days, DateTime now) => days <= 0 ? []
        : List(folder).Where(r => r.Auto && r.Kind == ReportKind.Drive && r.Created < now.AddDays(-days)).Select(r => r.Path).ToList();

    /// <summary>Echte Verknüpfung (Junction, Symlink)? OneDrive-Ordner sind auch Analysepunkte, aber ohne Ziel: die zählen nicht.</summary>
    public static bool IsLink(string dir)
    {
        var d = new DirectoryInfo(dir);
        if (!d.Exists || !d.Attributes.HasFlag(FileAttributes.ReparsePoint)) return false;
        try { return d.LinkTarget != null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; } // unbekannte Art: lieber nicht
    }

    /// <summary>
    /// Bericht als neue Datei schreiben; gibt es den Namen schon (zwei Berichte in derselben Sekunde), durchnummerieren.
    /// Scheitert das Schreiben (Platte voll), die halbe Datei löschen und den Fehler weitergeben, statt weiterzunummerieren.
    /// </summary>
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

    /// <summary>Dateiname ohne verbotene Zeichen.</summary>
    public static string SafeName(string name)
    {
        foreach (var c in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(c, ' ');
        return Regex.Replace(name, @"\s+", " ").Trim();
    }

    [GeneratedRegex("<meta\\s+name=\"(?<n>gimbo-[a-z]+)\"\\s+content=\"(?<v>[^\"]*)\"", RegexOptions.IgnoreCase)]
    private static partial Regex MetaRx();
}
