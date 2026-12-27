using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Util;

/// <summary>
/// Ein Laufwerk optimiert nur ein Gimbo zugleich, auch wenn ein zweites Windows-Konto Gimbo offen hat (die Warteschlange im Programm
/// kennt nur die eigenen Läufe). Gesperrt ist eine offene Datei in dem Ordner, in den nur Administratoren schreiben: endet Gimbo, auch
/// durch einen Absturz, gibt Windows sie frei.
/// </summary>
public static class RunLock
{
    private const int SharingViolation = unchecked((int)0x80070020);

    /// <summary>Wartet, bis das Laufwerk frei ist (<paramref name="waiting"/> einmal, falls nicht gleich); null, wenn sich keine Sperre anlegen lässt: dann ohne.</summary>
    public static async Task<IDisposable?> TakeAsync(string volume, Action? waiting, CancellationToken ct, string? folder = null, int retryMs = 3000)
    {
        string file;
        try { file = Path.Combine(folder ?? AdminFolder.Ensure("GimboDefragger"), "lauf-" + string.Concat(volume.Where(char.IsAsciiLetterOrDigit)) + ".lock"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        while (true)
        {
            try { return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1); }
            catch (IOException ex) when (ex.HResult == SharingViolation) { }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
            waiting?.Invoke();
            waiting = null;
            await Task.Delay(retryMs, ct);
        }
    }
}
