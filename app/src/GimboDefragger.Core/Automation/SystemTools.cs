using System.Diagnostics;
using System.Text;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Automation;

/// <summary>Eine geplante Aufgabe oder ein Dienst eines anderen Defragmentierers.</summary>
public sealed record ForeignDefragger(string Kind, string Name, string Display, bool Enabled)
{
    public bool IsWindows => Name.Equals(SystemTools.WindowsDefragTask, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Windows-Werkzeuge rund ums Defragmentieren: geplante Laufwerksoptimierung von Windows und anderer Programme
/// abschalten, Start-Layout neu erstellen lassen, MFT-Reserve einstellen.
/// </summary>
public static class SystemTools
{
    /// <summary>Geplante Aufgabe hinter "Laufwerke optimieren" (defragmentiert HDDs, TRIM für SSDs).</summary>
    public const string WindowsDefragTask = @"\Microsoft\Windows\Defrag\ScheduledDefrag";

    private static (int Code, string Output) Run(string exe, string args, int timeoutMs = 30000)
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, exe), args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage),
            };
            using var p = Process.Start(psi)!;
            string o = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
            p.WaitForExit(timeoutMs);
            return (p.HasExited ? p.ExitCode : -1, o);
        }
        catch (Exception ex)
        {
            return (-1, ex.Message);
        }
    }

    private static bool IsDisabledText(string status) =>
        status.Contains("Deaktiviert", StringComparison.OrdinalIgnoreCase) || status.Contains("Disabled", StringComparison.OrdinalIgnoreCase);

    /// <summary>Ist die geplante Laufwerksoptimierung von Windows aktiv? null = nicht gefunden.</summary>
    public static bool? WindowsDefragEnabled()
    {
        var (code, o) = Run("schtasks.exe", $"/Query /TN \"{WindowsDefragTask}\" /FO CSV /NH");
        if (code != 0) return null;
        return !IsDisabledText(o);
    }

    /// <summary>Geplante Aufgabe an- oder abschalten. Rückgabe: Fehlertext oder null.</summary>
    public static string? SetTask(string name, bool enabled)
    {
        var (code, o) = Run("schtasks.exe", $"/Change /TN \"{name}\" {(enabled ? "/ENABLE" : "/DISABLE")}");
        return code == 0 ? null : o.Trim();
    }

    /// <summary>Dienst auf "manuell" bzw. "deaktiviert" stellen (und beim Abschalten anhalten).</summary>
    public static string? SetService(string name, bool enabled)
    {
        var (code, o) = Run("sc.exe", $"config \"{name}\" start= {(enabled ? "demand" : "disabled")}");
        if (!enabled) Run("sc.exe", $"stop \"{name}\"");
        return code == 0 ? null : o.Trim();
    }

    /// <summary>Andere Defragmentierer: geplante Aufgaben und Dienste mit "defrag" im Namen (ohne Windows-Dienst und Gimbo).</summary>
    public static List<ForeignDefragger> FindOthers()
    {
        var list = new List<ForeignDefragger>();
        var (code, o) = Run("schtasks.exe", "/Query /FO CSV /NH", 60000);
        if (code == 0)
        {
            foreach (var line in o.Split('\n'))
            {
                var cols = SplitCsv(line);
                if (cols.Count < 3) continue;
                string name = cols[0], status = cols[2];
                if (!name.Contains("defrag", StringComparison.OrdinalIgnoreCase) && !name.Contains("optimiz", StringComparison.OrdinalIgnoreCase)) continue;
                if (name.StartsWith(WindowsTasks.Folder, StringComparison.OrdinalIgnoreCase)) continue;
                if (name.StartsWith(@"\Microsoft\", StringComparison.OrdinalIgnoreCase) && !name.Equals(WindowsDefragTask, StringComparison.OrdinalIgnoreCase)) continue;
                if (list.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;
                string display = name.Equals(WindowsDefragTask, StringComparison.OrdinalIgnoreCase)
                    ? L.T("Windows: Laufwerke optimieren (Zeitplan)", "Windows: Optimize drives (schedule)")
                    : name.TrimStart('\\');
                list.Add(new ForeignDefragger("task", name, display, !IsDisabledText(status)));
            }
        }
        var (scode, so) = Run("sc.exe", "query type= service state= all bufsize= 65535", 60000);
        if (scode == 0)
        {
            string? svc = null;
            foreach (var raw in so.Split('\n'))
            {
                var line = raw.Trim();
                if (line.StartsWith("SERVICE_NAME:", StringComparison.OrdinalIgnoreCase)) svc = line[13..].Trim();
                else if (svc != null && line.StartsWith("DISPLAY_NAME:", StringComparison.OrdinalIgnoreCase))
                {
                    string disp = line[13..].Trim();
                    // defragsvc ist Windows' eigener Optimierungsdienst: wird für TRIM gebraucht und bleibt
                    if ((svc.Contains("defrag", StringComparison.OrdinalIgnoreCase) || disp.Contains("defrag", StringComparison.OrdinalIgnoreCase))
                        && !svc.Equals("defragsvc", StringComparison.OrdinalIgnoreCase))
                        list.Add(new ForeignDefragger("service", svc, disp, ServiceEnabled(svc)));
                    svc = null;
                }
            }
        }
        return list.OrderBy(x => x.IsWindows ? 0 : 1).ThenBy(x => x.Display).ToList();
    }

    private static bool ServiceEnabled(string name)
    {
        var (_, o) = Run("sc.exe", $"qc \"{name}\"");
        return !o.Contains("DISABLED", StringComparison.OrdinalIgnoreCase);
    }

    private static List<string> SplitCsv(string line)
    {
        var res = new List<string>();
        var sb = new StringBuilder();
        bool q = false;
        foreach (char c in line.TrimEnd('\r'))
        {
            if (c == '"') { q = !q; continue; }
            if (c == ',' && !q) { res.Add(sb.ToString()); sb.Clear(); continue; }
            sb.Append(c);
        }
        res.Add(sb.ToString());
        return res;
    }

    /// <summary>
    /// Windows das Start-Layout (Prefetch\Layout.ini) neu erstellen lassen: führt die anstehenden Leerlaufaufgaben sofort aus.
    /// Kann einige Minuten dauern.
    /// </summary>
    public static Task RefreshBootLayoutAsync(CancellationToken ct) => Task.Run(() =>
    {
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "rundll32.exe"), "advapi32.dll,ProcessIdleTasks") { UseShellExecute = false, CreateNoWindow = true };
        using var p = Process.Start(psi)!;
        while (!p.WaitForExit(500))
            if (ct.IsCancellationRequested) { try { p.Kill(); } catch { } return; }
    }, ct);

    /// <summary>MFT-Reserve (1 = 12,5 % Standard … 4 = 50 %), null wenn unbekannt.</summary>
    public static int? MftZone()
    {
        var (code, o) = Run("fsutil.exe", "behavior query mftzone");
        if (code != 0) return null;
        var digits = o.Where(char.IsDigit).ToArray();
        return digits.Length > 0 && int.TryParse(digits[0].ToString(), out int v) && v is >= 0 and <= 4 ? Math.Max(1, v) : null;
    }

    /// <summary>MFT-Reserve setzen (wirkt nach dem nächsten Neustart). Rückgabe: Fehlertext oder null.</summary>
    public static string? SetMftZone(int value)
    {
        var (code, o) = Run("fsutil.exe", $"behavior set mftzone {Math.Clamp(value, 1, 4)}");
        return code == 0 ? null : o.Trim();
    }
}
