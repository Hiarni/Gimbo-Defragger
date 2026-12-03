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

    [GeneratedRegex(@"(?:Stage|Phase|Stufe)\s+(\d)\s*:", RegexOptions.IgnoreCase)]
    private static partial Regex StageRx();

    /// <summary>
    /// chkdsk ausführen. Ausgabe und Fehlerausgabe werden gleichzeitig gelesen: chkdsk schreibt den Fortschritt bei langsamen
    /// Laufwerken sehr oft, und ein voller, ungelesener Puffer hielte es sonst für immer an. Abbrechen kehrt sofort zurück,
    /// auch wenn Windows den Prozess erst nach dem laufenden Schritt beendet.
    /// </summary>
    public static Task<CheckResult> RunAsync(string letter, bool ntfs, IProgress<double>? progress, CancellationToken ct, IProgress<int>? stage = null, Action<Process>? started = null) =>
        RunToolAsync(Path.Combine(Environment.SystemDirectory, "chkdsk.exe"), Arguments(letter, ntfs), progress, ct, stage, started);

    /// <summary>Der eigentliche Ablauf, auch für Tests mit einem anderen Programm.</summary>
    public static async Task<CheckResult> RunToolAsync(string exe, string arguments, IProgress<double>? progress, CancellationToken ct, IProgress<int>? stage = null, Action<Process>? started = null)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var oem = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            StandardOutputEncoding = oem,
            StandardErrorEncoding = oem,
        };
        var p = new Process { StartInfo = psi };
        var output = new StringBuilder();
        p.Start();
        started?.Invoke(p); // zum Anhalten und Fortsetzen (ProcessPause)
        // FAT ohne /f fragt nichts; falls doch eine Frage kommt („J/N“), mit Nein antworten
        try { p.StandardInput.WriteLine("N"); p.StandardInput.Close(); } catch { }
        using var reg = ct.Register(() => { try { p.Kill(true); } catch { } });

        double lastPct = -1;
        int lastStage = 0;
        async Task Pump(StreamReader reader)
        {
            var buf = new char[1024];
            string tail = "";
            int n;
            while ((n = await reader.ReadAsync(buf.AsMemory(), CancellationToken.None).ConfigureAwait(false)) > 0)
            {
                lock (output) output.Append(buf, 0, n);
                // das Ende des letzten Stücks dazunehmen: „Gesamt: 1“ und „2 %“ können getrennt ankommen
                string text = tail + new string(buf, 0, n);
                tail = text.Length > 120 ? text[^120..] : text;
                var m = TotalRx().Matches(text);
                if (m.Count > 0 && int.TryParse(m[^1].Groups[1].Value, out int pct) && pct <= 100 && pct != lastPct)
                {
                    lastPct = pct;
                    progress?.Report(pct / 100.0);
                }
                var s = StageRx().Matches(text);
                if (s.Count > 0 && int.TryParse(s[^1].Groups[1].Value, out int st) && st != lastStage)
                {
                    lastStage = st;
                    stage?.Report(st);
                }
            }
        }
        var done = Task.WhenAll(Pump(p.StandardOutput), Pump(p.StandardError));
        var cancelled = Task.Delay(Timeout.Infinite, ct);
        if (await Task.WhenAny(done, cancelled).ConfigureAwait(false) == cancelled)
        {
            // nicht auf das Ende von chkdsk warten; aufräumen, sobald es wirklich beendet ist
            _ = done.ContinueWith(_ => p.Dispose(), TaskScheduler.Default);
            throw new OperationCanceledException(ct);
        }
        await done.ConfigureAwait(false);
        await p.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
        // das Beenden beim Abbrechen kann schneller sein als die Abbruch-Meldung; ein abgebrochener Lauf ist kein Ergebnis
        if (ct.IsCancellationRequested)
        {
            p.Dispose();
            throw new OperationCanceledException(ct);
        }
        int code = p.ExitCode;
        p.Dispose();
        string all;
        lock (output) all = output.ToString();
        return Interpret(code, all);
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
