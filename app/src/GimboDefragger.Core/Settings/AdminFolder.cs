using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace GimboDefragger.Core.Settings;

/// <summary>
/// Ordner unter %ProgramData%, in den nur Administratoren und SYSTEM schreiben dürfen. Für Daten, die ein Programm mit
/// Adminrechten selbst anlegt und löscht (der Browser des Berichtsfensters läuft wie Gimbo erhöht). Unter %LOCALAPPDATA%
/// ginge das nicht: dort darf jedes Programm des Benutzers auch einen geschützten Ordner umbenennen und durch einen eigenen
/// ersetzen. In %ProgramData% darf der Benutzer nichts umbenennen, was ihm nicht gehört.
/// </summary>
public static class AdminFolder
{
    private static readonly SecurityIdentifier Admins = new(WellKnownSidType.BuiltinAdministratorsSid, null);
    private static readonly SecurityIdentifier SystemSid = new(WellKnownSidType.LocalSystemSid, null);

    /// <summary>
    /// %ProgramData%\&lt;name&gt; geschützt anlegen (nur mit Adminrechten aufrufen). Einen vorhandenen mit anderen Rechten (von
    /// einem anderen Programm vorab angelegt, auch eine Verknüpfung) legt es beiseite („.alt-…“), statt ihn zu benutzen; gelöscht
    /// wird er nicht, denn ein Löschen mit Adminrechten ließe sich in seinem Inneren umlenken. Prüft danach noch einmal, weil
    /// ein anderes Programm den Ordner zwischen Beiseitelegen und Anlegen neu angelegt haben könnte.
    /// shortcut: verweigert ein vorab angelegter Ordner auch Administratoren den Zugriff, scheitert das Beiseitelegen, und Gimbo
    /// weicht dauerhaft aus (Bericht im Browser), bis jemand den Ordner entfernt; ohne Schaden.
    /// </summary>
    public static string Ensure(string name)
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), name);
        var info = new DirectoryInfo(dir);
        // Exists und Move beziehen sich auf eine Verknüpfung selbst, nicht auf ihr Ziel
        if (info.Exists && !IsSafe(dir))
        {
            Directory.Move(dir, $"{dir}.alt-{Guid.NewGuid():N}");
            info.Refresh();
        }
        // legt nichts an, wenn inzwischen wieder ein Ordner da ist: deshalb danach noch einmal prüfen
        if (!info.Exists) info.Create(Security());
        // einmal bewiesen, bleibt es so: in einen Ordner, der Administratoren gehört, und in %ProgramData% selbst darf der
        // Benutzer nichts umbenennen oder löschen
        if (!IsSafe(dir)) throw new UnauthorizedAccessException($"{dir} ist nicht nur für Administratoren");
        return dir;
    }

    /// <summary>
    /// Echter Ordner (keine Verknüpfung) nur für Administratoren. Art und Rechte kommen über denselben Handle, der eine
    /// Verknüpfung nicht verfolgt: getrennt nachgesehen, könnte ein anderes Programm den Ordner dazwischen zur Verknüpfung auf
    /// einen geschützten Ordner machen, und die Rechte des Ziels gälten. Nicht lesbar zählt als unsicher.
    /// </summary>
    internal static bool IsSafe(string dir)
    {
        using var h = CreateFileW(dir, ReadControl | FileReadAttributes, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero,
            FileMode.Open, BackupSemantics | OpenReparsePoint, IntPtr.Zero);
        if (h.IsInvalid || !GetFileInformationByHandle(h, out var fi)) return false;
        var attr = (FileAttributes)fi.Attributes;
        if ((attr & FileAttributes.Directory) == 0 || (attr & FileAttributes.ReparsePoint) != 0) return false;
        const uint what = 0x1 | 0x4; // Besitzer und Zugriffsliste
        GetKernelObjectSecurity(h, what, null, 0, out uint need);
        if (need == 0) return false;
        var sd = new byte[need];
        if (!GetKernelObjectSecurity(h, what, sd, need, out _)) return false;
        var s = new DirectorySecurity();
        s.SetSecurityDescriptorBinaryForm(sd);
        return IsAdminOnly(s);
    }

    private const uint ReadControl = 0x00020000, FileReadAttributes = 0x80;
    private const uint BackupSemantics = 0x02000000, OpenReparsePoint = 0x00200000;

    // FILETIME besteht aus zwei DWORDs (4-Byte-Ausrichtung): ohne Pack = 4 schöbe long die Felder um 4 Bytes
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ByHandleFileInformation
    {
        public uint Attributes;
        public long CreationTime, LastAccessTime, LastWriteTime;
        public uint VolumeSerial, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, FileShare share, IntPtr security, FileMode mode, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle h, out ByHandleFileInformation info);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetKernelObjectSecurity(SafeFileHandle h, uint what, byte[]? sd, uint length, out uint needed);

    /// <summary>Nur Administratoren und SYSTEM, nichts geerbt; Unterordner und Dateien übernehmen das.</summary>
    public static DirectorySecurity Security()
    {
        var s = new DirectorySecurity();
        s.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        s.SetOwner(Admins);
        foreach (var sid in new[] { Admins, SystemSid })
            s.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        return s;
    }

    /// <summary>
    /// True, wenn außer Administratoren und SYSTEM niemand Rechte hat. App-Container-Kennungen (S-1-15-…), die der Browser
    /// seinen abgeschotteten Teilen gibt, zählen nicht: als solche läuft kein normales Programm des Benutzers.
    /// </summary>
    public static bool IsAdminOnly(DirectorySecurity s)
    {
        if (!s.AreAccessRulesProtected) return false;
        if (s.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || (owner != Admins && owner != SystemSid)) return false;
        foreach (FileSystemAccessRule r in s.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier)))
        {
            if (r.AccessControlType != AccessControlType.Allow || r.IdentityReference is not SecurityIdentifier sid) continue;
            if (sid != Admins && sid != SystemSid && !sid.Value.StartsWith("S-1-15-", StringComparison.Ordinal)) return false;
        }
        return true;
    }
}
