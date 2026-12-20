using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Automation;

/// <summary>Konsolenprogramme von Windows (schtasks, sc, fsutil, chkdsk, defrag) starten und ihre Ausgabe richtig lesen.</summary>
internal static class ConsoleTool
{
    [DllImport("kernel32.dll")]
    private static extern uint GetOEMCP();

    private static readonly Lazy<Encoding> OemLazy = new(() =>
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        try
        {
            // OEM-Codepage des Systems, nicht der App-Kultur (de-AT/en-GB haben 850, polnisches/russisches Windows schreibt 852/866)
            uint cp = GetOEMCP();
            if (cp == 65001) return new UTF8Encoding(false);
            if (cp > 0) return Encoding.GetEncoding((int)cp);
        }
        catch
        {
            // unten der Rückfall
        }
        try { return Encoding.GetEncoding(System.Globalization.CultureInfo.InstalledUICulture.TextInfo.OEMCodePage); }
        catch { return Encoding.Default; }
    });

    public static Encoding Oem => OemLazy.Value;

    /// <summary>Beide Ausgaben gleichzeitig lesen (ein voller Puffer hielte das Programm an); hängt es, wird es nach der Zeitgrenze beendet.</summary>
    public static (int Code, string Output) Run(string exe, string args, int timeoutMs = 30000)
    {
        try
        {
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, exe), args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Oem,
                StandardErrorEncoding = Oem,
            };
            using var p = Process.Start(psi)!;
            var stdout = p.StandardOutput.ReadToEndAsync();
            var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs))
            {
                try { p.Kill(true); } catch { }
                return (-1, TimeoutText(exe, timeoutMs));
            }
            p.WaitForExit(); // erst jetzt sind beide Ausgaben vollständig
            return (p.ExitCode, stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult());
        }
        catch (Exception ex)
        {
            return (-1, ex.Message);
        }
    }

    internal static string TimeoutText(string exe, int timeoutMs)
    {
        string name = Path.GetFileNameWithoutExtension(exe);
        int sec = Math.Max(1, (timeoutMs + 999) / 1000);
        return L.T($"{name}: Zeitüberschreitung ({sec} s)", $"{name}: timed out ({sec} s)");
    }
}
