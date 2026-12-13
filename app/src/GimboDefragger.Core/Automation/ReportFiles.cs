using System.Text.RegularExpressions;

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
public sealed record ReportFile(string Path, ReportKind Kind, string Subject, DateTime Created, long Size)
{
    public string FileName => System.IO.Path.GetFileName(Path);
}

/// <summary>Liest den Berichtsordner: Art und Thema aus den Meta-Angaben am Anfang der Datei, neueste zuerst.</summary>
public static partial class ReportFiles
{
    public const string MetaKind = "gimbo-report";
    public const string MetaSubject = "gimbo-subject";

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

    /// <summary>Alle Berichte im Ordner (nur *.html), neueste zuerst; der Ordner darf fehlen.</summary>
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
            if (Read(file) is { } report) list.Add(report);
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
            return new ReportFile(file, kind, subject, fi.LastWriteTime, fi.Length);
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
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
