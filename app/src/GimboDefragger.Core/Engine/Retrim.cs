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
    [GeneratedRegex(@"(\d{1,3})\s?%")]
    private static partial Regex PercentRx();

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
        if (!ok) return null;
        // "Fragmentierter Speicherplatz insgesamt = 43%" bzw. "Total fragmented space = 43%"
        foreach (var line in output.Split('\n'))
        {
            if (line.IndexOf("ragment", StringComparison.OrdinalIgnoreCase) < 0 || line.IndexOf('=') < 0) continue;
            var m = PercentRx().Match(line[line.IndexOf('=')..]);
            if (m.Success && int.TryParse(m.Groups[1].Value, out int pct)) return pct / 100.0;
        }
        return null;
    }

    private static async Task<(bool Ok, string Output)> DefragAsync(string letter, string args, IProgress<double>? progress, CancellationToken ct)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var psi = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "defrag.exe"),
            Arguments = $"{letter.TrimEnd('\\')} {args}",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage),
        };
        using var p = new Process { StartInfo = psi };
        var output = new StringBuilder();
        p.Start();
        using var reg = ct.Register(() => { try { p.Kill(true); } catch { } });
        var buf = new char[256];
        var reader = p.StandardOutput;
        int n;
        while ((n = await reader.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
        {
            var chunk = new string(buf, 0, n);
            output.Append(chunk);
            foreach (Match m in PercentRx().Matches(chunk))
                if (int.TryParse(m.Groups[1].Value, out int pct) && pct <= 100) progress?.Report(pct / 100.0);
        }
        output.Append(await p.StandardError.ReadToEndAsync(ct).ConfigureAwait(false));
        await p.WaitForExitAsync(ct).ConfigureAwait(false);
        return (p.ExitCode == 0, output.ToString().Replace("\r\n", "\n").Replace('\r', '\n'));
    }
}

/// <summary>Windows erlaubt auf diesem Laufwerk keinen Zugriff für Defragmentierprogramme (z. B. Xbox-Spielefilter).</summary>
public sealed class VolumeBlockedException(string message) : Exception(message);
