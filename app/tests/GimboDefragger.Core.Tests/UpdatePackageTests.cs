using System.IO.Compression;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

/// <summary>Update der Setup-Fassung: EXE und native DLLs aus dem Update-Paket, nichts aus %TEMP%.</summary>
public class UpdatePackageTests
{
    private static string ValidExe => typeof(object).Assembly.Location;

    // wie die Setup-Fassung heute (der Workflow prüft die Liste)
    private static readonly string[] Natives =
    [
        "D3DCompiler_47_cor3.dll", "PenImc_cor3.dll", "PresentationNative_cor3.dll", "vcruntime140_cor3.dll", "WebView2Loader.dll",
        "wpfgfx_cor3.dll", @"runtimes\win-x64\native\WebView2Loader.dll",
    ];

    private static string Json(params string[] names) => System.Text.Json.JsonSerializer.Serialize(new
    {
        tag_name = "v3.0.5", draft = false, prerelease = false, body = "",
        assets = names.Select(n => new { name = n, browser_download_url = $"https://github.com/x/y/releases/download/v3.0.5/{n}", digest = "sha256:" + new string('a', 64) }),
    });

    [Fact]
    public void Installed_version_takes_the_update_package_portable_the_zip()
    {
        // GitHub liefert die Pakete nach Namen sortiert; ältere Updater nehmen die erste ZIP, das muss die portable sein
        string[] names = ["Gimbo-Defragger-Setup-v3.0.5.exe", "Gimbo-Defragger-v3.0.5.zip", "Update-Gimbo-Defragger-v3.0.5.zip"];
        Assert.Equal(names, names.Order(StringComparer.OrdinalIgnoreCase));
        Assert.Equal(names, names.Order(StringComparer.Ordinal));
        var json = Json(names);
        Assert.EndsWith("/Update-Gimbo-Defragger-v3.0.5.zip", AppUpdate.ParseGitHub(json, package: true)!.ZipUrl!.AbsolutePath);
        Assert.EndsWith("/Gimbo-Defragger-v3.0.5.zip", AppUpdate.ParseGitHub(json)!.ZipUrl!.AbsolutePath);
        // auch wenn das Paket vorne stünde, nimmt die portable Fassung ihre ZIP
        Assert.EndsWith("/Gimbo-Defragger-v3.0.5.zip",
            AppUpdate.ParseGitHub(Json("Update-Gimbo-Defragger-v3.0.5.zip", "Gimbo-Defragger-v3.0.5.zip"))!.ZipUrl!.AbsolutePath);
        // ohne Paket bekommt die Setup-Fassung keine portable EXE (die liefe mit den alten DLLs)
        Assert.Null(AppUpdate.ParseGitHub(Json("Gimbo-Defragger-v3.0.5.zip"), package: true));
    }

    private static string Package(string dir, IEnumerable<string> natives)
    {
        var zip = Path.Combine(dir, "Update-Gimbo-Defragger-v3.0.5.zip");
        using var z = ZipFile.Open(zip, ZipArchiveMode.Create);
        z.CreateEntryFromFile(ValidExe, AppUpdate.ExeName, CompressionLevel.NoCompression);
        // Compress-Archive schreibt je nach Version / oder \
        foreach (var n in natives) z.CreateEntryFromFile(ValidExe, n.Replace('\\', '/'), CompressionLevel.NoCompression);
        return zip;
    }

