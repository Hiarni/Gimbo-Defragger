using System.Collections;
using System.Runtime.InteropServices;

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
        try { return SetProcessMitigationPolicy(ProcessRedirectionTrustPolicy, ref enforce, sizeof(uint)); }
        catch (EntryPointNotFoundException) { return false; }
    }
}
