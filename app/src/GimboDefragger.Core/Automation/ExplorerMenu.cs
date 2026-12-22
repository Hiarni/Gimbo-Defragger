using GimboDefragger.Core.Util;
using Microsoft.Win32;

namespace GimboDefragger.Core.Automation;

/// <summary>Explorer-Kontextmenü nur für den eigenen Benutzer (HKCU); unter Windows 11 unter „Weitere Optionen anzeigen“.</summary>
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

    /// <summary>Rückgabe: Fehlertext oder null. <paramref name="launch"/>: was der Eintrag startet (der Starter), sonst die EXE.</summary>
    public static string? Set(bool on, string exePath, string? launch = null)
    {
        try
        {
            foreach (var key in FileKeys.Append(DriveKey)) Registry.CurrentUser.DeleteSubKeyTree(key, false);
            if (!on || exePath.Length == 0) return null;
            string run = launch ?? exePath;
            foreach (var key in FileKeys)
                Write(key, L.T("Mit Gimbo defragmentieren", "Defragment with Gimbo"), exePath, $"\"{run}\" --files \"%1\"");
            Write(DriveKey, L.T("Mit Gimbo optimieren", "Optimize with Gimbo"), exePath, $"\"{run}\" --optimize \"%1\"");
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    /// <summary>
    /// Beim Deinstallieren: auch die Einträge der anderen angemeldeten Konten entfernen (<see cref="Set"/> wirkt nur für das eigene).
    /// shortcut: Konten, die gerade nicht angemeldet sind, behalten ihren Eintrag (ihr Teil der Registry ist nicht geladen); er führt dann ins Leere.
    /// </summary>
    public static void RemoveForAllUsers()
    {
        foreach (var sid in Registry.Users.GetSubKeyNames())
        {
            if (sid.EndsWith("_Classes", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                using var user = Registry.Users.OpenSubKey(sid, writable: true);
                if (user != null) Remove(user);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException) { }
        }
    }

    internal static void Remove(RegistryKey user)
    {
        foreach (var key in FileKeys.Append(DriveKey)) user.DeleteSubKeyTree(key, false);
    }

    private static void Write(string key, string text, string exe, string command)
    {
        using var k = Registry.CurrentUser.CreateSubKey(key);
        k.SetValue("", text);
        k.SetValue("MUIVerb", text);
        k.SetValue("Icon", $"\"{exe}\",0");
        // nur Einzelauswahl: jeder Aufruf fragt per UAC nach
        k.SetValue("MultiSelectModel", "Single");
        using var c = k.CreateSubKey("command");
        c.SetValue("", command);
    }
}
