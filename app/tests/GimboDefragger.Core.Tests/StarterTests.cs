using System.Diagnostics;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

public class StarterTests
{
    private static string NewDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"gimbo-start-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void The_starter_is_placed_once_and_replaced_when_it_changes()
    {
        string dir = NewDir(), exe = Path.Combine(dir, "Gimbo Defragger.exe");
        try
        {
            // ohne eingebetteten Starter: die EXE direkt
            Assert.Equal(exe, Starter.Provide(exe, null));
            Assert.True(Starter.Current(exe, null));
            byte[] v1 = [1, 2, 3], v2 = [4, 5];
            string path = Starter.Provide(exe, v1);
            Assert.Equal(Path.Combine(dir, Starter.Name), path);
            Assert.Equal(v1, File.ReadAllBytes(path));
            Assert.True(Starter.Current(exe, v1));
            // neue Version: der alte Starter wird ersetzt, nichts bleibt daneben liegen
            Assert.False(Starter.Current(exe, v2));
            Starter.Provide(exe, v2);
            Assert.Equal(v2, File.ReadAllBytes(path));
            Assert.Single(Directory.GetFiles(dir));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void Release_builds_embed_the_starter()
    {
        // lokal ohne MSVC erlaubt, im Workflow nicht
        if (Environment.GetEnvironmentVariable("CI") != "true") return;
        Assert.NotNull(Starter.Embedded);
    }

    [Fact]
    public void The_starter_drops_the_users_dotnet_variables()
    {
        if (Starter.Embedded is not { } bytes) return;
        string dir = NewDir(), exe = Path.Combine(dir, "Gimbo Defragger.exe"), output = Path.Combine(dir, "env.txt");
        try
        {
            // statt Gimbo ein cmd, das seine Umgebung ausgibt
            File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), exe);
            var psi = new ProcessStartInfo(Starter.Provide(exe, bytes), $"/c set > \"{output}\"") { UseShellExecute = false };
            psi.Environment["__COMPAT_LAYER"] = "RunAsInvoker"; // der Starter verlangt Adminrechte, der Test läuft ohne
            psi.Environment["DOTNET_EnableEventPipe"] = "1";
            psi.Environment["COMPlus_EnableEventPipe"] = "1";
            psi.Environment["CORECLR_ENABLE_PROFILING"] = "1";
            psi.Environment["dotnet_DbgEnableMiniDump"] = "1";
            psi.Environment["COREHOST_TRACEFILE"] = @"C:\x.txt";
            psi.Environment["GIMBO_KEEP"] = "1";
            using (var p = Process.Start(psi)!)
            {
                Assert.True(p.WaitForExit(10000));
                Assert.Equal(0, p.ExitCode);
            }
            // der Starter wartet nicht auf das gestartete Programm
            string text = "";
            for (int i = 0; i < 100 && !text.Contains("GIMBO_KEEP", StringComparison.Ordinal); i++)
            {
                Thread.Sleep(100);
                try { text = File.ReadAllText(output); } catch (IOException) { }
            }
            Assert.Contains("GIMBO_KEEP=1", text);
            foreach (var name in new[] { "DOTNET_EnableEventPipe", "COMPlus_EnableEventPipe", "CORECLR_ENABLE_PROFILING", "dotnet_DbgEnableMiniDump", "COREHOST_TRACEFILE" })
                Assert.DoesNotContain(name + "=", text, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void The_starter_waits_for_uninstalling_and_passes_its_result()
    {
        // der Deinstaller löscht die Dateien erst, wenn Gimbo aufgeräumt hat
        if (Starter.Embedded is not { } bytes) return;
        string dir = NewDir(), exe = Path.Combine(dir, "Gimbo Defragger.exe");
        try
        {
            File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), exe);
            var psi = new ProcessStartInfo(Starter.Provide(exe, bytes), "/c exit 7 & rem --deinstallieren") { UseShellExecute = false };
            psi.Environment["__COMPAT_LAYER"] = "RunAsInvoker";
            using var p = Process.Start(psi)!;
            Assert.True(p.WaitForExit(10000));
            Assert.Equal(7, p.ExitCode);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void The_starter_tells_gimbo_the_callers_folder()
    {
        // Gimbo läuft im Programmordner; „--files spiel.pak“ aus D:\Spiele meint D:\Spiele\spiel.pak
        if (Starter.Embedded is not { } bytes) return;
        string dir = NewDir(), caller = NewDir(), exe = Path.Combine(dir, "Gimbo Defragger.exe"), output = Path.Combine(dir, "env.txt");
        try
        {
            File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), exe);
            var psi = new ProcessStartInfo(Starter.Provide(exe, bytes), $"/c (cd & set GIMBO_CWD) > \"{output}\"") { UseShellExecute = false, WorkingDirectory = caller };
            psi.Environment["__COMPAT_LAYER"] = "RunAsInvoker";
            psi.Environment["GIMBO_CWD"] = @"C:\untergeschoben";
            using (var p = Process.Start(psi)!) Assert.True(p.WaitForExit(10000));
            string text = "";
            for (int i = 0; i < 100 && !text.Contains("GIMBO_CWD", StringComparison.Ordinal); i++)
            {
                Thread.Sleep(100);
                try { text = File.ReadAllText(output); } catch (IOException) { }
            }
            var lines = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(dir.TrimEnd('\\'), lines[0].TrimEnd('\\'), ignoreCase: true); // Gimbo selbst im Programmordner
            Assert.Equal("GIMBO_CWD=" + caller.TrimEnd('\\'), lines[1].TrimEnd('\\'), ignoreCase: true);
            Assert.Equal(Path.Combine(caller, "spiel.pak"), CommandLine.Parse(["--files", "spiel.pak"], caller).Paths.Single());
            Assert.Equal(@"D:\", CommandLine.Parse(["--files", "D:"], caller).Paths.Single());
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
            try { Directory.Delete(caller, true); } catch { }
        }
    }

    [Fact]
    public void The_starter_passes_the_exit_code_to_a_console()
    {
        // Befehlszeile: Gimbo hängt sich an die Konsole seines Aufrufers (des Starters), Fehlercodes kommen bei „start /wait“ an
        if (Starter.Embedded is not { } bytes) return;
        string dir = NewDir(), exe = Path.Combine(dir, "Gimbo Defragger.exe");
        try
        {
            File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), exe);
            string start = Starter.Provide(exe, bytes);
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), $"/c \"\"{start}\" /c exit 5\"") { UseShellExecute = false, CreateNoWindow = true };
            psi.Environment["__COMPAT_LAYER"] = "RunAsInvoker";
            using var p = Process.Start(psi)!;
            Assert.True(p.WaitForExit(10000));
            Assert.Equal(5, p.ExitCode);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void A_missing_program_fails_quietly_for_gimbos_own_restart()
    {
        // ohne EXE: Fehlercode statt Meldungsfenster, sonst hinge Gimbos Neustart (wartet auf den Starter, um zurückzurollen)
        if (Starter.Embedded is not { } bytes) return;
        string dir = NewDir();
        try
        {
            var psi = new ProcessStartInfo(Starter.Provide(Path.Combine(dir, "Gimbo Defragger.exe"), bytes), "--restart") { UseShellExecute = false };
            psi.Environment["__COMPAT_LAYER"] = "RunAsInvoker";
            using var p = Process.Start(psi)!;
            Assert.True(p.WaitForExit(10000));
            Assert.Equal(2, p.ExitCode);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
