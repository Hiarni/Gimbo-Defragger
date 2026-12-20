using GimboDefragger.Core.Util;
using Xunit;

namespace GimboDefragger.Core.Tests;

/// <summary>Rücktausch nach abgelehntem oder gescheitertem Neustart: nie darf gar keine EXE dastehen. Nur temporäre Dateien.</summary>
public class UnswapTests
{
    private static string NewDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gimbo-unswap-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void Unswap_puts_the_running_version_back()
    {
        var dir = NewDir();
        try
        {
            var exe = Path.Combine(dir, AppUpdate.ExeName);
            File.WriteAllText(exe, "NEU");
            File.WriteAllText(exe + ".old", "ALT");

            AppUpdate.Unswap(exe);

            Assert.Equal("ALT", File.ReadAllText(exe));
            Assert.False(File.Exists(exe + ".old"));
            Assert.False(File.Exists(exe + ".new"));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Unswap_without_old_changes_nothing()
    {
        var dir = NewDir();
        try
        {
            var exe = Path.Combine(dir, AppUpdate.ExeName);
            File.WriteAllText(exe, "NEU");

            AppUpdate.Unswap(exe);

            Assert.Equal("NEU", File.ReadAllText(exe));
            Assert.Single(Directory.GetFiles(dir));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Unswap_keeps_an_exe_when_the_old_one_cannot_be_moved()
    {
        var dir = NewDir();
        try
        {
            var exe = Path.Combine(dir, AppUpdate.ExeName);
            File.WriteAllText(exe, "NEU");
            File.WriteAllText(exe + ".old", "ALT");
            // gesperrt ohne FileShare.Delete: Umbenennen scheitert
            using (new FileStream(exe + ".old", FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.ThrowsAny<Exception>(() => AppUpdate.Unswap(exe));

            Assert.Equal("NEU", File.ReadAllText(exe));
            Assert.Equal("ALT", File.ReadAllText(exe + ".old"));
        }
        finally { Directory.Delete(dir, true); }
    }
}
