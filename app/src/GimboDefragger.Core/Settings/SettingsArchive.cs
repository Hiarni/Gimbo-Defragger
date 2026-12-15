using System.IO.Compression;
using System.Text.Json;

namespace GimboDefragger.Core.Settings;

/// <summary>
/// Einstellungen samt Verlauf in einer ZIP-Datei sichern und daraus wiederherstellen. Die Wiederherstellung wird erst beim
/// nächsten Start eingespielt (<see cref="ApplyPending"/>), sonst überschriebe das laufende Programm sie beim Beenden mit seinem Stand.
/// </summary>
public static class SettingsArchive
{
    /// <summary>Was in die Sicherung gehört (alles unter %APPDATA%\GimboDefragger); settings.json muss dabei sein.</summary>
    public static readonly string[] Files = ["settings.json", "history.json", "frag-history.json", "health-history.json"];

    private const long MaxEntry = 64L * 1024 * 1024;

    private static string PendingIn(string folder) => Path.Combine(folder, "restore-pending");

    /// <summary>Vorhandene Dateien aus <paramref name="folder"/> in eine ZIP-Datei schreiben (erst fertig, dann an den Zielort).</summary>
    public static void Export(string zipPath, string? folder = null)
    {
        folder ??= AppSettings.Folder;
        string tmp = zipPath + ".tmp";
        // ein Rest eines abgebrochenen Sicherns blockierte sonst jedes weitere (ZipArchiveMode.Create legt nur neu an)
        File.Delete(tmp);
        try
        {
            using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
            {
                foreach (var name in Files)
                {
                    string src = Path.Combine(folder, name);
                    // eine Verknüpfung könnte auf eine Datei nur für Admins zeigen: deren Inhalt nicht in die ZIP holen
                    if (!File.Exists(src) || AppSettings.LinkOnPath(src) != null) continue;
                    using var from = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    using var to = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
                    from.CopyTo(to);
                }
            }
            File.Move(tmp, zipPath, overwrite: true);
        }
        catch
        {
            try { File.Delete(tmp); } catch { }
            throw;
        }
    }

    /// <summary>Verlauf so prüfen, wie Gimbo ihn liest: richtige Form und keine leeren Einträge (sonst Absturz oder stiller Verlust).</summary>
    private static bool ReadsAsHistory(string name, byte[] bytes)
    {
        try
        {
            return name switch
            {
                "history.json" => JsonSerializer.Deserialize<List<JsonElement>>(bytes) is not null,
                "frag-history.json" => JsonSerializer.Deserialize<Dictionary<string, List<Automation.FragPoint>>>(bytes) is { } f && f.Values.All(l => l != null && l.All(p => p != null)),
                _ => JsonSerializer.Deserialize<Dictionary<string, List<Health.HealthSample>>>(bytes) is { } h && h.Values.All(l => l != null && l.All(p => p != null)),
            };
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException) { return false; }
    }

