using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Automation;

/// <summary>Ergebnis einer Prüfung: Ok = keine Probleme, Problems = Windows hat etwas gefunden.</summary>
/// <param name="Repaired">Windows hat kleine Fehler gefunden und dabei gleich behoben.</param>
/// <param name="NeedsFullRepair">Windows nennt ausdrücklich /F (etwa auf exFAT, das kein /spotfix kennt).</param>
public sealed record CheckResult(bool Ok, bool Problems, int ExitCode, string Summary, string Output, bool NeedsFullRepair = false, bool Repaired = false);

/// <summary>chkdsk im laufenden Betrieb: NTFS „/scan“ (kleine Fehler behebt Windows dabei gleich selbst), FAT/exFAT nur lesend ohne /f;
/// alles Weitere repariert nur der Nutzer.</summary>
public static partial class DiskCheck
{
    [GeneratedRegex(@"(?:Total|Gesamt|Insgesamt)\s*:\s*(\d{1,3})\s?%", RegexOptions.IgnoreCase)]
    private static partial Regex TotalRx();

    public static string Arguments(string letter, bool ntfs) => ntfs ? $"{letter.TrimEnd('\\')} /scan" : letter.TrimEnd('\\');

    [GeneratedRegex(@"(?:Stage|Phase|Stufe)\s+(\d)\s*:", RegexOptions.IgnoreCase)]
    private static partial Regex StageRx();

    [GeneratedRegex(@"\b(?:Probleme|Fehler)\b[^.\n]{0,60}\b(?:gefunden|festgestellt|erkannt)\b|\bfound\s+(?:problems|errors)\b|\b(?:problems|errors)\s+(?:were\s+)?found\b", RegexOptions.IgnoreCase)]
    private static partial Regex FoundRx();

    // „Führen Sie CHKDSK mit der Option /F aus …“ / „Run CHKDSK with the /F (fix) option …“
    [GeneratedRegex(@"\bOption\s+[""„“]?/F\b|/F\s*\(", RegexOptions.IgnoreCase)]
    private static partial Regex FixHintRx();

    // „… und alle diese Probleme wurden online behoben.“ / „… they were all fixed online.“
    [GeneratedRegex(@"\bonline\s+(?:behoben|repariert|korrigiert)\b|\b(?:fixed|repaired|corrected)\s+online\b", RegexOptions.IgnoreCase)]
    private static partial Regex FixedRx();

    // Statistikzeilen am Ende („0 KB in fehlerhaften Sektoren.“)
    [GeneratedRegex(@"^\d[\d.,\s]*(?:KB|Bytes|MB|GB)\b", RegexOptions.IgnoreCase)]
    private static partial Regex StatRx();

    // nur ganze Wörter: „fehlerhaften“ ist kein Befund
    [GeneratedRegex(@"\b(?:Problem\w*|Fehler|errors?|corrupt\w*|\w*beschädig\w*|spotfix)\b", RegexOptions.IgnoreCase)]
    private static partial Regex BadWordRx();

    /// <summary>Beide Ausgaben gleichzeitig lesen (ein voller Puffer hielte chkdsk an); Abbrechen kehrt sofort zurück, auch wenn chkdsk noch läuft.</summary>
    public static Task<CheckResult> RunAsync(string letter, bool ntfs, IProgress<double>? progress, CancellationToken ct, IProgress<int>? stage = null, Action<Process>? started = null) =>
        RunToolAsync(Path.Combine(Environment.SystemDirectory, "chkdsk.exe"), Arguments(letter, ntfs), progress, ct, stage, started);

