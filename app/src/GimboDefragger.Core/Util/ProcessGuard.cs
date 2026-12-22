using System.Collections;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace GimboDefragger.Core.Util;

/// <summary>Schutz des Prozesses mit Adminrechten vor dem, was ein Programm ohne Adminrechte vorab einstellen kann.</summary>
public static partial class ProcessGuard
{
    /// <summary>
    /// WEBVIEW2_*-Variablen (z. B. aus HKCU\Environment) gehen den Einstellungen im Code vor: Browserordner (fremde DLL),
    /// Browser-Schalter, Datenordner. Das Berichtsfenster läuft mit Adminrechten, also vor dem ersten WebView2-Aufruf leeren.
    /// </summary>
    public static int ClearWebView2Environment()
    {
        int n = 0;
        foreach (DictionaryEntry e in Environment.GetEnvironmentVariables())
        {
            if (e.Key is not string name || !name.StartsWith("WEBVIEW2_", StringComparison.OrdinalIgnoreCase)) continue;
            Environment.SetEnvironmentVariable(name, null);
            n++;
        }
        return n;
    }

    /// <summary>
    /// Wirklicher Pfad hinter Verknüpfungen (z. B. eine portable EXE, über eine Junction gestartet); vor <see cref="EnableRedirectionGuard"/>
    /// aufrufen, danach ließe sich eine vom Benutzer angelegte Verknüpfung nicht mehr öffnen. Im Zweifel der Pfad wie gegeben.
    /// </summary>
    public static unsafe string FinalPath(string path)
    {
        try
        {
            using var h = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            char* buf = stackalloc char[1024];
            uint n = GetFinalPathNameByHandle(h, buf, 1024, 0);
            if (n == 0 || n >= 1024) return path;
            string p = new(buf, 0, (int)n);
            if (p.StartsWith(@"\\?\UNC\", StringComparison.Ordinal)) return @"\\" + p[8..];
            return p.StartsWith(@"\\?\", StringComparison.Ordinal) ? p[4..] : p;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return path;
        }
    }

    [LibraryImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", SetLastError = true)]
    private static unsafe partial uint GetFinalPathNameByHandle(SafeFileHandle file, char* buffer, uint length, uint flags);

    private const int ProcessRedirectionTrustPolicy = 16;

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetProcessMitigationPolicy(int policy, ref uint buffer, nuint length);

    /// <summary>
    /// RedirectionGuard: keinem Abzweig folgen, den ein Benutzer ohne Adminrechte angelegt hat. Einstellungen, Verlauf, Berichte
    /// und Bilder liegen im Profil des Benutzers; ein dort untergeschobener Abzweig auf „\RPC Control“ lenkte sonst Löschen und
    /// Anlegen mit festen Namen auf beliebige Systemdateien um. Ältere Windows kennen die Richtlinie nicht: dann false.
    /// </summary>
    public static bool EnableRedirectionGuard()
    {
        uint enforce = 1;
        try { GuardMissing = !SetProcessMitigationPolicy(ProcessRedirectionTrustPolicy, ref enforce, sizeof(uint)); }
        catch (EntryPointNotFoundException) { GuardMissing = true; }
        return !GuardMissing;
    }

    /// <summary>Der Schutz ließ sich nicht einschalten (Windows 10): dann keine Aufgaben, die Gimbo still mit Adminrechten starten.</summary>
    public static bool GuardMissing { get; internal set; }
}
