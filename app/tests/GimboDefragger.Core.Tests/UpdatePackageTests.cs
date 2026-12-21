using System.IO.Compression;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

/// <summary>Update der Setup-Fassung: EXE und native DLLs aus dem Update-Paket, nichts aus %TEMP%.</summary>
public class UpdatePackageTests
{
    private static string ValidExe => typeof(object).Assembly.Location;

    private static string Json(params string[] names) => System.Text.Json.JsonSerializer.Serialize(new
    {
        tag_name = "v3.0.5", draft = false, prerelease = false, body = "",
        assets = names.Select(n => new { name = n, browser_download_url = $"https://github.com/x/y/releases/download/v3.0.5/{n}", digest = "sha256:" + new string('a', 64) }),
    });

    [Fact]
    public void Installed_version_takes_the_update_package_portable_the_zip()
    {
        // Reihenfolge wie im Release: Setup, portable ZIP, Update-Paket
        var json = Json("Gimbo-Defragger-Setup-v3.0.5.exe", "Gimbo-Defragger-v3.0.5.zip", "Gimbo-Defragger-Update-v3.0.5.zip");
        Assert.EndsWith("/Gimbo-Defragger-Update-v3.0.5.zip", AppUpdate.ParseGitHub(json, package: true)!.ZipUrl!.AbsolutePath);
        Assert.EndsWith("/Gimbo-Defragger-v3.0.5.zip", AppUpdate.ParseGitHub(json)!.ZipUrl!.AbsolutePath);
        // auch wenn das Paket vorne stünde, nimmt die portable Fassung ihre ZIP
        Assert.EndsWith("/Gimbo-Defragger-v3.0.5.zip",
            AppUpdate.ParseGitHub(Json("Gimbo-Defragger-Update-v3.0.5.zip", "Gimbo-Defragger-v3.0.5.zip"))!.ZipUrl!.AbsolutePath);
        // ohne Paket bekommt die Setup-Fassung keine portable EXE (die liefe mit den alten DLLs)
        Assert.Null(AppUpdate.ParseGitHub(Json("Gimbo-Defragger-v3.0.5.zip"), package: true));
    }

    private static string Package(string dir, IEnumerable<string> natives)
    {
        var zip = Path.Combine(dir, "Gimbo-Defragger-Update-v3.0.5.zip");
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
        foreach (var n in AppUpdate.NativeFiles.Where(n => !n.Contains('\\'))) File.WriteAllText(Path.Combine(dir, n), "ALTDLL");
        var src = Directory.CreateDirectory(Path.Combine(dir, "quelle")).FullName;
        var release = new AppRelease(new Version(1, 0, 0), src, LocalFile: Package(src, AppUpdate.NativeFiles));

        var newExe = await AppUpdate.PrepareAsync(null, release, exe);
        AppUpdate.Swap(exe, newExe);

        long size = new FileInfo(ValidExe).Length;
        Assert.Equal(size, new FileInfo(exe).Length);
        foreach (var n in AppUpdate.NativeFiles) Assert.Equal(size, new FileInfo(Path.Combine(dir, n)).Length);

        AppUpdate.Unswap(exe);

        Assert.Equal("ALT", File.ReadAllText(exe));
        foreach (var n in AppUpdate.NativeFiles.Where(n => !n.Contains('\\'))) Assert.Equal("ALTDLL", File.ReadAllText(Path.Combine(dir, n)));
        Assert.False(File.Exists(Path.Combine(dir, AppUpdate.NativeFiles.Single(n => n.Contains('\\')))));
        Assert.Empty(Directory.GetFiles(dir, "*.new", SearchOption.AllDirectories));
    });

    [Fact]
    public Task Portable_zip_is_refused_for_the_setup_version() => InDir(async (dir, exe) =>
    {
        File.WriteAllText(Path.Combine(dir, "wpfgfx_cor3.dll"), "ALTDLL");
        var src = Directory.CreateDirectory(Path.Combine(dir, "quelle")).FullName;
        var release = new AppRelease(new Version(1, 0, 0), src, LocalFile: Package(src, []));

        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(null, release, exe));
        Assert.Empty(Directory.GetFiles(dir, "*.new", SearchOption.AllDirectories));
        Assert.Equal("ALT", File.ReadAllText(exe));
    });

    [Fact]
    public Task Incomplete_package_is_refused() => InDir(async (dir, exe) =>
    {
        var src = Directory.CreateDirectory(Path.Combine(dir, "quelle")).FullName;
        var release = new AppRelease(new Version(1, 0, 0), src, LocalFile: Package(src, AppUpdate.NativeFiles.Take(3)));

        await Assert.ThrowsAsync<InvalidOperationException>(() => AppUpdate.PrepareAsync(null, release, exe));
        Assert.Empty(Directory.GetFiles(dir, "*.new", SearchOption.AllDirectories));
    });
}
