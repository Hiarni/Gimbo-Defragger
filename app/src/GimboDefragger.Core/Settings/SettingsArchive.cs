using System.IO.Compression;
using System.Text.Json;

namespace GimboDefragger.Core.Settings;

/// <summary>Wiederherstellen erst beim nächsten Start (<see cref="ApplyPending"/>), sonst überschriebe das laufende Programm sie beim Beenden.</summary>
public static class SettingsArchive
{
    /// <summary>settings.json muss dabei sein.</summary>
    public static readonly string[] Files = ["settings.json", "history.json", "frag-history.json", "health-history.json"];

    private const long MaxEntry = 64L * 1024 * 1024;

    private static string PendingIn(string folder) => Path.Combine(folder, "restore-pending");

    /// <summary>
    /// Nur die eigenen Dateien (<see cref="Files"/>) und den leeren Ordner löschen, nie rekursiv und nie, was sonst darin liegt:
    /// der Ordner liegt, wo jedes Programm des Benutzers schreiben darf, und ein Löschen mit Adminrechten ließe sich sonst über
    /// untergeschobene Unterordner oder frei gewählte Dateinamen (zur rechten Zeit gegen eine Verknüpfung getauscht) in fremde
    /// Ordner umlenken. Liegt noch etwas Fremdes darin, bleibt der Ordner eben stehen.
    /// shortcut: wie beim Speichern der Einstellungen (<see cref="AppSettings.LinkOnPath"/>) bleibt ein Tausch des Ordners
    /// genau zwischen Prüfen und Löschen möglich; betroffen wären nur Dateien mit diesen vier Namen.
    /// </summary>
    private static void DeleteFlat(string dir)
    {
        foreach (var name in Files) File.Delete(Path.Combine(dir, name)); // eine Datei-Verknüpfung löscht File.Delete selbst, nicht ihr Ziel
        Directory.Delete(dir, recursive: false);
    }

    /// <summary>Erst fertig schreiben, dann an den Zielort.</summary>
    public static void Export(string zipPath, string? folder = null)
    {
        folder ??= AppSettings.Folder;
        string tmp = zipPath + ".tmp";
        // ein Rest eines abgebrochenen Sicherns blockierte sonst jedes weitere (Create legt nur neu an)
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

    /// <summary>So prüfen, wie Gimbo liest: richtige Form, keine leeren Einträge (sonst Absturz oder stiller Verlust).</summary>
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
    /// Für den nächsten Start bereitlegen; nur bekannte Dateien, settings.json muss lesbar sein, unlesbarer Verlauf wird übersprungen.
    /// Wirft <see cref="InvalidDataException"/>, wenn es keine Sicherung von Gimbo Defragger ist.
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
                // die Größe im ZIP-Verzeichnis kann lügen: beim Auspacken selbst begrenzen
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
                    // wie der nächste Start lesen: ein falscher Typ fiele sonst erst dort auf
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
        if (Directory.Exists(pending)) DeleteFlat(pending);
        AppSettings.RealDir(pending);
        try
        {
            foreach (var (name, bytes) in found)
                using (var fs = AppSettings.CreateFresh(Path.Combine(pending, name))) fs.Write(bytes);
        }
        catch
        {
            // halb bereitgelegt (z. B. Platte voll): nie liegen lassen, sonst spielte ein späterer Start sie ein
            DiscardPending(folder);
            throw;
        }
    }

    /// <summary>Beim Start vor dem Lesen der Einstellungen; <paramref name="failed"/>: Dateien, die sich nicht überschreiben ließen.</summary>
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
                // kurz gesperrt (Virenscanner): erneut versuchen; dauerhaft gesperrt: melden, die übrigen trotzdem einspielen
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

    /// <summary>Z. B. wenn der Neustart scheitert.</summary>
    public static void DiscardPending(string? folder = null)
    {
        string pending = PendingIn(folder ?? AppSettings.Folder);
        if (AppSettings.LinkOnPath(pending) != null) return;
        // kurz gesperrt (Virenscanner): noch einmal versuchen, sonst spielte ein späterer Start die Sicherung erneut ein
        for (int attempt = 1; attempt <= 4 && Directory.Exists(pending); attempt++)
        {
            try { DeleteFlat(pending); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // liegt Fremdes darin, bleibt der Ordner ohnehin stehen: nicht bei jedem Start warten
                if (Directory.Exists(pending) && !Directory.EnumerateFiles(pending).Any(f => Files.Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))) break;
                if (attempt < 4) Thread.Sleep(200);
            }
        }
    }
}
