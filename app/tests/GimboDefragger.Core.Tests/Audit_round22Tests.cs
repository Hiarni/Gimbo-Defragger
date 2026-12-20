using System.Security.AccessControl;
using System.Security.Principal;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Tests;

/// <summary>Prüfrunde 22: geschützter Datenordner des Berichtsfensters, Aufteilung an der MFT-Reserve.</summary>
public class Audit_round22Tests
{
    private static readonly SecurityIdentifier Users = new(WellKnownSidType.BuiltinUsersSid, null);

    [Fact]
    public void Admin_folder_rights_allow_only_admins_and_system()
    {
        var s = AdminFolder.Security();
        Assert.True(AdminFolder.IsAdminOnly(s));

        // ein Recht für Benutzer: nicht mehr nur für Admins
        var withUsers = AdminFolder.Security();
        withUsers.AddAccessRule(new FileSystemAccessRule(Users, FileSystemRights.Modify, AccessControlType.Allow));
        Assert.False(AdminFolder.IsAdminOnly(withUsers));

        // geerbte Rechte (wie unter %LOCALAPPDATA%): ebenfalls nicht
        var inherited = AdminFolder.Security();
        inherited.SetAccessRuleProtection(false, false);
        Assert.False(AdminFolder.IsAdminOnly(inherited));

        // Besitzer ein Benutzer: darf die Rechte ändern, also nicht
        var owned = AdminFolder.Security();
        owned.SetOwner(Users);
        Assert.False(AdminFolder.IsAdminOnly(owned));

        // abgeschottete Teile des Browsers (App-Container-Kennungen) zählen nicht
        var container = AdminFolder.Security();
        container.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier("S-1-15-2-1"), FileSystemRights.ReadAndExecute, AccessControlType.Allow));
        Assert.True(AdminFolder.IsAdminOnly(container));
    }

    [Fact]
    public void Split_around_the_mft_zone_gives_the_parts_before_inside_and_after()
    {
        var zone = new LcnRange(100, 50);
        Assert.Equal((new LcnRange(80, 20), new LcnRange(100, 50), new LcnRange(150, 30)), new LcnRange(80, 100).SplitAround(zone));
        Assert.Equal((new LcnRange(0, 10), default(LcnRange), default(LcnRange)), new LcnRange(0, 10).SplitAround(zone));
        Assert.Equal((new LcnRange(120, 0), new LcnRange(120, 10), new LcnRange(130, 0)), new LcnRange(120, 10).SplitAround(zone));
        Assert.Equal((new LcnRange(5, 5), default(LcnRange), default(LcnRange)), new LcnRange(5, 5).SplitAround(default));
    }

    [Fact]
    public void Discarding_a_staged_restore_never_deletes_into_subfolders()
    {
        // der Ordner liegt, wo jedes Programm schreiben darf: ein untergeschobener Unterordner (später eine Verknüpfung)
        // darf das Löschen mit Adminrechten nicht nach innen führen
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-flat-{Guid.NewGuid():N}");
        string pending = Path.Combine(dir, "restore-pending");
        try
        {
            Directory.CreateDirectory(Path.Combine(pending, "fremd"));
            File.WriteAllText(Path.Combine(pending, "settings.json"), "{}");
            File.WriteAllText(Path.Combine(pending, "fremd", "wichtig.txt"), "x");
            File.WriteAllText(Path.Combine(pending, "untergeschoben.dll"), "x");
            SettingsArchive.DiscardPending(dir);
            // nur Gimbos eigene Dateien: weder fremde Namen noch das Innere von Unterordnern
            Assert.False(File.Exists(Path.Combine(pending, "settings.json")));
            Assert.True(File.Exists(Path.Combine(pending, "untergeschoben.dll")));
            Assert.True(File.Exists(Path.Combine(pending, "fremd", "wichtig.txt")));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void Only_a_real_admin_only_folder_counts_as_safe()
    {
        // ein normaler Ordner des Benutzers, eine Datei und ein fehlender Pfad sind nicht sicher
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-safe-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(dir);
            Assert.False(AdminFolder.IsSafe(dir));
            // mit Adminrechten (Tests laufen meist ohne): ein geschützt angelegter Ordner gilt als sicher
            if (Environment.IsPrivilegedProcess)
            {
                string safe = Path.Combine(dir, "geschuetzt");
                new DirectoryInfo(safe).Create(AdminFolder.Security());
                Assert.True(AdminFolder.IsSafe(safe));
            }
            string file = Path.Combine(dir, "datei.txt");
            File.WriteAllText(file, "x");
            Assert.False(AdminFolder.IsSafe(file));
            Assert.False(AdminFolder.IsSafe(Path.Combine(dir, "fehlt")));
            // eine Verknüpfung auf einen geschützten Ordner zählt nie, auch wenn das Ziel nur für Administratoren ist
            string link = Path.Combine(dir, "link");
            Directory.CreateSymbolicLink(link, Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            Assert.False(AdminFolder.IsSafe(link));
        }
        catch (IOException) when (!Directory.Exists(Path.Combine(dir, "link")))
        {
            // ohne Recht für symbolische Links (kein Entwicklermodus): der Rest ist schon geprüft
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
