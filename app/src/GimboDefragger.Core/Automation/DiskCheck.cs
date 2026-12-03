using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Automation;

/// <summary>Ergebnis einer Prüfung: Ok = keine Probleme, Problems = Windows hat etwas gefunden.</summary>
public sealed record CheckResult(bool Ok, bool Problems, int ExitCode, string Summary, string Output);

/// <summary>
/// Dateisystem online prüfen mit chkdsk von Windows. NTFS: „/scan“ prüft im laufenden Betrieb, nichts wird gesperrt oder
/// verändert. FAT/exFAT: nur lesen (ohne /f). Repariert wird hier nie, das bleibt eine bewusste Entscheidung des Nutzers.
/// </summary>
public static partial class DiskCheck
{
    [GeneratedRegex(@"(?:Total|Gesamt|Insgesamt)\s*:\s*(\d{1,3})\s?%", RegexOptions.IgnoreCase)]
    private static partial Regex TotalRx();

    public static string Arguments(string letter, bool ntfs) => ntfs ? $"{letter.TrimEnd('\\')} /scan" : letter.TrimEnd('\\');

    public static async Task<CheckResult> RunAsync(string letter, bool ntfs, IProgress<double>? progress, CancellationToken ct)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var oem = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        var psi = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "chkdsk.exe"),
            Arguments = Arguments(letter, ntfs),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            StandardOutputEncoding = oem,
            StandardErrorEncoding = oem,
        };
        using var p = new Process { StartInfo = psi };
        var output = new StringBuilder();
        p.Start();
        // FAT ohne /f fragt nichts; falls doch eine Frage kommt („J/N“), mit Nein antworten
        try { p.StandardInput.WriteLine("N"); p.StandardInput.Close(); } catch { }
        using var reg = ct.Register(() => { try { p.Kill(true); } catch { } });
        var buf = new char[512];
        var reader = p.StandardOutput;
        int n;
        while ((n = await reader.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
        {
            var chunk = new string(buf, 0, n);
            output.Append(chunk);
            var m = TotalRx().Matches(chunk);
            if (m.Count > 0 && int.TryParse(m[^1].Groups[1].Value, out int pct) && pct <= 100) progress?.Report(pct / 100.0);
        }
        output.Append(await p.StandardError.ReadToEndAsync(ct).ConfigureAwait(false));
        await p.WaitForExitAsync(ct).ConfigureAwait(false);
        return Interpret(p.ExitCode, output.ToString());
    }

    /// <summary>Ausgabe und Rückgabewert deuten (0 keine Fehler, 2 nur Aufräumarbeiten, 3 Fehler gefunden oder nicht prüfbar).</summary>
    public static CheckResult Interpret(int code, string output)
    {
        string text = output.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(l => !TotalRx().IsMatch(l)).ToList();
        static bool Has(string s, params string[] words) => words.Any(w => s.Contains(w, StringComparison.OrdinalIgnoreCase));
        string? verdict = lines.LastOrDefault(l => Has(l, "Problem", "Fehler", "error", "corrupt", "beschädigt", "spotfix"));
        bool noProblems = Has(text, "keine Probleme", "no problems", "keine Fehler", "found no");
        bool found = Has(text, "Probleme gefunden", "Probleme festgestellt", "found problems", "found errors", "Fehler gefunden", "beschädigt", "corrupt", "spotfix");
        bool ok = noProblems || (code == 0 && !found);
        bool problems = !ok && found;
        string summary = ok
            ? L.T("Keine Probleme im Dateisystem gefunden", "No problems found in the file system")
            : problems
                ? L.T("Windows hat Probleme im Dateisystem gefunden", "Windows found problems in the file system") + (verdict != null ? ": " + verdict : "")
                : L.T("Prüfung nicht möglich", "Check not possible") + (lines.Count > 0 ? ": " + lines[^1] : "");
        return new CheckResult(ok, problems, code, summary, text);
    }

    /// <summary>Was der Nutzer bei gefundenen Problemen tun kann.</summary>
    public static string RepairHint(string letter, bool system) => system
        ? L.T($"Reparieren: in einer Eingabeaufforderung als Administrator „chkdsk {letter} /spotfix“ eingeben, die Reparatur läuft beim nächsten Neustart.",
              $"To repair: run “chkdsk {letter} /spotfix” in an administrator command prompt, the repair runs at the next restart.")
        : L.T($"Reparieren: in einer Eingabeaufforderung als Administrator „chkdsk {letter} /spotfix“ eingeben (das Laufwerk ist dabei kurz nicht erreichbar).",
              $"To repair: run “chkdsk {letter} /spotfix” in an administrator command prompt (the drive is briefly unavailable).");
}
