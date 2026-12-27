using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using GimboDefragger.Core.Util;
using Microsoft.Win32;

namespace GimboDefragger.Core.Automation;

/// <summary>
/// Setups bis 3.0.6 trugen Startmenü, Desktop und Win+R auf die EXE ein; ein Update aus dem Programm bringt nur die EXE mit.
/// Damit auch diese Starts über den Starter laufen, stellt die installierte Fassung sie selbst um.
/// </summary>
public static class StarterLinks
{
    private const string AppPathsKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\gimbo-defragger.exe";
    private const string LinkName = "Gimbo Defragger.lnk";

    /// <summary>Nur für die installierte Fassung (Ordner unter „Programme“, nur für Admins beschreibbar); <paramref name="launch"/> ist der Starter.</summary>
    public static void PointToStarter(string exe, string launch)
    {
        if (string.Equals(Path.GetFullPath(exe), Path.GetFullPath(launch), StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(AppPathsKey, writable: true);
            if (k?.GetValue("") is string v && AppUpdate.SameFile(v.Trim('"'), exe)) k.SetValue("", launch);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        foreach (var folder in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.CommonDesktopDirectory })
        {
            try
            {
                string dir = Environment.GetFolderPath(folder);
                // dürfen andere dort Dateien anlegen, könnte die Verknüpfung untergeschoben sein (harter Link): mit Adminrechten nicht beschreiben
                if (dir.Length == 0 || WindowsTasks.WritableByOthers(new DirectoryInfo(dir).GetAccessControl(), WindowsTasks.Creating)) continue;
                Repoint(Path.Combine(dir, LinkName), exe, launch);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException) { }
        }
    }

    /// <summary>
    /// Der Deinstaller dieser Setups startet Gimbo direkt (ein Update tauscht ihn nicht): den Eintrag unter „Apps“ auf den Starter
    /// stellen, der mit --uninstaller den Deinstaller ohne die .NET-Variablen startet. Nur wenn er noch genau auf unins000.exe neben der EXE zeigt.
    /// </summary>
    public static void UninstallViaStarter(string exe, string launch)
    {
        if (string.Equals(Path.GetFullPath(exe), Path.GetFullPath(launch), StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(WindowsTasks.UninstallKey, writable: true);
            if (k == null) return;
            string unins = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(exe))!, "unins000.exe");
            if (UninstallCommand(k.GetValue("UninstallString") as string, unins, launch, "") is { } cmd) k.SetValue("UninstallString", cmd);
            if (UninstallCommand(k.GetValue("QuietUninstallString") as string, unins, launch, " /SILENT") is { } quiet) k.SetValue("QuietUninstallString", quiet);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
    }

    /// <summary>Befehl über den Starter, wenn <paramref name="value"/> genau der Aufruf des Deinstallers ist (so trägt Inno Setup ihn ein), sonst null.</summary>
    internal static string? UninstallCommand(string? value, string unins, string launch, string suffix) =>
        string.Equals(value, $"\"{unins}\"{suffix}", StringComparison.OrdinalIgnoreCase) ? $"\"{launch}\" --uninstaller{suffix}" : null;

    /// <summary>Zeigt die Verknüpfung auf die EXE, zeigt sie danach auf <paramref name="launch"/> (Symbol bleibt das der EXE). Rückgabe: umgestellt.</summary>
    internal static bool Repoint(string lnk, string exe, string launch)
    {
        if (!File.Exists(lnk)) return false;
        var link = (IShellLinkW)new CShellLink();
        try
        {
            var file = (IPersistFile)link;
            file.Load(lnk, 2); // STGM_READWRITE
            var target = new StringBuilder(32768);
            link.GetPath(target, target.Capacity, IntPtr.Zero, 4); // SLGP_RAWPATH
            if (target.Length == 0 || !AppUpdate.SameFile(Environment.ExpandEnvironmentVariables(target.ToString()), exe)) return false;
            link.SetPath(launch);
            link.SetIconLocation(exe, 0);
            file.Save(null, true);
            return true;
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class CShellLink;

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, IntPtr findData, uint flags);
        void GetIDList(out IntPtr idList);
        void SetIDList(IntPtr idList);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int size);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int size);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int size);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        void GetHotkey(out short hotkey);
        void SetHotkey(short hotkey);
        void GetShowCmd(out int showCmd);
        void SetShowCmd(int showCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int size, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        void Resolve(IntPtr hwnd, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }
}