    private static async Task InDir(Func<string, string, Task> test)
    {
        var dir = Path.Combine(Path.GetTempPath(), "gimbo-paket-tests-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        var exe = Path.Combine(dir, AppUpdate.ExeName);
        File.WriteAllText(exe, "ALT");
        try
        {
            await test(dir, exe);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public Task Package_swaps_exe_and_dlls_and_unswap_restores_everything() => InDir(async (dir, exe) =>
    {
        // ältere Installation: die DLLs der obersten Ebene da, die unter runtimes\ fehlt (kommt neu dazu)
        foreach (var n in Natives.Where(n => !n.Contains('\\'))) File.WriteAllText(Path.Combine(dir, n), "ALTDLL");
        var src = Directory.CreateDirectory(Path.Combine(dir, "quelle")).FullName;
        var release = new AppRelease(new Version(1, 0, 0), LocalFile: Package(src, Natives));

        var newExe = await AppUpdate.PrepareAsync(null, release, exe);
        AppUpdate.Swap(exe, newExe);

        long size = new FileInfo(ValidExe).Length;
        Assert.Equal(size, new FileInfo(exe).Length);
        foreach (var n in Natives) Assert.Equal(size, new FileInfo(Path.Combine(dir, n)).Length);

        AppUpdate.Unswap(exe);

        Assert.Equal("ALT", File.ReadAllText(exe));
        foreach (var n in Natives.Where(n => !n.Contains('\\'))) Assert.Equal("ALTDLL", File.ReadAllText(Path.Combine(dir, n)));
        Assert.False(File.Exists(Path.Combine(dir, Natives.Single(n => n.Contains('\\')))));
        Assert.Empty(Directory.GetFiles(dir, "*.new", SearchOption.AllDirectories));
    });

    [Fact]
    public Task Portable_zip_is_refused_for_the_setup_version() => InDir(async (dir, exe) =>
    {
        File.WriteAllText(Path.Combine(dir, "wpfgfx_cor3.dll"), "ALTDLL");
        var src = Directory.CreateDirectory(Path.Combine(dir, "quelle")).FullName;
        var release = new AppRelease(new Version(1, 0, 0), LocalFile: Package(src, []));

        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(null, release, exe));
        Assert.Empty(Directory.GetFiles(dir, "*.new", SearchOption.AllDirectories));
        Assert.Equal("ALT", File.ReadAllText(exe));
    });

    [Fact]
    public Task Package_without_wpf_graphics_dll_is_refused() => InDir(async (dir, exe) =>
    {
        var src = Directory.CreateDirectory(Path.Combine(dir, "quelle")).FullName;
        var release = new AppRelease(new Version(1, 0, 0), LocalFile: Package(src, Natives.Where(n => n != "wpfgfx_cor3.dll")));

        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(null, release, exe));
        Assert.Empty(Directory.GetFiles(dir, "*.new", SearchOption.AllDirectories));
    });

    [Fact]
    public Task Package_from_a_later_version_with_other_dlls_is_taken_as_it_is() => InDir(async (dir, exe) =>
    {
        // ein künftiges .NET bringt eine DLL mehr und eine weniger: der ältere Updater nimmt, was im Paket steht
        string[] later = [.. Natives.Where(n => n != "PenImc_cor3.dll"), "Neu_cor3.dll"];
        foreach (var n in Natives.Where(n => !n.Contains('\\'))) File.WriteAllText(Path.Combine(dir, n), "ALTDLL");
        var src = Directory.CreateDirectory(Path.Combine(dir, "quelle")).FullName;
        var release = new AppRelease(new Version(1, 0, 0), LocalFile: Package(src, later));

        AppUpdate.Swap(exe, await AppUpdate.PrepareAsync(null, release, exe));

        Assert.True(File.Exists(Path.Combine(dir, "Neu_cor3.dll")));
        // was das Paket nicht mehr hat, bleibt liegen (schadet nicht; Löschen könnte eine noch geladene DLL treffen)
        Assert.Equal("ALTDLL", File.ReadAllText(Path.Combine(dir, "PenImc_cor3.dll")));
        Assert.NotEqual("ALTDLL", File.ReadAllText(Path.Combine(dir, "wpfgfx_cor3.dll")));
    });

    [Theory]
    [InlineData(@"..\evil.dll")]
    [InlineData(@"andere\evil.dll")]
    [InlineData(@"runtimes\..\..\evil.dll")]
    public Task Package_dll_outside_its_places_is_refused(string bad) => InDir(async (dir, exe) =>
    {
        var src = Directory.CreateDirectory(Path.Combine(dir, "quelle")).FullName;
        var release = new AppRelease(new Version(1, 0, 0), LocalFile: Package(src, [.. Natives, bad]));

        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(null, release, exe));
        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(dir)!, "evil.dll.new")));
        Assert.Empty(Directory.GetFiles(dir, "*.new", SearchOption.AllDirectories));
    });

    [Fact]
    public void A_foreign_wpf_dll_next_to_the_running_portable_exe_does_not_make_it_the_setup()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-setup-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        string exe = Path.Combine(dir, "Gimbo Defragger.exe");
        var keep = AppUpdate.RunningExe;
        try
        {
            File.WriteAllText(exe, "MZ");
            File.WriteAllText(Path.Combine(dir, "wpfgfx_cor3.dll"), "MZ");
            // so läuft die portable EXE wirklich: nicht aus dem Ordner des Setups
            AppUpdate.RunningExe = exe;
            Assert.False(AppUpdate.HasNativeFiles(exe));
        }
        finally
        {
            AppUpdate.RunningExe = keep;
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void The_same_exe_through_a_junction_counts_as_the_same_file()
    {
        string root = Path.Combine(Path.GetTempPath(), $"gimbo-same-{Guid.NewGuid():N}");
        string real = Path.Combine(root, "real"), link = Path.Combine(root, "link");
        Directory.CreateDirectory(real);
        try
        {
            File.WriteAllText(Path.Combine(real, "Gimbo Defragger.exe"), "MZ");
            var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{real}\"") { CreateNoWindow = true, UseShellExecute = false })!;
            p.WaitForExit();
            if (!Directory.Exists(link)) return;
            Assert.True(AppUpdate.SameFile(Path.Combine(link, "Gimbo Defragger.exe"), Path.Combine(real, "Gimbo Defragger.exe")));
            Assert.False(AppUpdate.SameFile(Path.Combine(link, "Gimbo Defragger.exe"), Path.Combine(real, "andere.exe")));
        }
        finally
        {
            if (Directory.Exists(link)) Directory.Delete(link);
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void The_installed_exe_without_its_dlls_needs_repair_and_keeps_its_tasks()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-repair-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        string exe = Path.Combine(dir, "Gimbo Defragger.exe");
        try
        {
            File.WriteAllText(exe, "MZ");
            // ein alter Updater hat nur die EXE getauscht: Reparatur statt Zeitplan und Autostart auszuschalten
            Assert.True(GimboDefragger.Core.Automation.WindowsTasks.NeedsRepair(exe, dir));
            Assert.False(GimboDefragger.Core.Automation.WindowsTasks.NeedsRepair(exe, null));
            Assert.False(GimboDefragger.Core.Automation.WindowsTasks.NeedsRepair(exe, Path.GetTempPath()));
            File.WriteAllText(Path.Combine(dir, "wpfgfx_cor3.dll"), "MZ");
            Assert.False(GimboDefragger.Core.Automation.WindowsTasks.NeedsRepair(exe, dir));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Dlls_beside_the_running_exe_count_only_if_it_loaded_them_from_there()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-native-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        string exe = Path.Combine(dir, "Gimbo Defragger.exe");
        var keep = AppUpdate.RunningExe;
        try
        {
            File.WriteAllText(exe, "MZ");
            File.WriteAllText(Path.Combine(dir, "wpfgfx_cor3.dll"), "MZ");
            File.WriteAllText(Path.Combine(dir, "kernel32.dll"), "MZ");
            Assert.True(AppUpdate.NativeBeside(exe)); // fremder Pfad: die Datei entscheidet
            // laufendes Programm: kernel32.dll ist geladen, aber aus System32, nicht von hier
            AppUpdate.RunningExe = exe;
            Assert.True(AppUpdate.NativeBeside(exe)); // wpfgfx ist im Testprozess nicht geladen: die Datei entscheidet
            Assert.Equal(false, AppUpdate.LoadedFrom(exe, "kernel32.dll"));
            Assert.Null(AppUpdate.LoadedFrom(exe, "gibtsnicht.dll"));
        }
        finally
        {
            AppUpdate.RunningExe = keep;
            Directory.Delete(dir, true);
        }
    }
}
