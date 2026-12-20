using System.Text;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>Erst vollständig auf die Platte, dann ersetzen (vorige Fassung als „.bak“): nach einem Stromausfall wäre die Datei sonst leer oder voller Nullen.</summary>
internal static class SafeFile
{
    public static string BackupOf(string path) => path + ".bak";

    /// <summary>
    /// Ersatzweise die Sicherung. damaged: eine Datei war unlesbar, auch wenn die Sicherung half; dann vor dem Schreiben <see cref="KeepDamaged"/>
    /// aufrufen, sonst wandert die vielleicht neuere Hauptdatei in die Sicherung und wird beim übernächsten Schreiben spurlos überschrieben.
    /// </summary>
    public static T? Load<T>(string path, Func<string, T?> parse, out bool damaged) where T : class
    {
        damaged = false;
        bool any = false;
        foreach (var f in new[] { path, BackupOf(path) })
        {
            try
            {
                if (!File.Exists(f)) continue;
                any = true;
                // kurz gesperrt (Virenscanner): erneut versuchen, statt mit der älteren Sicherung den neuesten Eintrag zu verlieren
                if (parse(Settings.AppSettings.ReadShared(f)) is { } v) return v;
            }
            catch
            {
                // beschädigt oder gerade nicht lesbar: nächste Fassung versuchen
            }
            damaged = true;
        }
        damaged = any;
        return null;
    }

    /// <summary>Als „.defekt-Zeit“ beiseitelegen, damit nichts spurlos überschrieben wird.</summary>
    public static void KeepDamaged(string path)
    {
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        if (AppSettings.LinkOnPath(path) != null) return;
        foreach (var f in new[] { path, BackupOf(path) })
        {
            string to = f + ".defekt-" + stamp;
            if (AppSettings.LinkOnPath(f) != null || AppSettings.LinkOnPath(to) != null) continue; // nie durch eine Datei-Verknüpfung
            try { if (File.Exists(f)) AppSettings.CopyFresh(f, to); } catch { }
        }
    }

    /// <summary>dropOld: abgelaufene Einträge entfernt; dann bekommt auch die Sicherung die gekürzte Fassung, sonst blieben sie dort liegen.</summary>
    public static void Write(string path, string text, bool dropOld = false)
    {
        WriteCore(path, text);
        if (dropOld)
        {
            try { AppSettings.ThrowIfLinked(BackupOf(path)); AppSettings.CopyFresh(path, BackupOf(path)); } catch { }
        }
    }

    private static void WriteCore(string path, string text)
    {
        AppSettings.RealDir(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string tmp = path + ".tmp";
        AppSettings.ThrowIfLinked(tmp);
        AppSettings.ThrowIfLinked(path);
        using (var fs = AppSettings.CreateFresh(tmp))
        {
            var bytes = new UTF8Encoding(false).GetBytes(text);
            fs.Write(bytes, 0, bytes.Length);
            fs.Flush(true);
        }
        if (File.Exists(path))
        {
            try
            {
                File.Replace(tmp, path, BackupOf(path), ignoreMetadataErrors: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
            {
                // z. B. Dateisystem ohne Ersetzen: unten einfach verschieben
            }
        }
        File.Move(tmp, path, true);
    }

    /// <summary>Samt Sicherung und „.defekt-…“-Fassungen.</summary>
    public static void Delete(string path)
    {
        if (AppSettings.LinkOnPath(path) != null) return; // nie durch eine Verknüpfung woanders löschen
        try { File.Delete(path); } catch { }
        try { File.Delete(BackupOf(path)); } catch { }
        try
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(path))!;
            if (Directory.Exists(dir))
                foreach (var f in Directory.GetFiles(dir, Path.GetFileName(path) + "*.defekt-*"))
                    try { File.Delete(f); } catch { }
        }
        catch
        {
            // Ordner nicht lesbar: dann bleiben die Kopien
        }
    }
}
