using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Settings;
using Microsoft.Win32;

namespace GimboDefragger.App.Services;

/// <summary>Setup-Fassung: Eintrag unter „Apps“ aktuell halten und beim Deinstallieren aufräumen (die ZIP-Fassung hat keinen).</summary>
public static class InstallInfo
{
    /// <summary>AppId des Setups (installer\GimboDefragger.iss); Inno Setup hängt „_is1“ an.</summary>
    public const string UninstallKey = Core.Automation.WindowsTasks.UninstallKey;

    /// <summary>Läuft diese EXE aus dem Ordner, den das Setup eingetragen hat?</summary>
    public static bool IsInstalled(string exePath)
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(UninstallKey);
            if (k?.GetValue("InstallLocation") is not string dir || dir.Length == 0 || exePath.Length == 0) return false;
            return Core.Util.AppUpdate.SameFile(exePath, Path.Combine(dir, Core.Util.AppUpdate.ExeName));
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Nach einem Update aus dem Programm (tauscht nur die EXE) die Version unter „Apps“ nachziehen.</summary>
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

    /// <summary>Gimbo anderer angemeldeter Konten (Benutzerwechsel) ebenso sicher beenden: seine EXE und DLLs wären sonst belegt und blieben liegen.</summary>
    private static void QuitInOtherSessions(string exePath)
    {
        using var me = System.Diagnostics.Process.GetCurrentProcess();
        var asked = new List<System.Diagnostics.Process>();
        foreach (var p in System.Diagnostics.Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Core.Util.AppUpdate.ExeName)))
        {
            try
            {
                if (p.SessionId != me.SessionId && p.MainModule?.FileName is { } file && Core.Util.AppUpdate.SameFile(file, exePath)
                    && SingleInstance.SendCommand([App.QuitArg], p.SessionId)) asked.Add(p);
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        }
        // wie in der eigenen Sitzung: Beenden kann bis etwa 35 s dauern
        var until = DateTime.UtcNow.AddSeconds(60);
        foreach (var p in asked) p.WaitForExit((int)Math.Max(0, (until - DateTime.UtcNow).TotalMilliseconds));
    }

    /// <summary>Beim Deinstallieren (--deinstallieren): Gimbo sicher beenden, Aufgaben und Explorer-Menü entfernen, die Laufwerksoptimierung von Windows wieder einschalten; Einstellungen und Verlauf bleiben.</summary>
    public static void Cleanup(string exePath)
    {
        try
        {
            bool asked;
            using (var first = new SingleInstance(TimeSpan.Zero))
                asked = !first.IsFirst && SingleInstance.SendCommand([App.QuitArg]);
            // warten, bis das laufende Gimbo seine Läufe angehalten und sich beendet hat (gibt dann die Sperre frei)
            if (asked)
            {
                // Beenden kann bis etwa 35 s dauern (Läufe anhalten 10 s, Aufgabenplanung 20 s, Pipe 5 s)
                using var again = new SingleInstance(TimeSpan.FromSeconds(60));
            }
        }
        catch
        {
            // weiter aufräumen
        }
        try { QuitInOtherSessions(exePath); } catch { }
        try
        {
            // angehaltene Läufe nicht nach einer Neuinstallation ungefragt fortsetzen (Einstellungen und Verlauf bleiben)
            var s = AppSettings.Load();
            if (!s.LoadFailed && s.Pending.Count > 0)
            {
                s.Pending.Clear();
                s.Save();
            }
        }
        catch { }
        try { WindowsTasks.RemoveAll(); } catch { }
        // den Starter legt Gimbo nach einem Update selbst ab: ein älterer Deinstaller kennt ihn nicht (läuft er gerade, löscht ihn der Deinstaller)
        try { if (exePath.Length > 0) File.Delete(Path.Combine(Path.GetDirectoryName(exePath)!, Starter.Name)); } catch { }
        try { ExplorerMenu.Set(false, ""); } catch { }
        try { ExplorerMenu.RemoveForAllUsers(); } catch { }
        // Browserdaten des Berichtsfensters
        try { AdminFolder.DeleteIfSafe(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "GimboDefragger")); } catch { }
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
