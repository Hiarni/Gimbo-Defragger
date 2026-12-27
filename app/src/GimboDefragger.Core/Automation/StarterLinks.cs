using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Principal;
using System.Text;
using GimboDefragger.Core.Util;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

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

    /// <summary>Kennung in der Taskleiste (steht auch im Setup): Fenster und Verknüpfungen gehören damit zusammen, obwohl die Verknüpfung den
    /// Starter nennt und das Fenster zur EXE gehört; ohne sie bekäme das Fenster neben dem angehefteten Symbol einen zweiten Knopf.</summary>
    public const string AppId = "Hiarni.GimboDefragger";

    /// <summary>Die Kennung für diesen Prozess, vor dem ersten Fenster; nur für die installierte Fassung mit Starter.</summary>
    public static void UseAppId()
    {
        if (Starter.Embedded != null) _ = SetCurrentProcessExplicitAppUserModelID(AppId);
    }

    /// <summary>
    /// An die Taskleiste (Windows 10: auch ans Startmenü) geheftete Verknüpfungen dieses Benutzers umstellen. Sie liegen in seinem Profil: gelesen
    /// und geschrieben wird darum mit den Rechten seiner Windows-Oberfläche, sonst ließe sich das Schreiben mit Adminrechten umlenken.
    /// </summary>
    public static void PointPinsToStarter(string exe, string launch)
    {
        if (string.Equals(Path.GetFullPath(exe), Path.GetFullPath(launch), StringComparison.OrdinalIgnoreCase)) return;
        using var user = ShellUser();
        if (user == null) return;
        string pinned = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned");
        foreach (var dir in new[] { "TaskBar", "StartMenu" }.Select(d => Path.Combine(pinned, d)))
        {
            string[] links;
            try { links = WindowsIdentity.RunImpersonated(user, () => Directory.Exists(dir) ? Directory.GetFiles(dir, "*Gimbo*Defragger*.lnk") : []); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (var lnk in links)
            {
                try
                {
                    // nur Lesen und Schreiben als Benutzer; die COM-Klasse nicht, sonst könnte er Gimbo über seine Registrierung eine fremde DLL unterschieben
                    var old = WindowsIdentity.RunImpersonated(user, () => new FileInfo(lnk).Length < 1 << 20 ? File.ReadAllBytes(lnk) : []);
                    if (old.Length == 0 || Repointed(old, exe, launch) is not { } changed) continue;
                    WindowsIdentity.RunImpersonated(user, () => File.WriteAllBytes(lnk, changed));
                    SHChangeNotify(0x2000, 5, lnk, IntPtr.Zero); // SHCNE_UPDATEITEM, SHCNF_PATHW
                }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); } // auch eine verfälschte Datei hält die übrigen nicht auf
            }
        }
    }

    /// <summary>Zugriffsrechte der laufenden Windows-Oberfläche, wenn sie demselben Konto gehört; sonst null.</summary>
    private static SafeAccessTokenHandle? ShellUser()
    {
        try
        {
            if (GetShellWindow() is var shell && shell == IntPtr.Zero || GetWindowThreadProcessId(shell, out int pid) == 0) return null;
            using var p = System.Diagnostics.Process.GetProcessById(pid);
            const uint DuplicateImpersonateQuery = 0x2 | 0x4 | 0x8;
            if (!OpenProcessToken(p.SafeHandle, DuplicateImpersonateQuery, out var token)) return null;
            using var me = WindowsIdentity.GetCurrent();
            using var other = new WindowsIdentity(token.DangerousGetHandle());
            if (other.User == me.User) return token;
            token.Dispose();
            return null;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or System.Security.SecurityException)
        {
            return null;
        }
    }

    /// <summary>Zeigt die Verknüpfung auf die EXE, zeigt sie danach auf <paramref name="launch"/> (Symbol bleibt das der EXE) und trägt die Kennung. Rückgabe: umgestellt.</summary>
    internal static bool Repoint(string lnk, string exe, string launch)
    {
        if (!File.Exists(lnk) || Repointed(File.ReadAllBytes(lnk), exe, launch) is not { } changed) return false;
        File.WriteAllBytes(lnk, changed);
        return true;
    }

    /// <summary>Die umgestellte Verknüpfung; null: gehört nicht dazu oder ist es schon.</summary>
    internal static byte[]? Repointed(byte[] lnk, string exe, string launch)
    {
        var link = (IShellLinkW)new CShellLink();
        try
        {
            var data = (IPersistStream)link;
            Marshal.ThrowExceptionForHR(CreateStreamOnHGlobal(IntPtr.Zero, true, out var input));
            input.Write(lnk, lnk.Length, IntPtr.Zero);
            input.Seek(0, 0, IntPtr.Zero);
            data.Load(input);
            var target = new StringBuilder(32768);
            link.GetPath(target, target.Capacity, IntPtr.Zero, 4); // SLGP_RAWPATH
            string path = Environment.ExpandEnvironmentVariables(target.ToString());
            var store = (IPropertyStore)link;
            if (path.Length == 0) return null;
            bool toExe = AppUpdate.SameFile(path, exe);
            if (!toExe && (!AppUpdate.SameFile(path, launch) || IdOf(store) == AppId)) return null;
            if (toExe)
            {
                link.SetPath(launch);
                link.SetIconLocation(exe, 0);
            }
            var id = new PropVariant { Type = 31, Text = Marshal.StringToCoTaskMemUni(AppId) }; // VT_LPWSTR
            try
            {
                store.SetValue(AppIdKey, id);
                store.Commit();
            }
            finally { Marshal.FreeCoTaskMem(id.Text); }
            Marshal.ThrowExceptionForHR(CreateStreamOnHGlobal(IntPtr.Zero, true, out var output));
            data.Save(output, true);
            output.Stat(out var stat, 1); // STATFLAG_NONAME
            var res = new byte[stat.cbSize];
            output.Seek(0, 0, IntPtr.Zero);
            output.Read(res, res.Length, IntPtr.Zero);
            return res;
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    /// <summary>Kennung einer Verknüpfung (für die Tests).</summary>
    internal static string? AppIdOf(byte[] lnk)
    {
        var link = (IShellLinkW)new CShellLink();
        try
        {
            Marshal.ThrowExceptionForHR(CreateStreamOnHGlobal(IntPtr.Zero, true, out var input));
            input.Write(lnk, lnk.Length, IntPtr.Zero);
            input.Seek(0, 0, IntPtr.Zero);
            ((IPersistStream)link).Load(input);
            return IdOf((IPropertyStore)link);
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    private static string? IdOf(IPropertyStore store)
    {
        store.GetValue(AppIdKey, out var v);
        try { return v.Type == 31 ? Marshal.PtrToStringUni(v.Text) : null; }
        finally { _ = PropVariantClear(ref v); }
    }

    private static readonly PropertyKey AppIdKey = new() { Format = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 };

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PropertyKey
    {
        public Guid Format;
        public int Id;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public ushort Type;
        public ushort Reserved1, Reserved2, Reserved3;
        public IntPtr Text;
        public IntPtr Rest;
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    private interface IPropertyStore
    {
        void GetCount(out int count);
        void GetAt(int index, out PropertyKey key);
        void GetValue(in PropertyKey key, out PropVariant value);
        void SetValue(in PropertyKey key, in PropVariant value);
        void Commit();
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("00000109-0000-0000-C000-000000000046")]
    private interface IPersistStream
    {
        void GetClassID(out Guid id);
        [PreserveSig] int IsDirty();
        void Load(IStream stream);
        void Save(IStream stream, [MarshalAs(UnmanagedType.Bool)] bool clearDirty);
        void GetSizeMax(out long size);
    }

    [DllImport("ole32.dll")]
    private static extern int CreateStreamOnHGlobal(IntPtr memory, [MarshalAs(UnmanagedType.Bool)] bool deleteOnRelease, out IStream stream);

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant value);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string id);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern void SHChangeNotify(int what, uint flags, string item, IntPtr other);

    [DllImport("user32.dll")]
    private static extern IntPtr GetShellWindow();

    [DllImport("user32.dll")]
    private static extern int GetWindowThreadProcessId(IntPtr window, out int process);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(SafeProcessHandle process, uint access, out SafeAccessTokenHandle token);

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
