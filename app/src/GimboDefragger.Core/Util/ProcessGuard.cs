using System.Collections;

namespace GimboDefragger.Core.Util;

/// <summary>Schutz des Prozesses mit Adminrechten vor dem, was ein Programm ohne Adminrechte vorab einstellen kann.</summary>
public static class ProcessGuard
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
}