    /// <summary>
    /// Sicherung prüfen und zum Einspielen beim nächsten Start bereitlegen. Nur bekannte Dateien; settings.json muss sich als
    /// Einstellungen lesen lassen, ein unlesbarer Verlauf wird übersprungen (der vorhandene bleibt).
    /// Wirft <see cref="InvalidDataException"/>, wenn die Datei keine Sicherung von Gimbo Defragger ist.
    /// </summary>
    public static void Stage(string zipPath, string? folder = null)
    {
        folder ??= AppSettings.Folder;
        var found = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        using (var zip = ZipFile.OpenRead(zipPath))
        {
            foreach (var e in zip.Entries)
            {
                string? name = Files.FirstOrDefault(f => f.Equals(e.FullName, StringComparison.OrdinalIgnoreCase));
                if (name == null) continue; // fremde Einträge (auch mit Pfad) nie auspacken
                if (e.Length > MaxEntry) throw new InvalidDataException(name);
                using var ms = new MemoryStream();
                // die Größe im Verzeichnis der ZIP kann lügen: beim Auspacken selbst begrenzen
                var buf = new byte[81920];
                using (var s = e.Open())
                    for (int r; (r = s.Read(buf)) > 0;)
                    {
                        ms.Write(buf, 0, r);
                        if (ms.Length > MaxEntry) throw new InvalidDataException(name);
                    }
                var bytes = ms.ToArray();
                if (name == "settings.json")
                {
                    // so prüfen, wie der nächste Start liest: ein falscher Typ (z. B. Text statt Zahl) fiele sonst erst dort auf
                    try
                    {
                        if (JsonSerializer.Deserialize<AppSettings>(bytes, AppSettings.Json) is null) throw new InvalidDataException(name);
                    }
                    catch (Exception ex) when (ex is JsonException or NotSupportedException) { throw new InvalidDataException(name); }
                }
                else if (!ReadsAsHistory(name, bytes)) continue; // kaputter Verlauf in der Sicherung: nicht die ganze Sicherung verwerfen
                found[name] = bytes;
            }
        }
        if (!found.ContainsKey("settings.json")) throw new InvalidDataException("settings.json");

        string pending = PendingIn(folder);
        AppSettings.ThrowIfLinked(pending);
        if (Directory.Exists(pending)) Directory.Delete(pending, recursive: true);
        AppSettings.RealDir(pending);
        try
        {
            foreach (var (name, bytes) in found) File.WriteAllBytes(Path.Combine(pending, name), bytes);
        }
        catch
        {
            // halb bereitgelegt (z. B. Platte voll): nie liegen lassen, sonst spielte ein späterer Start sie ein
            DiscardPending(folder);
            throw;
        }
    }

    /// <summary>
    /// Beim Start, bevor die Einstellungen gelesen werden: bereitgelegte Wiederherstellung einspielen. True, wenn etwas
    /// eingespielt wurde; <paramref name="failed"/> nennt die Dateien, die sich nicht überschreiben ließen (z. B. gesperrt).
    /// </summary>
    public static bool ApplyPending(string? folder, out List<string> failed)
    {
        folder ??= AppSettings.Folder;
        failed = [];
        string pending = PendingIn(folder);
        if (!Directory.Exists(pending)) return false;
        AppSettings.ThrowIfLinked(pending); // auch der Ordner darüber: nie durch eine Verknüpfung woanders hin kopieren
        bool any = false;
        try
        {
            foreach (var name in Files)
            {
                string src = Path.Combine(pending, name);
                if (!File.Exists(src)) continue; // fehlt in der Sicherung: vorhandenen Verlauf behalten
                string dest = Path.Combine(folder, name);
                // nie durch eine Verknüpfung kopieren (Systemdatei überschreiben oder eine geschützte Datei auslesen)
                if (AppSettings.LinkOnPath(src) != null || AppSettings.LinkOnPath(dest) != null) { failed.Add(name); continue; }
                // eine kurz gesperrte Datei (Virenscanner) noch einmal versuchen, eine dauerhaft gesperrte melden, die übrigen trotzdem einspielen
                for (int attempt = 1; ; attempt++)
                {
                    try
                    {
                        AppSettings.CopyFresh(src, dest);
                        any = true;
                        break;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        if (attempt == 4) { failed.Add(name); break; }
                        Thread.Sleep(200);
                    }
                }
            }
        }
        finally
        {
            // nie liegen lassen: sonst überschriebe ein späterer Start neuere Einstellungen und Verlauf
            DiscardPending(folder);
        }
        return any;
    }

    /// <summary>Bereitgelegte Wiederherstellung verwerfen (z. B. wenn der Neustart scheitert).</summary>
    public static void DiscardPending(string? folder = null)
    {
        string pending = PendingIn(folder ?? AppSettings.Folder);
        if (AppSettings.LinkOnPath(pending) != null) return;
        // kurz gesperrt (Virenscanner): noch einmal versuchen, sonst spielte ein späterer Start die Sicherung erneut ein
        for (int attempt = 1; attempt <= 4 && Directory.Exists(pending); attempt++)
        {
            try { Directory.Delete(pending, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { if (attempt < 4) Thread.Sleep(200); }
        }
    }
}
