namespace GimboDefragger.Core.Automation;

/// <summary>
/// Aufgaben starten Gimbo über den eingebetteten Starter (app\starter): er entfernt die .NET-Variablen des Benutzers (DOTNET_*, COMPlus_*,
/// CORECLR_*), die sonst mit Adminrechten wirken, bevor Gimbo selbst etwas tun kann. Ein Bau ohne MSVC hat keinen: dann die EXE direkt.
/// </summary>
public static class Starter
{
    public const string Name = "Gimbo Defragger Start.exe";

    internal static readonly byte[]? Embedded = Load();

    // Autostart, Zeitplan und Fortsetzen tragen ihre Aufgaben gleichzeitig ein: das Ersetzen scheitert, solange ein anderer Thread liest
    private static readonly object Sync = new();

    private static byte[]? Load()
    {
        using var s = typeof(Starter).Assembly.GetManifestResourceStream("GimboDefragger.Starter.exe");
        if (s == null) return null;
        var b = new byte[s.Length];
        s.ReadExactly(b);
        return b;
    }

    /// <summary>Was die Aufgabe für diese EXE startet.</summary>
    public static string CommandFor(string exe) => CommandFor(exe, Embedded);

    internal static string CommandFor(string exe, byte[]? starter) =>
        starter == null ? exe : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(exe))!, Name);

    /// <summary>Liegt der Starter dieser Version neben der EXE (oder gibt es keinen)?</summary>
    public static bool Current(string exe) => Current(exe, Embedded);

    internal static bool Current(string exe, byte[]? starter)
    {
        if (starter == null) return true;
        try
        {
            var path = CommandFor(exe, starter);
            lock (Sync) return File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(starter);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Legt den Starter neben die EXE (nur unter „Programme“ aufrufen) und gibt den Befehl für die Aufgabe; scheitert das, eine Ausnahme statt die EXE direkt.</summary>
    public static string Provide(string exe) => Provide(exe, Embedded);

    internal static string Provide(string exe, byte[]? starter)
    {
        var path = CommandFor(exe, starter);
        if (starter == null) return path;
        lock (Sync) return Write(exe, path, starter);
    }

    private static string Write(string exe, string path, byte[] starter)
    {
        if (Current(exe, starter)) return path;
        // erst daneben schreiben, dann ersetzen: ein halb geschriebener Starter startete nichts (Reste räumt CleanupOld weg)
        var tmp = Path.Combine(Path.GetDirectoryName(path)!, $".gimbo-update-start-{Guid.NewGuid():N}");
        try
        {
            File.WriteAllBytes(tmp, starter);
            File.Move(tmp, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(tmp); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return path;
    }
}
