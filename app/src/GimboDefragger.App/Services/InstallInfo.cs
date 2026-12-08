using System.IO;
using GimboDefragger.Core.Automation;
using Microsoft.Win32;

namespace GimboDefragger.App.Services;

/// <summary>
/// Installierte Fassung (Setup, auch über winget): Eintrag unter „Apps“ aktuell halten und beim Deinstallieren aufräumen.
/// Die portable Fassung (ZIP) hat keinen solchen Eintrag.
/// </summary>
public static class InstallInfo
{
    /// <summary>AppId des Setups (installer\GimboDefragger.iss); Inno Setup hängt „_is1“ an.</summary>
    public const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{6F8941C1-033D-4F16-AFE7-988FF9C15F78}_is1";

    /// <summary>Läuft diese EXE aus dem Ordner, den das Setup eingetragen hat?</summary>
    public static bool IsInstalled(string exePath)
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(UninstallKey);
            if (k?.GetValue("InstallLocation") is not string dir || dir.Length == 0 || exePath.Length == 0) return false;
            return string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetDirectoryName(Path.GetFullPath(exePath))?.TrimEnd('\\'),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Nach einem Update aus dem Programm heraus (tauscht nur die EXE) die Version unter „Apps“ nachziehen, damit Windows und
    /// winget den richtigen Stand sehen. Gimbo läuft mit Administratorrechten und darf den Eintrag schreiben.
    /// </summary>
    public static void RefreshVersion(string exePath, string version)
    {
        try
        {
            if (!IsInstalled(exePath)) return;
            using var k = Registry.LocalMachine.OpenSubKey(UninstallKey, writable: true);
            if (k == null || (k.GetValue("DisplayVersion") as string) == version) return;
            k.SetValue("DisplayVersion", version);
            k.SetValue("DisplayName", "Gimbo Defragger");
        }
        catch
        {
            // ohne Nachtrag weiter
        }
    }

    /// <summary>
    /// Vom Deinstallieren aufgerufen (--deinstallieren): laufendes Gimbo sicher beenden, Aufgaben und Explorer-Menü entfernen
    /// und die Laufwerksoptimierung von Windows wieder einschalten (sonst pflegte nach dem Entfernen niemand mehr die Laufwerke).
    /// Einstellungen und Verlauf bleiben für eine spätere Installation.
    /// </summary>
    public static void Cleanup()
    {
        try
        {
            bool asked;
            using (var first = new SingleInstance(TimeSpan.Zero))
                asked = !first.IsFirst && first.SendCommand([App.QuitArg]);
            // warten, bis das laufende Gimbo seine Läufe angehalten und sich beendet hat (gibt dann die Sperre frei)
            if (asked)
            {
                using var again = new SingleInstance(TimeSpan.FromSeconds(30));
            }
        }
        catch
        {
            // weiter aufräumen
        }
        try { WindowsTasks.RemoveAll(); } catch { }
        try { ExplorerMenu.Set(false, ""); } catch { }
        try
        {
            if (SystemTools.TaskEnabled(SystemTools.WindowsDefragTask) == false) SystemTools.SetTask(SystemTools.WindowsDefragTask, true);
        }
        catch
        {
            // Windows-Aufgabe bleibt, wie sie ist
        }
    }
}
