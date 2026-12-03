using GimboDefragger.Core.Util;
using Microsoft.Win32;

namespace GimboDefragger.Core.Automation;

/// <summary>
/// Kontextmenü des Explorers (nur für den eigenen Benutzer, unter HKCU): „Mit Gimbo defragmentieren“ an Dateien und Ordnern,
/// „Mit Gimbo optimieren“ an Laufwerken. Unter Windows 11 steht es unter „Weitere Optionen anzeigen“.
/// </summary>
public static class ExplorerMenu
{
    private const string Verb = "GimboDefragger";

    private static readonly string[] FileKeys = [@"Software\Classes\*\shell\" + Verb, @"Software\Classes\Directory\shell\" + Verb];
    private const string DriveKey = @"Software\Classes\Drive\shell\" + Verb;

    public static bool IsInstalled()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(FileKeys[0] + @"\command");
            return k != null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Einträge setzen oder entfernen. Rückgabe: Fehlertext oder null.</summary>
    public static string? Set(bool on, string exePath)
    {
        try
        {
            foreach (var key in FileKeys.Append(DriveKey)) Registry.CurrentUser.DeleteSubKeyTree(key, false);
            if (!on || exePath.Length == 0) return null;
            foreach (var key in FileKeys)
                Write(key, L.T("Mit Gimbo defragmentieren", "Defragment with Gimbo"), exePath, $"\"{exePath}\" --files \"%1\"");
            Write(DriveKey, L.T("Mit Gimbo optimieren", "Optimize with Gimbo"), exePath, $"\"{exePath}\" --optimize \"%1\"");
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private static void Write(string key, string text, string exe, string command)
    {
        using var k = Registry.CurrentUser.CreateSubKey(key);
        k.SetValue("", text);
        k.SetValue("MUIVerb", text);
        k.SetValue("Icon", $"\"{exe}\",0");
        // nur bei einer Auswahl: jeder Aufruf fragt wegen der Administratorrechte nach (UAC); mehrere Dateien besser ins Fenster ziehen
        k.SetValue("MultiSelectModel", "Single");
        using var c = k.CreateSubKey("command");
        c.SetValue("", command);
    }
}
