using System.Security.AccessControl;
using System.Security.Principal;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

/// <summary>Audit 2026-12-22: Funde dieser Runde.</summary>
public class Audit_round24Tests
{
    [Fact]
    public void WebView2_variables_from_the_user_environment_are_cleared()
    {
        Environment.SetEnvironmentVariable("WEBVIEW2_BROWSER_EXECUTABLE_FOLDER", @"C:\Users\x\fake");
        Environment.SetEnvironmentVariable("webview2_additional_browser_arguments", "--utility-cmd-prefix=evil");
        Environment.SetEnvironmentVariable("GIMBO_TEST_KEEP", "1");
        try
        {
            Assert.True(ProcessGuard.ClearWebView2Environment() >= 2);
            Assert.Null(Environment.GetEnvironmentVariable("WEBVIEW2_BROWSER_EXECUTABLE_FOLDER"));
            Assert.Null(Environment.GetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS"));
            Assert.Equal("1", Environment.GetEnvironmentVariable("GIMBO_TEST_KEEP"));
        }
        finally { Environment.SetEnvironmentVariable("GIMBO_TEST_KEEP", null); }
    }

    [Fact]
    public void A_program_files_folder_that_users_may_change_is_not_safe_for_admin_tasks()
    {
        static DirectorySecurity Acl(SecurityIdentifier owner, params (WellKnownSidType Sid, FileSystemRights Rights, PropagationFlags Prop)[] rules)
        {
            var s = new DirectorySecurity();
            s.SetAccessRuleProtection(true, false);
            s.SetOwner(owner);
            foreach (var (sid, rights, prop) in rules)
                s.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid, null), rights,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, prop, AccessControlType.Allow));
            return s;
        }
        var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
        // wie unter „Programme“ üblich: Benutzer nur lesen, Ersteller-Besitzer nur vererbt
        var normal = Acl(admins, (WellKnownSidType.BuiltinAdministratorsSid, FileSystemRights.FullControl, PropagationFlags.None),
            (WellKnownSidType.LocalSystemSid, FileSystemRights.FullControl, PropagationFlags.None),
            (WellKnownSidType.BuiltinUsersSid, FileSystemRights.ReadAndExecute, PropagationFlags.None),
            (WellKnownSidType.CreatorOwnerSid, FileSystemRights.FullControl, PropagationFlags.InheritOnly));
        Assert.False(WindowsTasks.WritableByOthers(normal));
        // von einem anderen Setup für alle freigegeben, oder einem Benutzer gehörend
        Assert.True(WindowsTasks.WritableByOthers(Acl(admins, (WellKnownSidType.BuiltinUsersSid, FileSystemRights.Modify, PropagationFlags.None))));
        Assert.True(WindowsTasks.WritableByOthers(Acl(admins, (WellKnownSidType.AuthenticatedUserSid, FileSystemRights.Write, PropagationFlags.None))));
        Assert.True(WindowsTasks.WritableByOthers(Acl(users, (WellKnownSidType.BuiltinAdministratorsSid, FileSystemRights.FullControl, PropagationFlags.None))));
        // .NET unter „Programme“ ist so ein normaler Ordner
        string dotnet = typeof(object).Assembly.Location;
        if (dotnet.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + "\\", StringComparison.OrdinalIgnoreCase))
            Assert.Null(WindowsTasks.UnsafeLocation(dotnet));
    }

    [Fact]
    public void A_beta_tag_published_as_latest_is_not_offered_to_a_final_version()
    {
        const string json = """
            {"tag_name":"v3.1.0-beta","draft":false,"prerelease":false,"assets":[
              {"name":"Gimbo-Defragger-v3.1.0-beta.zip","browser_download_url":"https://github.com/x/y/releases/download/v3.1.0-beta/p.zip","digest":"sha256:ABCDEF"}]}
            """;
        Assert.Null(AppUpdate.ParseGitHub(json));
        var beta = AppUpdate.ParseGitHub(json, allowPrerelease: true);
        Assert.NotNull(beta);
        Assert.Equal(AppUpdate.Beta, beta!.Stage);
    }

    [Fact]
    public void Cleanup_next_to_the_portable_exe_leaves_other_programs_dll_backups()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-port-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(dir, "runtimes", "win-x64"));
        string exe = Path.Combine(dir, "Gimbo Defragger.exe");
        try
        {
            File.WriteAllText(exe, "MZ");
            string[] foreign = [Path.Combine(dir, "7z.dll.old"), Path.Combine(dir, "x.dll.new"), Path.Combine(dir, "runtimes", "win-x64", "y.dll.old")];
            foreach (var f in foreign) File.WriteAllText(f, "fremd");
            AppUpdate.CleanupOld(exe);
            AppUpdate.Discard(exe);
            Assert.All(foreign, f => Assert.True(File.Exists(f)));
            // die Setup-Fassung (DLLs daneben) räumt ihre Reste weiter auf
            File.WriteAllText(Path.Combine(dir, "wpfgfx_cor3.dll"), "MZ");
            AppUpdate.CleanupOld(exe);
            Assert.All(foreign, f => Assert.False(File.Exists(f)));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Updating_the_portable_exe_leaves_other_programs_dlls_alone()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-port-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        string exe = Path.Combine(dir, "Gimbo Defragger.exe");
        try
        {
            File.WriteAllText(exe, "alt");
            File.WriteAllText(exe + ".new", "neu");
            File.WriteAllText(Path.Combine(dir, "foo.dll"), "fremd");
            File.WriteAllText(Path.Combine(dir, "foo.dll.new"), "fremd-neu");
            AppUpdate.Swap(exe, exe + ".new");
            Assert.Equal("neu", File.ReadAllText(exe));
            Assert.Equal("fremd", File.ReadAllText(Path.Combine(dir, "foo.dll")));
            Assert.True(File.Exists(Path.Combine(dir, "foo.dll.new")));
            AppUpdate.Unswap(exe);
            Assert.Equal("alt", File.ReadAllText(exe));
            Assert.Equal("fremd", File.ReadAllText(Path.Combine(dir, "foo.dll")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData(0.7, 0.7, "Wait")]   // TRIM von 40 s, seither niemand am PC: warten statt auslassen
    [InlineData(0.7, 0.5, "Wait")]   // nach dem Klick noch kurz die Maus bewegt
    [InlineData(3.2, 3.03, "Go")]    // derselbe Lauf 2,5 Minuten später: nicht bis 10 Minuten warten
    [InlineData(1.5, 2.5, "Go")]     // vor 1,5 Minuten gewählt, seit 2,5 Minuten Ruhe
    [InlineData(7.5, 7.6, "Go")]     // „Danach“ 30 s nach dem Start eines 8-Minuten-Laufs gewählt: zählt ab der Wahl
    [InlineData(8, 1, "InUse")]      // jemand hat vor einer Minute etwas eingegeben
    [InlineData(0.7, 0.3, "InUse")]  // kurzer Lauf, aber seither benutzt
    [InlineData(60, 10, "Go")]       // langer Lauf: 10 Minuten Ruhe reichen
    public void Power_after_a_run_waits_for_quiet_instead_of_giving_up(double sinceMin, double idleMin, string expected)
    {
        var r = GimboDefragger.App.Services.AfterRunLogic.Power(TimeSpan.FromMinutes(sinceMin), TimeSpan.FromMinutes(idleMin));
        Assert.Equal(expected, r.ToString());
    }

    [Fact]
    public void Uninstall_leaves_a_data_folder_that_another_program_created()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-del-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(dir, "WebView2"));
        try
        {
            Assert.False(AdminFolder.DeleteIfSafe(dir));
            Assert.True(Directory.Exists(Path.Combine(dir, "WebView2")));
            Assert.False(AdminFolder.DeleteIfSafe(Path.Combine(dir, "fehlt")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData("3.1.0", AppUpdate.Final)]
    [InlineData("3.1.0-beta", AppUpdate.Beta)]
    [InlineData("3.1.0-beta.2+abc", AppUpdate.Beta)]
    [InlineData("3.1.0-rc1", AppUpdate.Rc)]
    [InlineData("3.1.0-RC", AppUpdate.Rc)]
    [InlineData("3.1.0-test", AppUpdate.Alpha)]
    [InlineData("v3.1.0-hotfix1", AppUpdate.Alpha)]
    public void An_unknown_tag_suffix_counts_as_a_prerelease_not_as_final(string text, int stage)
    {
        // sonst bekäme ein Beta-Nutzer „3.1.0-test“ als fertige 3.1.0 und die echte 3.1.0 gälte nicht als neuer
        Assert.Equal(stage, AppUpdate.ParseStage(text));
    }
}
