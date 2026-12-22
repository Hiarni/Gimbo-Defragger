using System.Runtime.InteropServices;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

/// <summary>Austausch der EXE, wenn eine alte .old noch gesperrt ist; nur temporäre Dateien.</summary>
public partial class AppUpdateSwapTests
{
    private const uint LoadLibraryAsImageResource = 0x20;

    [LibraryImport("kernel32.dll", EntryPoint = "LoadLibraryExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial IntPtr LoadLibraryEx(string file, IntPtr reserved, uint flags);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FreeLibrary(IntPtr module);

    [Fact]
    public void Swap_moves_a_locked_old_exe_aside_and_cleanup_removes_it()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gimbo-swap-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        var exe = Path.Combine(dir, AppUpdate.ExeName);
        var old = exe + ".old";
        var newExe = exe + ".new";
        IntPtr module = IntPtr.Zero;
        try
        {
            File.WriteAllText(exe, "ALT");
            File.WriteAllText(newExe, "NEU");
            // .old wie eine noch laufende EXE: als Abbild geladen, lässt sie sich nicht löschen, aber umbenennen
            File.Copy(typeof(object).Assembly.Location, old);
            module = LoadLibraryEx(old, IntPtr.Zero, LoadLibraryAsImageResource);
            Assert.NotEqual(IntPtr.Zero, module);

            AppUpdate.Swap(exe, newExe);

            Assert.Equal("NEU", File.ReadAllText(exe));
            Assert.Equal("ALT", File.ReadAllText(old));
            Assert.False(File.Exists(newExe));
            // gesperrte Datei liegt unter eindeutigem Namen daneben; „x.old.*“ trifft auch „x.old“, daher genau filtern
            if (module != IntPtr.Zero)
                Assert.Single(Directory.GetFiles(dir), f => Path.GetFileName(f).StartsWith(AppUpdate.ExeName + ".old.", StringComparison.OrdinalIgnoreCase));

            if (module != IntPtr.Zero) FreeLibrary(module);
            module = IntPtr.Zero;
            AppUpdate.CleanupOld(exe);
            Assert.Empty(Directory.GetFiles(dir, AppUpdate.ExeName + ".old*"));
            Assert.Equal("NEU", File.ReadAllText(exe));
        }
        finally
        {
            if (module != IntPtr.Zero) FreeLibrary(module);
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void CleanupOld_removes_renamed_old_versions_only()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gimbo-swap-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        var exe = Path.Combine(dir, AppUpdate.ExeName);
        try
        {
            File.WriteAllText(exe, "NEU");
            File.WriteAllText(exe + ".old.a1b2c3", "x");
            File.WriteAllText(exe + ".old.d4e5f6", "y");
            File.SetAttributes(exe + ".old.d4e5f6", FileAttributes.ReadOnly);
            var other = Path.Combine(dir, "Anderes Programm.exe.old.123456");
            File.WriteAllText(other, "z");

            AppUpdate.CleanupOld(exe);

            Assert.False(File.Exists(exe + ".old.a1b2c3"));
            Assert.False(File.Exists(exe + ".old.d4e5f6"));
            Assert.True(File.Exists(other));
            Assert.Equal("NEU", File.ReadAllText(exe));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void An_interrupted_swap_is_finished_at_the_next_start_not_thrown_away()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-swap-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        string exe = Path.Combine(dir, AppUpdate.ExeName), dll = Path.Combine(dir, "wpfgfx_cor3.dll");
        try
        {
            // EXE schon getauscht, die DLL noch nicht (Strom weg mittendrin)
            File.WriteAllText(exe, "NEU");
            File.WriteAllText(exe + ".old", "ALT");
            File.WriteAllText(dll, "ALT");
            File.WriteAllText(dll + ".new", "NEU");
            AppUpdate.CleanupOld(exe);
            Assert.Equal("NEU", File.ReadAllText(dll));
            Assert.False(File.Exists(dll + ".new"));
            // ohne getauschte EXE (Download fertig, Tausch nie begonnen) bleibt es beim Aufräumen
            File.WriteAllText(dll + ".new", "VERWORFEN");
            AppUpdate.CleanupOld(exe);
            Assert.Equal("NEU", File.ReadAllText(dll));
            Assert.False(File.Exists(dll + ".new"));
            // alte .old blieb liegen, das nächste Update ist vorbereitet (.exe.new) und nie eingespielt: nicht dessen DLLs zur jetzigen EXE
            File.WriteAllText(exe + ".old", "ALT");
            File.WriteAllText(exe + ".new", "NAECHSTE");
            File.WriteAllText(dll + ".new", "NAECHSTE");
            AppUpdate.CleanupOld(exe);
            Assert.Equal("NEU", File.ReadAllText(dll));
            Assert.Equal("NEU", File.ReadAllText(exe));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
