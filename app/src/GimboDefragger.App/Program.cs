using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App;

/// <summary>Start ohne WPF, bis feststeht, woher die nativen DLLs kommen (siehe <see cref="BundleGuard"/>).</summary>
internal static partial class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (Relaunch(args) is { } exitCode) return exitCode;
        return RunApp();
    }

    // eigene Methode: erst ihr Aufruf lädt WPF und damit die entpackten DLLs
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RunApp()
    {
        var app = new App();
        app.InitializeComponent();
        return app.Run();
    }

    /// <summary>Neu gestartet: dessen Exitcode; sonst null (weiter in diesem Prozess).</summary>
    private static int? Relaunch(string[] args)
    {
#pragma warning disable IL3000 // gewollt: leer heißt Einzel-EXE
        bool singleFile = string.IsNullOrEmpty(typeof(Program).Assembly.Location);
#pragma warning restore IL3000
        bool relaunched = Environment.GetEnvironmentVariable(BundleGuard.Marker) == "1";
        if (!singleFile || !Environment.IsPrivilegedProcess || Environment.ProcessPath is not { } exe) return null;
        try
        {
            string target = Path.TrimEndingDirectorySeparator(
                Directory.CreateDirectory(Path.Combine(Core.Settings.AdminFolder.Ensure("GimboDefragger"), "Runtime")).FullName);
            if (!BundleGuard.NeedsRelaunch(singleFile, true, Environment.GetEnvironmentVariable(BundleGuard.Variable), target, relaunched))
            {
                PruneOldRuntimes(target);
                if (relaunched)
                {
                    // der Host hat den Ort gelesen; Programme, die Gimbo startet, sollen ihn nicht erben (ohne Adminrechte könnten
                    // andere Einzel-EXEs dort nicht entpacken)
                    Environment.SetEnvironmentVariable(BundleGuard.Variable, null);
                    Environment.SetEnvironmentVariable(BundleGuard.Marker, null);
                }
                return null;
            }
            var psi = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Environment.CurrentDirectory };
            foreach (var a in args) psi.ArgumentList.Add(a);
            psi.Environment[BundleGuard.Variable] = target;
            psi.Environment[BundleGuard.Marker] = "1";
            // Ausgaben der Befehlszeile sollen in der Konsole des Aufrufers landen (der neue Prozess hängt sich an diese an)
            AttachConsole(-1);
            using var p = Process.Start(psi);
            if (p == null) return null;
            // warten: Exitcode für Befehlszeile und Deinstallation (wartet auf --deinstallieren)
            p.WaitForExit();
            return p.ExitCode;
        }
        catch
        {
            return null; // kein geschützter Ordner möglich: lieber wie bisher starten als gar nicht
        }
    }

    /// <summary>Entpackte DLLs anderer Versionen entfernen: je Version ein Ordner (gut 8 MB), sonst wüchse er mit jedem Update.</summary>
    private static void PruneOldRuntimes(string target)
    {
        try
        {
            // <Ort>\<Programmname>\<Kennung der EXE>; der eigene steht unter den Suchorten für native DLLs
            string? mine = (AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES") as string)?
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Select(d => Path.TrimEndingDirectorySeparator(Path.GetFullPath(d)))
                .FirstOrDefault(d => d.StartsWith(target + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            if (mine == null || Path.GetDirectoryName(mine) is not { } app
                || !string.Equals(Path.GetDirectoryName(app), target, StringComparison.OrdinalIgnoreCase)) return;
            foreach (var d in Directory.GetDirectories(app))
            {
                if (string.Equals(Path.TrimEndingDirectorySeparator(d), mine, StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    // zuerst die DLL, die jedes laufende Gimbo geladen hat: lässt sie sich nicht löschen, läuft diese Version noch
                    // und bleibt ganz (sonst fehlten ihr später DLLs wie WebView2Loader); beim nächsten Start
                    string gfx = Path.Combine(d, "wpfgfx_cor3.dll");
                    if (File.Exists(gfx)) File.Delete(gfx);
                    Directory.Delete(d, recursive: true);
                }
                catch
                {
                    // noch belegt
                }
            }
        }
        catch
        {
            // Aufräumen ist Nebensache
        }
    }

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(int processId);
}
