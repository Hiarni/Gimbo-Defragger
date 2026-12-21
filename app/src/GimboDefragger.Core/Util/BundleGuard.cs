namespace GimboDefragger.Core.Util;

/// <summary>
/// Die Einzel-EXE entpackt ihre nativen DLLs (WPF, WebView2) beim Start, ohne Vorgabe nach %TEMP%\.net. Dort kann jedes Programm
/// des Benutzers sie tauschen, und Gimbo lädt sie mit Adminrechten. Den Ort liest der .NET-Host nur beim Start aus der Umgebung,
/// deshalb startet sich Gimbo dafür einmal mit einem Ordner nur für Administratoren neu.
/// </summary>
public static class BundleGuard
{
    public const string Variable = "DOTNET_BUNDLE_EXTRACT_BASE_DIR";

    /// <summary>Gegen eine Schleife, falls der Host den Ort doch nicht übernimmt.</summary>
    public const string Marker = "GIMBO_DEFRAGGER_RELAUNCHED";

    public static bool NeedsRelaunch(bool singleFile, bool elevated, string? current, string target, bool relaunched) =>
        singleFile && elevated && !relaunched && !SamePath(current, target);

    private static bool SamePath(string? a, string b)
    {
        if (string.IsNullOrWhiteSpace(a)) return false;
        try
        {
            return string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false; // unbrauchbarer Wert aus der Umgebung des Benutzers: durch den eigenen ersetzen
        }
    }
}
