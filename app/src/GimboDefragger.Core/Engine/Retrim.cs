using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace GimboDefragger.Core.Engine;

/// <summary>
/// Die Laufwerksoptimierung von Windows (defrag.exe): TRIM für SSDs und Ausweg für Laufwerke, auf denen Windows
/// Fremdprogrammen den Zugriff sperrt (z. B. Xbox-Spielelaufwerke): dort analysiert und optimiert Windows selbst.
/// </summary>
public static partial class Retrim
{
    // „43 %“, „43%“ und türkisch „%43“
    [GeneratedRegex(@"(\d{1,3})\s?%|%\s?(\d{1,3})")]
    private static partial Regex PercentRx();

    private static bool Percent(Match m, out int pct) => int.TryParse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value, out pct);

    // „fragmentiert“ in den Sprachen von Windows (Wortstamm)
    // shortcut: Sprachen ohne Eintrag liefern „unbekannt“ (nie einen falschen Wert), dann den Stamm ergänzen
    private static readonly string[] FragWords = ["ragment", "frammentat", "фрагмент", "parçalan", "κατακερματ", "断片", "碎片", "磁碟片段", "조각"];

    /// <summary>Anteil fragmentierter Speicherplatz (0…1) aus der Ausgabe von „defrag /A /V“, sonst null.</summary>
    internal static double? FragmentedShare(string output)
    {
        foreach (var line in output.Split('\n'))
        {
            int eq = line.IndexOf('=');
            if (eq < 0 || !FragWords.Any(w => line.Contains(w, StringComparison.OrdinalIgnoreCase))) continue;
            var m = PercentRx().Match(line[eq..]);
            if (m.Success && Percent(m, out int pct) && pct <= 100) return pct / 100.0;
        }
        return null;
    }

    /// <summary>SSD: alle freien Bereiche per TRIM melden.</summary>
    public static Task<(bool Ok, string Output)> RunAsync(string letter, IProgress<double>? progress, CancellationToken ct) =>
        DefragAsync(letter, "/L /U /V", progress, ct);

    /// <summary>Optimieren durch Windows (HDD: defragmentieren, SSD: TRIM).</summary>
    public static Task<(bool Ok, string Output)> OptimizeAsync(string letter, IProgress<double>? progress, CancellationToken ct) =>
        DefragAsync(letter, "/O /U /V", progress, ct);

    /// <summary>Analyse durch Windows: Anteil fragmentierter Speicherplatz (0…1) oder null.</summary>
    public static async Task<double?> AnalyzeAsync(string letter, CancellationToken ct)
    {
        var (ok, output) = await DefragAsync(letter, "/A /V", null, ct).ConfigureAwait(false);
        return ok ? FragmentedShare(output) : null;
    }

    private static async Task<(bool Ok, string Output)> DefragAsync(string letter, string args, IProgress<double>? progress, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "defrag.exe"),
            Arguments = $"{letter.TrimEnd('\\')} {args}",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // Codepage des Systems, nicht der App-Kultur: sonst falsche Zeichen in Fehlertexten auf z. B. polnischem Windows
            StandardOutputEncoding = Automation.ConsoleTool.Oem,
            StandardErrorEncoding = Automation.ConsoleTool.Oem,
        };
        using var p = new Process { StartInfo = psi };
        var output = new StringBuilder();
        p.Start();
        using var reg = ct.Register(() => { try { p.Kill(true); } catch { } });
        // stderr gleichzeitig lesen (wie ConsoleTool), sonst kann ein voller Fehlerpuffer defrag.exe anhalten
        var errTask = p.StandardError.ReadToEndAsync(ct);
        var buf = new char[256];
        var reader = p.StandardOutput;
        int n;
        // Zeilenweise auswerten: eine Zahl kann über das Ende eines gelesenen Stücks reichen („4“ | „3 %“)
        var pending = new StringBuilder();
        while ((n = await reader.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
        {
            var chunk = new string(buf, 0, n);
            output.Append(chunk);
            pending.Append(chunk);
            string text = pending.ToString();
            int cut = text.LastIndexOfAny(['\r', '\n']);
            if (cut < 0) continue;
            pending.Clear().Append(text, cut + 1, text.Length - cut - 1);
            if (progress != null) ReportLines(text[..cut], progress);
        }
        if (progress != null && pending.Length > 0) ReportLines(pending.ToString(), progress);
        output.Append(await errTask.ConfigureAwait(false));
        await p.WaitForExitAsync(ct).ConfigureAwait(false);
        return (p.ExitCode == 0, output.ToString().Replace("\r\n", "\n").Replace('\r', '\n'));
    }

    /// <summary>
    /// Fortschritt aus vollständigen Zeilen: je Zeile der letzte Prozentwert. Berichtszeilen mit „=“ (z. B. „Fragmentierter
    /// Speicherplatz = 7%“) sind kein Fortschritt. Fallende Werte sind erlaubt, jeder Schritt von defrag.exe beginnt bei 0 %.
    /// </summary>
    internal static void ReportLines(string text, IProgress<double> progress)
    {
        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Contains('=')) continue;
            int last = -1;
            foreach (Match m in PercentRx().Matches(line))
                if (Percent(m, out int pct) && pct <= 100) last = pct;
            if (last >= 0) progress.Report(last / 100.0);
        }
    }
}

/// <summary>Windows erlaubt auf diesem Laufwerk keinen Zugriff für Defragmentierprogramme (z. B. Xbox-Spielefilter).</summary>
public sealed class VolumeBlockedException(string message) : Exception(message);