    /// <summary>Auch für Tests mit einem anderen Programm.</summary>
    public static async Task<CheckResult> RunToolAsync(string exe, string arguments, IProgress<double>? progress, CancellationToken ct, IProgress<int>? stage = null, Action<Process>? started = null)
    {
        var oem = ConsoleTool.Oem;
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
        // kommt doch eine Frage („J/N“), mit Nein antworten
        try { p.StandardInput.WriteLine("N"); p.StandardInput.Close(); } catch { }
        using var reg = ct.Register(() => { try { p.Kill(true); } catch { } });

        int lastPct = -1, lastStage = 0;
        // Standard- und Fehlerausgabe kommen gleichzeitig: ein später Block der einen darf den Balken nicht zurückwerfen
        bool Rises(ref int last, int now)
        {
            lock (output)
            {
                if (now <= last) return false;
                last = now;
                return true;
            }
        }
        async Task Pump(StreamReader reader)
        {
            var buf = new char[1024];
            string tail = "";
            int n;
            while ((n = await reader.ReadAsync(buf.AsMemory(), CancellationToken.None).ConfigureAwait(false)) > 0)
            {
                lock (output) output.Append(buf, 0, n);
                // „Gesamt: 1“ und „2 %“ können getrennt ankommen
                string text = tail + new string(buf, 0, n);
                tail = text.Length > 120 ? text[^120..] : text;
                var m = TotalRx().Matches(text);
                if (m.Count > 0 && int.TryParse(m[^1].Groups[1].Value, out int pct) && pct <= 100 && Rises(ref lastPct, pct))
                {
                    progress?.Report(pct / 100.0);
                }
                var s = StageRx().Matches(text);
                if (s.Count > 0 && int.TryParse(s[^1].Groups[1].Value, out int st) && Rises(ref lastStage, st))
                {
                    stage?.Report(st);
                }
            }
        }
        var done = Task.WhenAll(Pump(p.StandardOutput), Pump(p.StandardError));
        var cancelled = Task.Delay(Timeout.Infinite, ct);
        if (await Task.WhenAny(done, cancelled).ConfigureAwait(false) == cancelled)
        {
            // nicht auf chkdsk warten; aufräumen, sobald es beendet ist
            _ = done.ContinueWith(_ => p.Dispose(), TaskScheduler.Default);
            throw new OperationCanceledException(ct);
        }
        await done.ConfigureAwait(false);
        await p.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
        // das Beenden kann schneller sein als die Abbruch-Meldung; ein abgebrochener Lauf ist kein Ergebnis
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

    /// <summary>Rückgabewert: 0 keine Fehler, 2 nur Aufräumarbeiten, 3 Fehler gefunden oder nicht prüfbar.</summary>
    public static CheckResult Interpret(int code, string output)
    {
        string text = output.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(l => !TotalRx().IsMatch(l)).ToList();
        static bool Has(string s, params string[] words) => words.Any(w => s.Contains(w, StringComparison.OrdinalIgnoreCase));
        // bevorzugt „Windows hat … gefunden“, sonst die erste passende Zeile; nie die Statistik („0 KB in fehlerhaften Sektoren.“)
        var candidates = lines.Where(l => !StatRx().IsMatch(l) && BadWordRx().IsMatch(l)).ToList();
        string? verdict = candidates.FirstOrDefault(l => l.StartsWith("Windows ", StringComparison.OrdinalIgnoreCase)) ?? candidates.FirstOrDefault();
        bool noProblems = Has(text, "keine Probleme", "no problems", "keine Fehler", "found no");
        // zwischen „Probleme“ und „gefunden“ darf etwas stehen; dazu der Hinweis auf /F
        bool found = FoundRx().IsMatch(text) || FixHintRx().IsMatch(text) || Has(text, "beschädig", "corrupt", "spotfix");
        bool repaired = !noProblems && FixedRx().IsMatch(text) && !FixHintRx().IsMatch(text) && !Has(text, "offline", "spotfix");
        bool ok = noProblems || repaired || (code == 0 && !found);
        bool problems = !ok && found;
        string summary = repaired
            ? L.T("Windows hat kleine Fehler im Dateisystem gefunden und gleich behoben", "Windows found small errors in the file system and fixed them right away")
            : ok
            ? L.T("Keine Probleme im Dateisystem gefunden", "No problems found in the file system")
            : problems
                ? L.T("Windows hat Probleme im Dateisystem gefunden", "Windows found problems in the file system") + (verdict != null ? ": " + verdict : "")
                : L.T("Prüfung nicht möglich", "Check not possible") + (lines.Count > 0 ? ": " + lines[^1] : "");
        return new CheckResult(ok, problems, code, summary, text, problems && FixHintRx().IsMatch(text) && !Has(text, "spotfix"), repaired);
    }

    public static string RepairHint(string letter, bool system, bool full = false)
    {
        string option = full ? "/f" : "/spotfix";
        return system
            ? L.T($"Reparieren: in einer Eingabeaufforderung als Administrator „chkdsk {letter} {option}“ eingeben, die Reparatur läuft beim nächsten Neustart.",
                  $"To repair: run “chkdsk {letter} {option}” in an administrator command prompt, the repair runs at the next restart.")
            : full
                ? L.T($"Reparieren: in einer Eingabeaufforderung als Administrator „chkdsk {letter} /f“ eingeben (das Laufwerk ist so lange nicht erreichbar).",
                      $"To repair: run “chkdsk {letter} /f” in an administrator command prompt (the drive is unavailable meanwhile).")
                : L.T($"Reparieren: in einer Eingabeaufforderung als Administrator „chkdsk {letter} /spotfix“ eingeben (das Laufwerk ist dabei kurz nicht erreichbar).",
                      $"To repair: run “chkdsk {letter} /spotfix” in an administrator command prompt (the drive is briefly unavailable).");
    }
}
