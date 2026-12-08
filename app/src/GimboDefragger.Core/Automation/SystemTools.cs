using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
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
public static partial class SystemTools
{
    /// <summary>Geplante Aufgabe hinter "Laufwerke optimieren" (defragmentiert HDDs, TRIM für SSDs).</summary>
    public const string WindowsDefragTask = @"\Microsoft\Windows\Defrag\ScheduledDefrag";

    // beide Ausgaben gleichzeitig in der OEM-Codepage des Systems lesen; hängt ein Programm, wird es nach der Zeitgrenze beendet
    private static (int Code, string Output) Run(string exe, string args, int timeoutMs = 30000) => ConsoleTool.Run(exe, args, timeoutMs);

    private static bool IsDisabledText(string status) =>
        status.Contains("Deaktiviert", StringComparison.OrdinalIgnoreCase) || status.Contains("Disabled", StringComparison.OrdinalIgnoreCase);

    /// <summary>Ist die geplante Laufwerksoptimierung von Windows aktiv? null = nicht gefunden.</summary>
    public static bool? WindowsDefragEnabled()
    {
        if (TaskEnabled(WindowsDefragTask) is { } on) return on;
        var (code, o) = Run("schtasks.exe", $"/Query /TN \"{WindowsDefragTask}\" /FO CSV /NH");
        if (code != 0) return null;
        return !IsDisabledText(o);
    }

    /// <summary>
    /// Ist eine geplante Aufgabe eingeschaltet? Liest das XML der Aufgabe, weil die Status-Spalte von schtasks in der
    /// Sprache von Windows steht (nur „Deaktiviert“/„Disabled“ wären erkennbar). null = nicht lesbar.
    /// </summary>
    public static bool? TaskEnabled(string name) => ScheduleCheck.ReadTask(name) is { } xml ? EnabledInXml(xml) : null;

    /// <summary>&lt;Settings&gt;&lt;Enabled&gt; aus dem XML einer Aufgabe; fehlt das Element, ist die Aufgabe an.</summary>
    internal static bool? EnabledInXml(string xml)
    {
        try
        {
            var doc = System.Xml.Linq.XDocument.Parse(xml);
            var ns = doc.Root?.Name.Namespace ?? System.Xml.Linq.XNamespace.None;
            var settings = doc.Root?.Element(ns + "Settings");
            if (settings == null) return true;
            string? v = settings.Element(ns + "Enabled")?.Value.Trim();
            return v == null || !v.Equals("false", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Geplante Aufgabe an- oder abschalten. Rückgabe: Fehlertext oder null.</summary>
    public static string? SetTask(string name, bool enabled)
    {
        var (code, o) = Run("schtasks.exe", $"/Change /TN \"{name}\" {(enabled ? "/ENABLE" : "/DISABLE")}");
        return code == 0 ? null : o.Trim();
    }

    /// <summary>
    /// Dienst abschalten (deaktiviert und angehalten) bzw. wieder einschalten. startType: der Starttyp von vor dem Abschalten
    /// (<see cref="ServiceStartType"/>: "auto", "delayed-auto" oder "demand"), ohne Angabe "demand" (manuell). Startet der
    /// Dienst wieder automatisch, wird er auch gleich gestartet statt erst nach dem nächsten Neustart.
    /// </summary>
    public static string? SetService(string name, bool enabled, string? startType = null)
    {
        string start = !enabled ? "disabled" : startType is "auto" or "delayed-auto" or "demand" ? startType : "demand";
        var (code, o) = Run("sc.exe", $"config \"{name}\" start= {start}");
        if (!enabled) Run("sc.exe", $"stop \"{name}\"");
        else if (code == 0 && start is "auto" or "delayed-auto") Run("sc.exe", $"start \"{name}\"");
        return code == 0 ? null : o.Trim();
    }

    /// <summary>Starttyp eines Dienstes ("auto", "delayed-auto", "demand", "disabled"), null wenn unbekannt. Vor dem Abschalten merken.</summary>
    public static string? ServiceStartType(string name)
    {
        var (code, o) = Run("sc.exe", $"qc \"{name}\"");
        return code == 0 ? ParseStartType(o) : null;
    }

    [GeneratedRegex(@"\b(\d)\s+(?:BOOT_START|SYSTEM_START|AUTO_START|DEMAND_START|DISABLED)\b(.*)", RegexOptions.IgnoreCase)]
    private static partial Regex StartTypeRx();

    /// <summary>Starttyp aus der Ausgabe von „sc qc“: die Zahl ist unabhängig von der Sprache (2 automatisch, 3 manuell, 4 deaktiviert).</summary>
    internal static string? ParseStartType(string scQcOutput)
    {
        var m = StartTypeRx().Match(scQcOutput);
        if (!m.Success) return null;
        return m.Groups[1].Value switch
        {
            "2" => m.Groups[2].Value.Contains("DELAYED", StringComparison.OrdinalIgnoreCase) ? "delayed-auto" : "auto",
            "3" => "demand",
            "4" => "disabled",
            "0" => "boot",
            "1" => "system",
            _ => null,
        };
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
                // Status-Spalte ist übersetzt: wenn möglich den Zustand aus dem XML der Aufgabe lesen
                list.Add(new ForeignDefragger("task", name, display, TaskEnabled(name) ?? !IsDisabledText(status)));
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

    /// <summary>
    /// MFT-Reserve in Schritten zu etwa 200 MB (1 = 200 MB Standard … 4 = 800 MB; Startgröße von MFT plus Reserve, gilt je
    /// Laufwerk beim Einbinden), null wenn unbekannt oder ein anderer Wert gesetzt ist.
    /// </summary>
    public static int? MftZone()
    {
        var (code, o) = Run("fsutil.exe", "behavior query mftzone");
        return code == 0 ? ParseMftZone(o) : null;
    }

    [GeneratedRegex(@"=\s*(\d+)")]
    private static partial Regex AssignedNumberRx();

    [GeneratedRegex(@"\b(\d+)\b")]
    private static partial Regex NumberRx();

    /// <summary>Wert aus „MftZone = 2“ als ganze Zahl (nicht nur die erste Ziffer: 10 ist nicht 1).</summary>
    internal static int? ParseMftZone(string output)
    {
        var m = AssignedNumberRx().Match(output);
        if (!m.Success) m = NumberRx().Match(output);
        if (!m.Success || !int.TryParse(m.Groups[1].Value, out int v)) return null;
        return v is >= 0 and <= 4 ? Math.Max(1, v) : null; // 0 = nicht gesetzt, also Standard
    }

    /// <summary>MFT-Reserve setzen (wirkt nach dem nächsten Neustart). Rückgabe: Fehlertext oder null.</summary>
    public static string? SetMftZone(int value)
    {
        var (code, o) = Run("fsutil.exe", $"behavior set mftzone {Math.Clamp(value, 1, 4)}");
        return code == 0 ? null : o.Trim();
    }
}
